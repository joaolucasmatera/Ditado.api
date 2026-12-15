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

    internal async Task<string?> ObterEscopoFeedbackAsync(int professorId, CancellationToken ct,
        int? turmaId = null, int? alunoId = null)
    {
        var consulta = TurmasPainel(professorId);
        if (turmaId.HasValue) consulta = consulta.Where(t => t.Id == turmaId);
        if (alunoId.HasValue)
            consulta = consulta.Where(t => t.Alunos.Any(a => a.Id == alunoId && a.Ativo &&
                a.Tipo == TipoUsuario.Aluno && (t.EscolaId == null || a.VinculosEscolares.Any(v =>
                    v.EscolaId == t.EscolaId && v.Papel == PapelEscolar.Aluno && v.Ativo))));
        var turmas = await consulta.Select(t => new { t.Id, t.EscolaId }).ToListAsync(ct);
        return EscopoPainel(turmas.Select(t => (t.Id, t.EscolaId)), turmaId, alunoId);
    }

    private static string? EscopoPainel(IEnumerable<(int Id, int? EscolaId)> turmas, int? turmaId, int? alunoId)
    {
        var escopo = IdentificarEscopoFeedback(turmas);
        return escopo != null && turmaId.HasValue
            ? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FormattableString.Invariant($"turma:{escopo}:aluno:{alunoId}"))))
            : escopo;
    }

    private IQueryable<Usuario> AlunosAtivosPainel(int turmaId, int? escolaId) =>
        _context.Usuarios.Where(a => a.TurmasComoAluno.Any(t => t.Id == turmaId) &&
            a.Tipo == TipoUsuario.Aluno && a.Ativo && (escolaId == null ||
                a.VinculosEscolares.Any(v => v.EscolaId == escolaId && v.Papel == PapelEscolar.Aluno && v.Ativo)));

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
        string agrupamento = "semana", string ordenarPalavras = "erros", string direcaoPalavras = "desc",
        string ordenarAlunos = "acerto", string direcaoAlunos = "asc") =>
        (await MontarPainelAsync(professorId, paginaAlunos, paginaPalavras, agrupamento, null, null,
            ordenarPalavras, direcaoPalavras, ordenarAlunos, direcaoAlunos))!;

    public Task<PainelProfessorDto?> ObterRecortePainelAsync(int professorId, int turmaId, int? alunoId,
        int paginaAlunos = 1, int paginaPalavras = 1, string agrupamento = "semana",
        string ordenarPalavras = "erros", string direcaoPalavras = "desc",
        string ordenarAlunos = "acerto", string direcaoAlunos = "asc") =>
        MontarPainelAsync(professorId, paginaAlunos, paginaPalavras, agrupamento, turmaId, alunoId,
            ordenarPalavras, direcaoPalavras, ordenarAlunos, direcaoAlunos);

    public async Task<RespostasPeriodoProfessorDto?> ListarRespostasPeriodoAsync(int professorId, int? turmaId, int? alunoId,
        DateOnly de, DateOnly ate, int pagina, CancellationToken ct)
    {
        const int porPagina = 30;
        var turmas = TurmasPainel(professorId);
        if (turmaId.HasValue)
        {
            turmas = turmas.Where(t => t.Id == turmaId);
            var turma = await turmas.Select(t => new { t.Id, t.EscolaId }).SingleOrDefaultAsync(ct);
            if (turma is null || (alunoId.HasValue &&
                !await AlunosAtivosPainel(turma.Id, turma.EscolaId).AnyAsync(a => a.Id == alunoId, ct))) return null;
        }

        var fim = DateTime.UtcNow.Date.AddDays(1);
        var tentativas = TentativasPainel(turmas, fim.AddDays(-90), fim);
        if (alunoId.HasValue) tentativas = tentativas.Where(t => t.AlunoId == alunoId);
        var inicioPeriodo = de.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var fimPeriodo = ate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var melhores = MelhoresPainel(tentativas).Where(t => t.Data >= inicioPeriodo && t.Data < fimPeriodo);
        var linhas = from t in melhores
                     join s in _context.RespostaSegmentos.AsNoTracking() on t.Id equals s.RespostaDitadoId
                     join turma in turmas on t.TurmaId equals turma.Id
                     orderby t.Data descending, t.Id descending, s.Segmento.Ordem, s.Id
                     select new RespostaPeriodoProfessorDto(s.Id, turma.Nome, s.RespostaDitado.Aluno.Nome,
                         s.RespostaDitado.Ditado.Titulo, DateTime.SpecifyKind(t.Data, DateTimeKind.Utc),
                         s.RespostaEsperada ?? s.Segmento.Conteudo, s.RespostaFornecida, s.Correto, s.RespostaAusente);
        var dados = await linhas.Skip((pagina - 1) * porPagina).Take(porPagina + 1).ToListAsync(ct);
        return new(dados.Take(porPagina).ToList(), dados.Count > porPagina);
    }

    private async Task<PainelProfessorDto?> MontarPainelAsync(int professorId, int paginaAlunos, int paginaPalavras,
        string agrupamento, int? turmaId, int? alunoId, string ordenarPalavras, string direcaoPalavras,
        string ordenarAlunos, string direcaoAlunos)
    {
        var fim = DateTime.UtcNow.Date.AddDays(1);
        var inicio = fim.AddDays(-90);
        var painel = new PainelProfessorDto { PeriodoInicio = inicio, PeriodoFim = fim, TurmaId = turmaId, AlunoId = alunoId };
        var autorizadas = TurmasPainel(professorId);
        var turmas = turmaId.HasValue ? autorizadas.Where(t => t.Id == turmaId) : autorizadas;
        var infoTurmas = await turmas.Select(t => new { t.Id, t.Nome, t.Serie, t.EscolaId }).OrderBy(t => t.Nome).ToListAsync();
        painel.TurmasAcompanhadas = infoTurmas.Count;
        if (infoTurmas.Count == 0) return turmaId.HasValue ? null : painel;
        if (alunoId.HasValue)
        {
            painel.NomeAluno = await AlunosAtivosPainel(turmaId!.Value, infoTurmas[0].EscolaId)
                .Where(a => a.Id == alunoId).Select(a => a.Nome).SingleOrDefaultAsync();
            if (painel.NomeAluno is null) return null;
        }
        painel.FeedbackEscopo = EscopoPainel(infoTurmas.Select(t => (t.Id, t.EscolaId)), turmaId, alunoId);
        var escolas = infoTurmas.Select(t => t.EscolaId).Distinct().Take(2).ToList();
        painel.FeedbackEscolaId = escolas.Count == 1 ? escolas[0] : null;

        var alunos = from t in turmas
                     from a in t.Alunos
                     where (!alunoId.HasValue || a.Id == alunoId) && a.Tipo == TipoUsuario.Aluno && a.Ativo &&
                         (t.EscolaId == null || a.VinculosEscolares.Any(v =>
                             v.EscolaId == t.EscolaId && v.Papel == PapelEscolar.Aluno && v.Ativo))
                     select new { TurmaId = t.Id, TurmaNome = t.Nome, AlunoId = a.Id, a.Nome };
        var alunosPorTurma = await alunos.GroupBy(a => a.TurmaId)
            .Select(g => new { Id = g.Key, Total = g.Count() }).ToDictionaryAsync(t => t.Id, t => t.Total);
        painel.AlunosAcompanhados = await alunos.Select(a => a.AlunoId).Distinct().CountAsync();

        var tentativas = TentativasPainel(turmas, inicio, fim);
        if (alunoId.HasValue) tentativas = tentativas.Where(t => t.AlunoId == alunoId);
        var melhores = MelhoresPainel(tentativas);
        var respostas = from r in melhores
                        join s in _context.RespostaSegmentos on r.Id equals s.RespostaDitadoId
                        select new { r.TurmaId, r.AlunoId, r.Data, Segmento = s };

        var porDia = await respostas.GroupBy(r => new { r.TurmaId, Dia = r.Data.Date })
            .Select(g => new { g.Key.TurmaId, g.Key.Dia, Total = g.Count(), Acertos = g.Count(r => r.Segmento.Correto) })
            .ToListAsync();
        var realizados = await tentativas.GroupBy(t => t.TurmaId)
            .Select(g => new { Id = g.Key, Ditados = g.Select(t => t.DitadoId).Distinct().Count(), Tentativas = g.Count() })
            .ToDictionaryAsync(t => t.Id);
        painel.RespostasAvaliadas = porDia.Sum(d => d.Total);
        painel.Acertos = porDia.Sum(d => (long)d.Acertos);
        painel.AcertoMedio = PercentualPainel(painel.Acertos, painel.RespostasAvaliadas);
        painel.DitadosRealizados = realizados.Values.Sum(r => r.Ditados);
        painel.Evolucao = EvolucaoPainel(porDia.Select(d => (d.Dia, d.Total, d.Acertos)), inicio, agrupamento);
        var diasPorTurma = porDia.ToLookup(d => d.TurmaId);
        var idsAutorizados = turmas.Select(t => t.Id);
        var atribuicoes = _context.TurmaDitados.Where(t => idsAutorizados.Contains(t.TurmaId))
            .Select(t => new { t.TurmaId, t.DitadoId })
            .Union(_context.AplicacoesDitados
                .Where(t => t.Ativa && t.EscolaId == t.Turma.EscolaId && idsAutorizados.Contains(t.TurmaId))
                .Select(t => new { t.TurmaId, t.DitadoId }));
        var atribuidosPorTurma = await atribuicoes.GroupBy(t => t.TurmaId)
            .Select(g => new { Id = g.Key, Total = g.Count() })
            .ToDictionaryAsync(t => t.Id, t => t.Total);
        painel.Turmas = infoTurmas.Select(t => new PainelProfessorTurmaDto
        {
            TurmaId = t.Id, TurmaNome = t.Nome, Serie = t.Serie,
            AlunosAcompanhados = alunosPorTurma.GetValueOrDefault(t.Id),
            DitadosRealizados = realizados.GetValueOrDefault(t.Id)?.Ditados ?? 0,
            TotalTentativas = realizados.GetValueOrDefault(t.Id)?.Tentativas ?? 0,
            DitadosAtribuidos = atribuidosPorTurma.GetValueOrDefault(t.Id),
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
                    select new { a.AlunoId, a.TurmaId, a.Nome, a.TurmaNome, Media = media, Ultimo = u.Data };
        var asc = direcaoAlunos == "asc";
        var listaOrdenada = ordenarAlunos switch
        {
            "nome" => asc ? lista.OrderBy(a => a.Nome) : lista.OrderByDescending(a => a.Nome),
            "turma" => asc ? lista.OrderBy(a => a.TurmaNome) : lista.OrderByDescending(a => a.TurmaNome),
            "ultimoDitado" => asc ? lista.OrderBy(a => a.Ultimo == null).ThenBy(a => a.Ultimo) :
                lista.OrderBy(a => a.Ultimo == null).ThenByDescending(a => a.Ultimo),
            _ => asc ? lista.OrderBy(a => a.Media == null).ThenBy(a => a.Media) :
                lista.OrderBy(a => a.Media == null).ThenByDescending(a => a.Media)
        };
        var pagina = await listaOrdenada.ThenBy(a => a.Nome).ThenBy(a => a.TurmaId).ThenBy(a => a.AlunoId)
            .Skip((paginaAlunos - 1) * AlunosPorPagina).Take(AlunosPorPagina + 1).ToListAsync();
        painel.TemMaisAlunos = pagina.Count > AlunosPorPagina;
        painel.Alunos = pagina.Take(AlunosPorPagina).Select(a => new PainelProfessorAlunoDto(a.AlunoId, a.TurmaId,
            a.Nome, a.TurmaNome, a.Media is decimal media ? Math.Round(media, 2) : null, a.Ultimo)).ToList();

        var idsMelhores = melhores.Select(t => t.Id);
        await PreencherErrosPainel(painel, idsMelhores);
        await PreencherPalavrasPainel(painel, tentativas.Select(t => t.Id), paginaPalavras, ordenarPalavras, direcaoPalavras);
        if (turmaId is int id)
        {
            var referencia = MelhoresPainel(TentativasPainel(alunoId.HasValue ? turmas : autorizadas, inicio, fim));
            var dias = await (from t in referencia
                              join s in _context.RespostaSegmentos on t.Id equals s.RespostaDitadoId
                              group s by t.Data.Date into g
                              select new { Dia = g.Key, Total = g.Count(), Acertos = g.Count(s => s.Correto) }).ToListAsync();
            painel.RespostasReferencia = dias.Sum(d => d.Total);
            painel.AcertoReferencia = PercentualPainel(dias.Sum(d => (long)d.Acertos), painel.RespostasReferencia);
            painel.EvolucaoReferencia = EvolucaoPainel(dias.Select(d => (d.Dia, d.Total, d.Acertos)), inicio, agrupamento);
            var comparativo = new PainelProfessorDto { RespostasAvaliadas = painel.RespostasReferencia };
            await PreencherCategoriasPainel(comparativo, referencia.Select(t => t.Id));
            painel.CategoriasReferencia = comparativo.Categorias;
            painel.AlunosComDitado = await alunos.Where(a => tentativas.Any(t => t.AlunoId == a.AlunoId)).CountAsync();
            await PreencherDitadosRecorte(painel, id, alunoId, inicio, fim, tentativas, melhores);
        }
        return painel;
    }

    private static IQueryable<TentativaPainel> MelhoresPainel(IQueryable<TentativaPainel> tentativas) =>
        tentativas.Where(r => !tentativas.Any(o =>
            o.TurmaId == r.TurmaId && o.DitadoId == r.DitadoId && o.AlunoId == r.AlunoId &&
            (o.Nota > r.Nota || (o.Nota == r.Nota && (o.Data < r.Data || (o.Data == r.Data && o.Id < r.Id))))));

    private static List<PainelProfessorEvolucaoDto> EvolucaoPainel(
        IEnumerable<(DateTime Dia, int Total, int Acertos)> dias, DateTime inicio, string agrupamento) =>
        dias.GroupBy(d => agrupamento switch
            {
                "dia" => DateTime.SpecifyKind(d.Dia, DateTimeKind.Utc),
                "mes" => new DateTime(d.Dia.Year, d.Dia.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                _ => inicio.AddDays((d.Dia - inicio).Days / 7 * 7)
            }).OrderBy(g => g.Key)
            .Select(g => new PainelProfessorEvolucaoDto
            {
                Periodo = g.Key, RespostasAvaliadas = g.Sum(d => d.Total),
                AcertoMedio = PercentualPainel(g.Sum(d => (long)d.Acertos), g.Sum(d => (long)d.Total))!.Value
            }).ToList();

    private async Task PreencherDitadosRecorte(PainelProfessorDto painel, int turmaId, int? alunoId,
        DateTime inicio, DateTime fim, IQueryable<TentativaPainel> tentativas, IQueryable<TentativaPainel> melhores)
    {
        var legadas = _context.TurmaDitados.Where(t => t.TurmaId == turmaId &&
            t.DataAtribuicao >= inicio && t.DataAtribuicao < fim)
            .Select(t => new { t.DitadoId, Data = t.DataAtribuicao });
        var modernas = _context.AplicacoesDitados.Where(t => t.TurmaId == turmaId &&
            t.EscolaId == t.Turma.EscolaId && t.DataAtribuicao >= inicio && t.DataAtribuicao < fim &&
            (!alunoId.HasValue || t.Participacoes.Any(p => p.AlunoId == alunoId)))
            .Select(t => new { t.DitadoId, Data = t.DataAtribuicao });
        var previstas = await legadas.Concat(modernas).ToListAsync();
        var realizadas = await tentativas.GroupBy(t => t.DitadoId)
            .Select(g => new { DitadoId = g.Key, Data = g.Max(t => t.Data) }).ToListAsync();
        var datas = previstas.Concat(realizadas).GroupBy(t => t.DitadoId).ToDictionary(g => g.Key, g => g.Max(t => t.Data));
        painel.DitadosPrevistos = datas.Count;
        var ids = (alunoId.HasValue ? realizadas.Select(t => t.DitadoId) : datas.Keys).ToList();
        var notas = await (from t in melhores
                           join s in _context.RespostaSegmentos on t.Id equals s.RespostaDitadoId
                           group s by t.DitadoId into g
                           select new { DitadoId = g.Key, Total = g.Count(), Acertos = g.Count(s => s.Correto) })
            .ToDictionaryAsync(t => t.DitadoId);
        var melhoresDoAluno = alunoId.HasValue
            ? await melhores.Select(t => new { t.DitadoId, t.Id, t.Data }).ToDictionaryAsync(t => t.DitadoId)
            : null;
        var ditados = await _context.Ditados.AsNoTracking().Where(d => ids.Contains(d.Id))
            .Select(d => new { d.Id, d.Titulo, Categorias = d.DitadoCategorias.Select(c => c.Categoria.Nome).ToList() })
            .ToListAsync();
        painel.Ditados = ditados.Select(d =>
        {
            var nota = notas.GetValueOrDefault(d.Id);
            var total = nota?.Total ?? 0;
            var acertos = nota?.Acertos ?? 0;
            var melhor = melhoresDoAluno?.GetValueOrDefault(d.Id);
            return new PainelProfessorDitadoDto(d.Id, d.Titulo, DateTime.SpecifyKind(melhor?.Data ?? datas[d.Id], DateTimeKind.Utc),
                d.Categorias, PercentualPainel(acertos, total), total - acertos, total, melhor?.Id);
        }).OrderByDescending(d => d.Data).ThenByDescending(d => d.DitadoId).ToList();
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

        await PreencherCategoriasPainel(painel, tentativas);
        painel.RespostasAguardandoClassificacao = await segmentos.CountAsync(s =>
            s.AnaliseLlm != null && (s.AnaliseLlm.Estado == LlmAnaliseEstado.Pendente ||
                s.AnaliseLlm.Estado == LlmAnaliseEstado.Processando || s.AnaliseLlm.Estado == LlmAnaliseEstado.Revisao));
    }

    private async Task PreencherCategoriasPainel(PainelProfessorDto painel, IQueryable<int> tentativas)
    {
        var segmentos = _context.RespostaSegmentos.AsNoTracking().Where(s => tentativas.Contains(s.RespostaDitadoId));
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
        painel.Categorias = categorias.GroupBy(c => c.Codigo).Select(g =>
            {
                var rotulo = g.OrderByDescending(c => c.Total).ThenBy(c => c.Nome).First();
                return new PainelProfessorCategoriaDto(g.Key, rotulo.Nome, rotulo.Familia,
                    g.Sum(c => c.Total), painel.RespostasAvaliadas);
            })
            .OrderByDescending(c => c.Ocorrencias).ThenBy(c => c.Nome).ToList();
    }

    private async Task PreencherPalavrasPainel(PainelProfessorDto painel, IQueryable<int> tentativas, int pagina,
        string coluna, string direcao)
    {
        var palavras = _context.RespostaSegmentos.AsNoTracking()
            .Where(s => tentativas.Contains(s.RespostaDitadoId))
            .Select(s => new { Esperada = (s.RespostaEsperada ?? s.Segmento.Conteudo).Trim(), s.Correto })
            .Where(s => s.Esperada != "");
        var ranking = _context.Database.IsRelational()
            ? palavras.GroupBy(s => EF.Functions.Collate(s.Esperada, "utf8mb4_bin"))
            : palavras.GroupBy(s => s.Esperada);
        var contagens = ranking
            .Select(g => new { Palavra = g.Key, Avaliacoes = g.Count(), Erros = g.Count(s => !s.Correto) })
            .Where(p => p.Erros > 0);
        var asc = direcao == "asc";
        var ordenado = coluna switch
        {
            "palavra" => asc ? contagens.OrderBy(p => p.Palavra) : contagens.OrderByDescending(p => p.Palavra),
            "avaliacoes" => asc ? contagens.OrderBy(p => p.Avaliacoes) : contagens.OrderByDescending(p => p.Avaliacoes),
            "percentual" => asc ? contagens.OrderBy(p => 100m * p.Erros / p.Avaliacoes) :
                contagens.OrderByDescending(p => 100m * p.Erros / p.Avaliacoes),
            _ => asc ? contagens.OrderBy(p => p.Erros) : contagens.OrderByDescending(p => p.Erros)
        };
        var dados = await ordenado.ThenBy(p => p.Palavra)
            .Skip((pagina - 1) * PalavrasPorPagina).Take(PalavrasPorPagina + 1).ToListAsync();
        painel.TemMaisPalavras = dados.Count > PalavrasPorPagina;
        painel.Palavras = dados.Take(PalavrasPorPagina)
            .Select(p => new PainelProfessorPalavraDto(p.Palavra, p.Erros, p.Avaliacoes)).ToList();
    }
}
