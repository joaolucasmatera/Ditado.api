using System.Security.Cryptography;
using System.Text;
using Ditado.Aplicacao.DTOs.Professores;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Dominio.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Ditado.Aplicacao.Services;

public partial class ProfessorService
{
    private sealed class TentativaPainel
    {
        public int Id { get; init; }
        public int TurmaId { get; init; }
        public int DitadoId { get; init; }
        public int AlunoId { get; init; }
        public DateTime Data { get; init; }
        public decimal Nota { get; init; }
    }

    private const int AlunosPorPagina = 20;
    private const int PalavrasPorPagina = 10;

    private IQueryable<Turma> TurmasPainel(int professorId) => TurmasDoProfessor(professorId).AsNoTracking();

    private static string? IdentificarEscopoFeedback(IEnumerable<(int Id, int? EscolaId)> turmas)
    {
        var chaves = turmas.OrderBy(t => t.Id).Select(t => FormattableString.Invariant($"{t.Id}:{t.EscolaId}"));
        var escopo = string.Join(",", chaves);
        return escopo.Length == 0 ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(escopo)));
    }

    internal async Task<string?> ObterEscopoFeedbackAsync(int professorId, CancellationToken ct)
    {
        var turmas = await TurmasPainel(professorId).Select(t => new { t.Id, t.EscolaId }).ToListAsync(ct);
        return IdentificarEscopoFeedback(turmas.Select(t => (t.Id, t.EscolaId)));
    }

    private IQueryable<TentativaPainel> TentativasPainel(IQueryable<Turma> turmas, DateTime inicio, DateTime fim)
    {
        var respostas = _context.RespostaDitados.AsNoTracking().Where(r =>
            r.DataRealizacao >= inicio && r.DataRealizacao < fim && r.Aluno.Tipo == TipoUsuario.Aluno);

        var modernas = from a in _context.AplicacoesDitados
                       join t in turmas on a.TurmaId equals t.Id
                       join r in respostas on (int?)a.Id equals r.AplicacaoDitadoId
                       where a.EscolaId == t.EscolaId && r.EscolaId == a.EscolaId && r.DitadoId == a.DitadoId &&
                           r.DataRealizacao >= a.DataAtribuicao &&
                           a.Participacoes.Any(p => p.AlunoId == r.AlunoId && p.ConcedidaEm <= r.DataRealizacao &&
                               (p.RevogadaEm == null || r.DataRealizacao < p.RevogadaEm)) &&
                           r.Aluno.VinculosEscolares.Any(v => v.EscolaId == a.EscolaId && v.Papel == PapelEscolar.Aluno)
                       select new TentativaPainel
                       {
                           Id = r.Id, TurmaId = t.Id, DitadoId = r.DitadoId,
                           AlunoId = r.AlunoId, Data = r.DataRealizacao, Nota = r.Nota
                       };

        var legadas = from td in _context.TurmaDitados
                      join t in turmas on td.TurmaId equals t.Id
                      join r in respostas on td.DitadoId equals r.DitadoId
                      where r.AplicacaoDitadoId == null && td.DataAtribuicao <= r.DataRealizacao &&
                          (r.EscolaId == null || r.EscolaId == t.EscolaId) &&
                          r.Aluno.TurmasComoAluno.Any(v => v.Id == t.Id) &&
                          (t.EscolaId == null || r.Aluno.VinculosEscolares.Any(v =>
                              v.EscolaId == t.EscolaId && v.Papel == PapelEscolar.Aluno && v.Ativo)) &&
                          !_context.TurmaDitados.Any(c => c.DitadoId == td.DitadoId && c.TurmaId != td.TurmaId &&
                              c.DataAtribuicao <= r.DataRealizacao &&
                              (r.EscolaId == null || c.Turma.EscolaId == null || c.Turma.EscolaId == r.EscolaId))
                      select new TentativaPainel
                      {
                          Id = r.Id, TurmaId = t.Id, DitadoId = r.DitadoId,
                          AlunoId = r.AlunoId, Data = r.DataRealizacao, Nota = r.Nota
                      };

        return modernas.Concat(legadas);
    }

    private static decimal? PercentualPainel(long acertos, long respostas) =>
        respostas == 0 ? null : Math.Round(100m * acertos / respostas, 2);

    public async Task<PainelProfessorDto> ObterPainelAsync(int professorId, int paginaAlunos = 1, int paginaPalavras = 1,
        string agrupamento = "semana")
    {
        var fim = DateTime.UtcNow.Date.AddDays(1);
        var inicio = fim.AddDays(-90);
        var painel = new PainelProfessorDto { PeriodoInicio = inicio, PeriodoFim = fim };
        var turmas = TurmasPainel(professorId);
        var infoTurmas = await turmas.Select(t => new { t.Id, t.Nome, t.Serie, t.EscolaId }).OrderBy(t => t.Nome).ToListAsync();
        painel.TurmasAcompanhadas = infoTurmas.Count;
        if (infoTurmas.Count == 0) return painel;
        painel.FeedbackEscopo = IdentificarEscopoFeedback(infoTurmas.Select(t => (t.Id, t.EscolaId)));
        var escolas = infoTurmas.Select(t => t.EscolaId).Distinct().Take(2).ToList();
        painel.FeedbackEscolaId = escolas.Count == 1 ? escolas[0] : null;

        var alunos = from t in turmas
                     from a in t.Alunos
                     where a.Tipo == TipoUsuario.Aluno && a.Ativo &&
                         (t.EscolaId == null || a.VinculosEscolares.Any(v =>
                             v.EscolaId == t.EscolaId && v.Papel == PapelEscolar.Aluno && v.Ativo))
                     select new { TurmaId = t.Id, TurmaNome = t.Nome, AlunoId = a.Id, a.Nome };
        var alunosPorTurma = await alunos.GroupBy(a => a.TurmaId)
            .Select(g => new { Id = g.Key, Total = g.Count() }).ToDictionaryAsync(t => t.Id, t => t.Total);
        painel.AlunosAcompanhados = await alunos.Select(a => a.AlunoId).Distinct().CountAsync();

        var tentativas = TentativasPainel(turmas, inicio, fim);
        var melhores = tentativas.Where(r => !tentativas.Any(o =>
            o.TurmaId == r.TurmaId && o.DitadoId == r.DitadoId && o.AlunoId == r.AlunoId &&
            (o.Nota > r.Nota || (o.Nota == r.Nota && (o.Data < r.Data || (o.Data == r.Data && o.Id < r.Id))))));
        var respostas = from r in melhores
                        join s in _context.RespostaSegmentos on r.Id equals s.RespostaDitadoId
                        select new { r.TurmaId, r.AlunoId, r.Data, Segmento = s };

        var porDia = await respostas.GroupBy(r => new { r.TurmaId, Dia = r.Data.Date })
            .Select(g => new { g.Key.TurmaId, g.Key.Dia, Total = g.Count(), Acertos = g.Count(r => r.Segmento.Correto) })
            .ToListAsync();
        var realizados = await tentativas.Select(t => new { t.TurmaId, t.DitadoId }).Distinct()
            .GroupBy(t => t.TurmaId).Select(g => new { Id = g.Key, Total = g.Count() })
            .ToDictionaryAsync(t => t.Id, t => t.Total);
        painel.RespostasAvaliadas = porDia.Sum(d => d.Total);
        painel.Acertos = porDia.Sum(d => (long)d.Acertos);
        painel.AcertoMedio = PercentualPainel(painel.Acertos, painel.RespostasAvaliadas);
        painel.DitadosRealizados = realizados.Values.Sum();
        painel.Evolucao = porDia.GroupBy(d => agrupamento switch
            {
                "dia" => DateTime.SpecifyKind(d.Dia, DateTimeKind.Utc),
                "mes" => new DateTime(d.Dia.Year, d.Dia.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                _ => inicio.AddDays((d.Dia - inicio).Days / 7 * 7)
            }).OrderBy(g => g.Key)
            .Select(g => new PainelProfessorEvolucaoDto
            {
                Periodo = g.Key,
                RespostasAvaliadas = g.Sum(d => d.Total),
                AcertoMedio = PercentualPainel(g.Sum(d => (long)d.Acertos), g.Sum(d => (long)d.Total))!.Value
            }).ToList();
        var diasPorTurma = porDia.ToLookup(d => d.TurmaId);
        painel.Turmas = infoTurmas.Select(t => new PainelProfessorTurmaDto
        {
            TurmaId = t.Id, TurmaNome = t.Nome, Serie = t.Serie,
            AlunosAcompanhados = alunosPorTurma.GetValueOrDefault(t.Id),
            DitadosRealizados = realizados.GetValueOrDefault(t.Id),
            RespostasAvaliadas = diasPorTurma[t.Id].Sum(d => d.Total),
            AcertoMedio = PercentualPainel(diasPorTurma[t.Id].Sum(d => (long)d.Acertos), diasPorTurma[t.Id].Sum(d => (long)d.Total))
        }).ToList();

        var acertosAlunos = respostas.GroupBy(s => new { s.TurmaId, s.AlunoId }).Select(g => new
        {
            g.Key.TurmaId, g.Key.AlunoId, Total = g.Count(), Acertos = g.Count(s => s.Segmento.Correto)
        });
        var ultimos = tentativas.GroupBy(t => new { t.TurmaId, t.AlunoId }).Select(g => new
        {
            g.Key.TurmaId, g.Key.AlunoId, Data = (DateTime?)g.Max(r => r.Data)
        });
        var lista = from a in alunos
                    join n in acertosAlunos on new { a.TurmaId, a.AlunoId } equals new { n.TurmaId, n.AlunoId } into notas
                    from n in notas.DefaultIfEmpty()
                    join u in ultimos on new { a.TurmaId, a.AlunoId } equals new { u.TurmaId, u.AlunoId } into datas
                    from u in datas.DefaultIfEmpty()
                    let total = (int?)n.Total ?? 0
                    let media = total == 0 ? (decimal?)null : 100m * n.Acertos / total
                    orderby media == null, media, a.Nome, a.TurmaId, a.AlunoId
                    select new { a.AlunoId, a.TurmaId, a.Nome, a.TurmaNome, Media = media, Ultimo = u.Data };
        var pagina = await lista.Skip((paginaAlunos - 1) * AlunosPorPagina).Take(AlunosPorPagina + 1).ToListAsync();
        painel.TemMaisAlunos = pagina.Count > AlunosPorPagina;
        painel.Alunos = pagina.Take(AlunosPorPagina).Select(a => new PainelProfessorAlunoDto(a.AlunoId, a.TurmaId,
            a.Nome, a.TurmaNome, a.Media is decimal media ? Math.Round(media, 2) : null, a.Ultimo)).ToList();

        var idsMelhores = melhores.Select(t => t.Id);
        await PreencherErrosPainel(painel, idsMelhores);
        await PreencherPalavrasPainel(painel, tentativas.Select(t => t.Id), paginaPalavras);
        return painel;
    }

    private async Task PreencherErrosPainel(PainelProfessorDto painel, IQueryable<int> tentativas)
    {
        var segmentos = _context.RespostaSegmentos.AsNoTracking().Where(s => tentativas.Contains(s.RespostaDitadoId));
        var codigo = from s in segmentos
                     from e in s.TiposErro
                     where !s.Correto
                     select new { s.Id, Catalogo = e.ErroCatalogoId, Legado = e.ErroCatalogoId == null ? (int?)e.TipoErro : null };
        var legado = from s in segmentos
                     where !s.Correto && s.TipoErro != null && s.TipoErro != TipoErro.Nenhum &&
                         !s.TiposErro.Any(e => e.TipoErro == s.TipoErro)
                     select new { s.Id, Catalogo = (int?)null, Legado = (int?)s.TipoErro };
        var ia = from c in _context.LlmAnalisesCandidatos
                 where c.Estado == LlmCandidatoEstado.Correspondente &&
                     tentativas.Contains(c.LlmAnaliseTarefa.RespostaSegmento.RespostaDitadoId)
                 select new { Id = c.LlmAnaliseTarefa.RespostaSegmentoId, Catalogo = (int?)c.ErroCatalogoId, Legado = (int?)null };
        var erros = await codigo.Concat(legado).Concat(ia).Distinct()
            .GroupBy(e => new { e.Catalogo, e.Legado })
            .Select(g => new { g.Key.Catalogo, g.Key.Legado, Total = g.Count() }).ToListAsync();
        var catalogoIds = erros.Where(e => e.Catalogo.HasValue).Select(e => e.Catalogo!.Value).ToList();
        var nomes = await _context.ErrosCatalogo.Where(e => catalogoIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.Nome);
        painel.Erros = erros.Select(e => new PainelProfessorErroDto(
                e.Catalogo is int id ? nomes[id] : ((TipoErro)e.Legado!.Value).ObterDescricao(),
                e.Total, painel.RespostasAvaliadas))
            .OrderByDescending(e => e.Ocorrencias).ThenBy(e => e.Nome).ToList();

        var categoriasTradicionais = from e in _context.RespostaSegmentoTiposErro.AsNoTracking()
                                     where segmentos.Select(s => s.Id).Contains(e.RespostaSegmentoId) &&
                                           e.CategoriaPedagogicaCodigo != null
                                     select new
                                     {
                                         SegmentoId = e.RespostaSegmentoId,
                                         Codigo = e.CategoriaPedagogicaCodigo!,
                                         Nome = e.CategoriaPedagogicaNome ?? e.CategoriaPedagogicaCodigo!,
                                         Familia = e.CategoriaPedagogicaFamilia
                                     };
        var categoriasIa = from c in _context.LlmAnalisesCandidatos.AsNoTracking()
                           where c.Estado == LlmCandidatoEstado.Correspondente &&
                                 tentativas.Contains(c.LlmAnaliseTarefa.RespostaSegmento.RespostaDitadoId) &&
                                 c.CategoriaPedagogicaCodigo != null
                           select new
                           {
                               SegmentoId = c.LlmAnaliseTarefa.RespostaSegmentoId,
                               Codigo = c.CategoriaPedagogicaCodigo!,
                               Nome = c.CategoriaPedagogicaNome ?? c.CategoriaPedagogicaCodigo!,
                               Familia = c.CategoriaPedagogicaFamilia
                           };
        var categorias = await categoriasTradicionais.Concat(categoriasIa).Distinct()
            .GroupBy(c => new { c.Codigo, c.Nome, c.Familia })
            .Select(g => new { g.Key.Codigo, g.Key.Nome, g.Key.Familia, Total = g.Count() })
            .ToListAsync();
        painel.Categorias = categorias.Select(c => new PainelProfessorCategoriaDto(
                c.Codigo, c.Nome, c.Familia, c.Total, painel.RespostasAvaliadas))
            .OrderByDescending(c => c.Ocorrencias).ThenBy(c => c.Nome).ToList();
        painel.RespostasAguardandoClassificacao = await segmentos.CountAsync(s =>
            s.AnaliseLlm != null && (s.AnaliseLlm.Estado == LlmAnaliseEstado.Pendente ||
                s.AnaliseLlm.Estado == LlmAnaliseEstado.Processando || s.AnaliseLlm.Estado == LlmAnaliseEstado.Revisao));
    }

    private async Task PreencherPalavrasPainel(PainelProfessorDto painel, IQueryable<int> tentativas, int pagina)
    {
        var palavras = _context.RespostaSegmentos.AsNoTracking()
            .Where(s => tentativas.Contains(s.RespostaDitadoId))
            .Select(s => new { Esperada = (s.RespostaEsperada ?? s.Segmento.Conteudo).Trim(), s.Correto })
            .Where(s => s.Esperada != "");
        var ranking = _context.Database.IsRelational()
            ? palavras.GroupBy(s => EF.Functions.Collate(s.Esperada, "utf8mb4_bin"))
            : palavras.GroupBy(s => s.Esperada);
        var dados = await ranking
            .Select(g => new { Palavra = g.Key, Avaliacoes = g.Count(), Erros = g.Count(s => !s.Correto) })
            .Where(p => p.Erros > 0)
            .OrderByDescending(p => p.Erros).ThenBy(p => p.Palavra)
            .Skip((pagina - 1) * PalavrasPorPagina).Take(PalavrasPorPagina + 1).ToListAsync();
        painel.TemMaisPalavras = dados.Count > PalavrasPorPagina;
        painel.Palavras = dados.Take(PalavrasPorPagina)
            .Select(p => new PainelProfessorPalavraDto(p.Palavra, p.Erros, p.Avaliacoes)).ToList();
    }
}
