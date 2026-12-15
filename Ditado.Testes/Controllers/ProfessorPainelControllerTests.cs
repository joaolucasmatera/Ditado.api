using System.Net;
using System.Text.Json;
using Ditado.Aplicacao.DTOs.Professores;
using Ditado.Dominio.Enums;
using Ditado.Testes.Infra;
using Xunit;

namespace Ditado.Testes.Controllers;

public sealed class ProfessorPainelControllerTests(CustomWebApplicationFactory factory) : TesteIntegracaoBase(factory)
{
    [Fact]
    public async Task Painel_ValidaAutenticacaoPaginacaoEOpenApi()
    {
        const string rota = "/api/Professores/painel";
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsyncRaw(rota)).StatusCode);
        var (_, token) = await CriarUsuarioSinteticoAsync(TipoUsuario.Professor);
        AdicionarTokenAutorizacao(token);
        var painel = Assert.IsType<PainelProfessorDto>(await GetAsync<PainelProfessorDto>(rota));
        Assert.Null(painel.AcertoMedio);
        Assert.Equal(0, painel.RespostasAvaliadas);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?paginaAlunos=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?agrupamento=hora")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?ordenarAlunos=desconhecido")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?direcaoAlunos=desconhecida")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?ordenarPalavras=outra")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?direcaoPalavras=outra")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsyncRaw(rota + "?ordenarPalavras=percentual&direcaoPalavras=asc")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsyncRaw(rota + "?alunoId=1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsyncRaw(rota + "?turmaId=2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsyncRaw(rota + "?agrupamento=dia")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsyncRaw(rota + "?agrupamento=mes")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsyncRaw(rota + "/feedback", new { })).StatusCode);

        using var swagger = JsonDocument.Parse(await Client.GetStringAsync("/swagger/v1/swagger.json"));
        var caminhos = swagger.RootElement.GetProperty("paths");
        var get = caminhos.GetProperty(rota).GetProperty("get");
        Assert.Contains(get.GetProperty("parameters").EnumerateArray(), p => p.GetProperty("name").GetString() == "paginaPalavras");
        Assert.Contains(get.GetProperty("parameters").EnumerateArray(), p => p.GetProperty("name").GetString() == "agrupamento");
        var post = caminhos.GetProperty(rota + "/feedback").GetProperty("post");
        Assert.Contains(post.GetProperty("parameters").EnumerateArray(),
            p => p.GetProperty("name").GetString() == "regenerar" && p.GetProperty("in").GetString() == "query");
        Assert.True(post.GetProperty("responses").TryGetProperty("409", out _));
        Assert.True(post.GetProperty("responses").TryGetProperty("503", out _));
    }
}
