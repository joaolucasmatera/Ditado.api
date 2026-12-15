using System.IO.Compression;
using Ditado.Aplicacao.Services;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Infra.Data;
using Ditado.Testes.Infra;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Ditado.Testes.Services;

public sealed class ExportacaoPesquisaTests
{
    [Fact]
    public async Task GeraZipComTodasAsPaginasELimitaAsTurmasDoProfessor()
    {
        var options = new DbContextOptionsBuilder<DitadoDbContext>();
        if (!BancoRelatoriosFixture.ConfigurarMySqlDescartavel(options)) return;
        await using var context = new DitadoDbContext(options.Options);
        await context.Database.EnsureCreatedAsync();
        var destino = Path.GetTempFileName();
        try
        {
            var professor = await CriarTurmaAsync(context, "caxorro", 201);
            await CriarTurmaAsync(context, "fora-do-escopo", 1);
            var service = new ProfessorService(context);
            var turmas = await service.EscopoPesquisaAsync(professor, default);
            Assert.Single(turmas);

            await service.GerarExportacaoPesquisaAsync(professor, turmas, destino, default);
            using var zip = ZipFile.OpenRead(destino);
            var respostas = await LerAsync(zip, "respostas.csv");
            var erros = await LerAsync(zip, "classificacoes.csv");
            Assert.Equal(202, respostas.Length);
            Assert.Equal(202, erros.Length);
            Assert.Contains("\"cachorro\",\"caxorro\",\"false\"", respostas[1]);
            Assert.Contains("\"Ortografia\",\"Codigo\"", erros[1]);
            Assert.Equal(respostas[^1].Split(',')[0], erros[^1].Split(',')[0]);
            Assert.DoesNotContain(respostas, linha => linha.Contains("fora-do-escopo") || linha.Contains("@teste"));
        }
        finally
        {
            File.Delete(destino);
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<string[]> LerAsync(ZipArchive zip, string nome)
    {
        using var reader = new StreamReader(zip.GetEntry(nome)!.Open());
        return (await reader.ReadToEndAsync()).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static async Task<int> CriarTurmaAsync(DitadoDbContext context, string texto, int total)
    {
        var escola = new Escola { Nome = "Escola sintética", Codigo = Guid.NewGuid().ToString("N"), Ativa = true };
        Usuario Usuario(TipoUsuario tipo, PapelEscolar papel)
        {
            var usuario = new Usuario
            {
                Nome = "Conta sintética", Login = $"{Guid.NewGuid():N}@teste", Tipo = tipo, SenhaHash = "hash", Ativo = true
            };
            usuario.VinculosEscolares.Add(new() { Escola = escola, Papel = papel, Ativo = true });
            return usuario;
        }

        var professor = Usuario(TipoUsuario.Professor, PapelEscolar.Professor);
        var aluno = Usuario(TipoUsuario.Aluno, PapelEscolar.Aluno);
        var turma = new Turma { Nome = "Turma sintética", Serie = 5, AnoLetivo = 2026, ProfessorResponsavel = professor, Escola = escola };
        var ditado = new Ditado.Dominio.Entidades.Ditado { Titulo = "Teste", Autor = professor, Ativo = true };
        var segmento = new DitadoSegmento { Ditado = ditado, Tipo = TipoSegmento.Lacuna, Conteudo = "cachorro", Ordem = 1 };
        context.AddRange(turma, aluno, segmento);
        await context.SaveChangesAsync();

        var aplicacao = new AplicacaoDitado { EscolaId = escola.Id, TurmaId = turma.Id, DitadoId = ditado.Id };
        context.AplicacoesDitados.Add(aplicacao);
        await context.SaveChangesAsync();
        context.ParticipacoesAplicacoes.Add(new ParticipacaoAplicacao { AplicacaoDitadoId = aplicacao.Id, AlunoId = aluno.Id });
        for (var i = 0; i < total; i++)
        {
            var lacuna = new RespostaSegmento { SegmentoId = segmento.Id, RespostaFornecida = texto, RespostaEsperada = "cachorro" };
            lacuna.TiposErro.Add(new() { TipoErro = TipoErro.SubstituicaoLetra, CategoriaPedagogicaNome = "Ortografia" });
            var tentativa = new RespostaDitado
            {
                DitadoId = ditado.Id, AlunoId = aluno.Id, EscolaId = escola.Id, AplicacaoDitadoId = aplicacao.Id
            };
            tentativa.RespostasSegmentos.Add(lacuna);
            context.RespostaDitados.Add(tentativa);
        }

        await context.SaveChangesAsync();
        return professor.Id;
    }
}
