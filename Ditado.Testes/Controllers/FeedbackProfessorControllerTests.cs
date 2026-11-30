using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ditado.API.Llm;
using Ditado.Aplicacao.DTOs.Professores;
using Ditado.Aplicacao.Llm;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Infra.Data;
using Ditado.Testes.Infra;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Ditado.Testes.Controllers;

public sealed class FeedbackProfessorControllerTests(FeedbackProfessorFactory factory) :
    TesteIntegracaoBase(factory), IClassFixture<FeedbackProfessorFactory>
{
    [Fact]
    public async Task EnviaSoAgregadosERetomaAposFalhaDoRouter()
    {
        const string rota = "/api/Professores/painel/feedback";
        var (professorId, token) = await CriarUsuarioSinteticoAsync(TipoUsuario.Professor);
        await SemearTentativa(professorId);
        Assert.Equal(0, factory.Router.Chamadas);

        AdicionarTokenAutorizacao(token);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await PostAsyncRaw(rota, new { })).StatusCode);
        Assert.Equal(1, factory.Router.Chamadas);

        using var response = await PostAsyncRaw(rota, new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var retorno = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Revise a palavra com a turma.", retorno.GetProperty("texto").GetString());
        Assert.Equal(2, factory.Router.Chamadas);

        var painel = Assert.IsType<PainelProfessorDto>(await GetAsync<PainelProfessorDto>("/api/Professores/painel"));
        Assert.Equal("Revise a palavra com a turma.", painel.Feedback?.Texto);
        Assert.Equal(HttpStatusCode.OK, (await PostAsyncRaw(rota, new { })).StatusCode);
        Assert.Equal(2, factory.Router.Chamadas);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DitadoDbContext>();
        var salvo = await db.FeedbacksProfessores.SingleAsync(f => f.ProfessorId == professorId);
        Assert.Equal(FeedbackProfessorClient.PromptVersao, salvo.PromptVersao);
        Assert.Equal("fixture", salvo.Provedor);
        Assert.Equal("modelo-teste", salvo.Modelo);

        var turmaNova = new Turma { Nome = "Novo recorte", Serie = 5, AnoLetivo = 2026, ProfessorResponsavelId = professorId };
        db.Add(turmaNova);
        await db.SaveChangesAsync();
        painel = Assert.IsType<PainelProfessorDto>(await GetAsync<PainelProfessorDto>("/api/Professores/painel"));
        Assert.Equal(1, painel.RespostasAvaliadas);
        Assert.Null(painel.Feedback);

        db.Remove(turmaNova);
        salvo.CriadoEm = DateTime.UtcNow.AddDays(-61);
        await db.SaveChangesAsync();
        painel = Assert.IsType<PainelProfessorDto>(await GetAsync<PainelProfessorDto>("/api/Professores/painel"));
        Assert.Null(painel.Feedback);

        var (_, outroToken) = await CriarUsuarioSinteticoAsync(TipoUsuario.Professor);
        AdicionarTokenAutorizacao(outroToken);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsyncRaw(rota, new { })).StatusCode);
        Assert.Equal(2, factory.Router.Chamadas);
    }

    private async Task SemearTentativa(int professorId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DitadoDbContext>();
        var data = DateTime.UtcNow.AddDays(-1);
        var aluno = new Usuario { Nome = "Aluno sintético reservado", Login = "aluno@per98.invalid", Tipo = TipoUsuario.Aluno, Ativo = true };
        var segmento = new DitadoSegmento { Conteudo = "janela", Tipo = TipoSegmento.Lacuna };
        var turma = new Turma { Nome = "Turma sintética reservada", Serie = 5, AnoLetivo = 2026,
            ProfessorResponsavelId = professorId, Alunos = { aluno } };
        var ditado = new Dominio.Entidades.Ditado { Titulo = "Ditado de teste", AutorId = professorId, Ativo = true, Segmentos = [segmento] };
        db.AddRange(turma, ditado);
        await db.SaveChangesAsync();
        db.TurmaDitados.Add(new TurmaDitado
        {
            TurmaId = turma.Id, DitadoId = ditado.Id, DataAtribuicao = data.AddDays(-1), DataLimite = data.AddDays(1)
        });
        db.RespostaDitados.Add(new RespostaDitado
        {
            DitadoId = ditado.Id, AlunoId = aluno.Id, DataRealizacao = data, RespostasSegmentos =
            [
                new RespostaSegmento { Segmento = segmento, RespostaEsperada = "janela", RespostaFornecida = "resposta bruta reservada" }
            ]
        });
        await db.SaveChangesAsync();
    }
}

public sealed class FeedbackProfessorFactory : CustomWebApplicationFactory
{
    internal FeedbackRouterFixture Router { get; } = new();

    protected override void ConfigurarBanco(DbContextOptionsBuilder options)
    {
        if (!BancoRelatoriosFixture.ConfigurarMySqlDescartavel(options)) base.ConfigurarBanco(options);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<LlmOptions>(options =>
            {
                options.Enabled = true;
                options.RouterUrl = "http://feedback.invalid/v1";
                options.MaxOutputTokens = 0;
            });
            services.AddScoped(sp => new FeedbackProfessorClient(Router, sp.GetRequiredService<IOptions<LlmOptions>>(),
                _ => "credencial-sintetica"));
        });
    }
}

internal sealed class FeedbackRouterFixture : HttpMessageHandler, IHttpClientFactory
{
    public int Chamadas { get; private set; }

    public HttpClient CreateClient(string name)
    {
        Assert.Equal("Llm", name);
        return new HttpClient(this, disposeHandler: false);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Chamadas++;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://feedback.invalid/v1/chat/completions", request.RequestUri?.AbsoluteUri);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        var corpo = await request.Content!.ReadAsStringAsync(cancellationToken);
        Assert.DoesNotContain("reservad", corpo);
        Assert.DoesNotContain("credencial-sintetica", corpo);
        using var payload = JsonDocument.Parse(corpo);
        Assert.False(payload.RootElement.TryGetProperty("max_tokens", out _));
        using var agregados = JsonDocument.Parse(payload.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);
        Assert.Equal(1, agregados.RootElement.GetProperty("RespostasAvaliadas").GetInt32());
        Assert.Equal(1, agregados.RootElement.GetProperty("DitadosRealizados").GetInt32());
        Assert.Equal("janela", agregados.RootElement.GetProperty("PalavrasMaisErradas")[0].GetProperty("Palavra").GetString());

        if (Chamadas == 1) return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                choices = new[] { new { finish_reason = "stop", message = new { content = "Revise a palavra com a turma." } } }
            })
        };
        response.Headers.Add("x-free-llm-provider", "fixture");
        response.Headers.Add("x-free-llm-model", "modelo-teste");
        return response;
    }
}
