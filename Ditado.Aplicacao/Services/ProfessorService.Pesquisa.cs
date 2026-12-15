using System.Data;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Dominio.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Ditado.Aplicacao.Services;

public partial class ProfessorService
{
    private const int LotePesquisa = 200;
    private const long LimiteBytesPesquisa = 128L * 1024 * 1024;

    public async Task<int[]> EscopoPesquisaAsync(int professorId, CancellationToken ct) =>
        await TurmasDoProfessor(professorId).OrderBy(t => t.Id).Select(t => t.Id).ToArrayAsync(ct);

    public async Task GerarExportacaoPesquisaAsync(int professorId, int[] turmasIds, string destino, CancellationToken ct)
    {
        var turmas = TurmasDoProfessor(professorId).Where(t => turmasIds.Contains(t.Id));
        var chave = RandomNumberGenerator.GetBytes(32);
        var temporario = destino + ".csv";

        try
        {
            var estrategia = _context.Database.CreateExecutionStrategy();
            await estrategia.ExecuteAsync(async () =>
            {
                await using var leitura = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
                if (!(await EscopoPesquisaAsync(professorId, ct)).SequenceEqual(turmasIds))
                    throw new UnauthorizedAccessException("O acesso às turmas mudou.");

                await using var saida = File.Create(destino);
                await using var classificacoes = File.Create(temporario);
                using var zip = new ZipArchive(saida, ZipArchiveMode.Create, leaveOpen: true);
                await using (var respostas = new StreamWriter(zip.CreateEntry("respostas.csv", CompressionLevel.Fastest).Open(), Encoding.UTF8))
                await using (var erros = new StreamWriter(classificacoes, Encoding.UTF8, leaveOpen: true))
                {
                    await respostas.WriteLineAsync("lacuna_id,aluno_codigo,tentativa_codigo,palavra_esperada,resposta_aluno,acertou".AsMemory(), ct);
                    await erros.WriteLineAsync("lacuna_id,erro,categoria_pedagogica,origem".AsMemory(), ct);

                    var tentativas = TentativasPesquisa(turmas);
                    var cursor = 0;
                    while (true)
                    {
                        var pagina = await ResultadoTentativa.ComDetalhes(tentativas.AsNoTracking()
                            .Where(r => r.Id > cursor).OrderBy(r => r.Id).Take(LotePesquisa)).ToListAsync(ct);
                        if (pagina.Count == 0) break;

                        foreach (var tentativa in pagina)
                        {
                            var aluno = Codigo("aluno", tentativa.AlunoId, chave);
                            var tentativaId = Codigo("tentativa", tentativa.Id, chave);
                            foreach (var lacuna in tentativa.RespostasSegmentos.OrderBy(s => s.Id))
                            {
                                var id = Codigo("lacuna", lacuna.Id, chave);
                                await respostas.WriteLineAsync(
                                    Linha(id, aluno, tentativaId, lacuna.RespostaEsperada ?? lacuna.Segmento.Conteudo,
                                        lacuna.RespostaFornecida, lacuna.Correto ? "true" : "false").AsMemory(), ct);

                                foreach (var achado in AchadosPesquisa(lacuna))
                                    await erros.WriteLineAsync(Linha(id, achado.Nome, achado.Categoria, achado.Origem).AsMemory(), ct);
                            }
                        }
                        cursor = pagina[^1].Id;
                        await respostas.FlushAsync(ct);
                        await erros.FlushAsync(ct);
                        if (saida.Length + classificacoes.Length > LimiteBytesPesquisa)
                            throw new IOException("A exportação excedeu o limite de armazenamento.");
                    }
                }
                await leitura.CommitAsync(ct);

                classificacoes.Position = 0;
                await using var arquivoErros = zip.CreateEntry("classificacoes.csv", CompressionLevel.Fastest).Open();
                await classificacoes.CopyToAsync(arquivoErros, ct);
            });
        }
        finally
        {
            File.Delete(temporario);
        }
    }

    private IQueryable<RespostaDitado> TentativasPesquisa(IQueryable<Turma> turmas) =>
        _context.RespostaDitados.Where(r => r.Aluno.Tipo == TipoUsuario.Aluno && turmas.Any(t =>
            (r.EscolaId == null || r.EscolaId == t.EscolaId) &&
            (r.AplicacaoDitadoId != null
                ? r.AplicacaoDitado!.TurmaId == t.Id && r.AplicacaoDitado.DitadoId == r.DitadoId &&
                  r.AplicacaoDitado.EscolaId == t.EscolaId &&
                  r.AplicacaoDitado.Participacoes.Any(p => p.AlunoId == r.AlunoId) &&
                  r.Aluno.VinculosEscolares.Any(v => v.EscolaId == t.EscolaId && v.Papel == PapelEscolar.Aluno)
                : r.Aluno.TurmasComoAluno.Any(ta => ta.Id == t.Id) &&
                  (t.EscolaId == null || r.Aluno.VinculosEscolares.Any(v =>
                      v.EscolaId == t.EscolaId && v.Papel == PapelEscolar.Aluno && v.Ativo)) &&
                  _context.TurmaDitados.Any(td => td.TurmaId == t.Id && td.DitadoId == r.DitadoId &&
                      td.DataAtribuicao <= r.DataRealizacao) &&
                  !_context.TurmaDitados.Any(td => td.TurmaId != t.Id && td.DitadoId == r.DitadoId &&
                      td.DataAtribuicao <= r.DataRealizacao &&
                      (r.EscolaId == null || td.Turma.EscolaId == null || td.Turma.EscolaId == r.EscolaId)))));

    private static IEnumerable<(string Nome, string? Categoria, string Origem)> AchadosPesquisa(RespostaSegmento lacuna)
    {
        foreach (var tipo in lacuna.TiposErro.Where(t => t.TipoErro != TipoErro.Nenhum))
            yield return (tipo.ErroCatalogo?.Nome ?? tipo.TipoErro.ObterDescricao(),
                tipo.CategoriaPedagogicaNome, "Codigo");

        if (lacuna.TipoErro is { } legado && legado != TipoErro.Nenhum &&
            lacuna.TiposErro.All(t => t.TipoErro != legado))
            yield return (legado.ObterDescricao(), null, "Codigo");

        foreach (var achado in ResultadoTentativa.Classificacoes(lacuna).Where(c => c.Origem == "LLM"))
            yield return (achado.Nome, achado.CategoriaPedagogica?.Nome, achado.Origem);
    }

    private static string Codigo(string tipo, int id, byte[] chave) =>
        Convert.ToHexString(HMACSHA256.HashData(chave, Encoding.UTF8.GetBytes($"{tipo}:{id}")))[..24];

    private static string Linha(params string?[] valores) => string.Join(',', valores.Select(valor =>
        "\"" + (valor ?? string.Empty).Replace("\"", "\"\"") + "\""));

    public async Task AuditarPesquisaAsync(int professorId, Guid id, int[] turmas, string resultado, CancellationToken ct)
    {
        var escolas = await _context.Turmas.Where(t => turmas.Contains(t.Id)).Select(t => t.EscolaId)
            .Distinct().ToListAsync(ct);
        if (escolas.Count == 0) escolas.Add(null);
        foreach (var escola in escolas)
            _context.AuditoriaEventos.Add(new AuditoriaEvento
            {
                UsuarioId = professorId, EscolaId = escola, CorrelacaoId = id.ToString("N"),
                Operacao = "ExportarPesquisa", Recurso = "RespostaDitado", Resultado = resultado
            });
        await _context.SaveChangesAsync(ct);
    }
}
