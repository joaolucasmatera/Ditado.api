namespace Ditado.Aplicacao.DTOs.Professores;

public sealed class PainelProfessorDto
{
    public DateTime PeriodoInicio { get; set; }
    public DateTime PeriodoFim { get; set; }
    public int TurmasAcompanhadas { get; set; }
    public int AlunosAcompanhados { get; set; }
    public decimal? AcertoMedio { get; set; }
    public long Acertos { get; set; }
    public int RespostasAvaliadas { get; set; }
    public int DitadosRealizados { get; set; }
    public string ReferenciaComparativa { get; set; } = "Média das turmas autorizadas no período";
    public List<PainelProfessorEvolucaoDto> Evolucao { get; set; } = new();
    public List<PainelProfessorEvolucaoDto> EvolucaoReferencia { get; set; } = new();
    public List<PainelProfessorCategoriaDto> CategoriasReferencia { get; set; } = new();
    public int RespostasReferencia { get; set; }
    public decimal? AcertoReferencia { get; set; }
    public string? NomeAluno { get; set; }
    public int AlunosComDitado { get; set; }
    public int DitadosPrevistos { get; set; }
    public List<PainelProfessorDitadoDto> Ditados { get; set; } = new();
    public List<PainelProfessorTurmaDto> Turmas { get; set; } = new();
    public List<PainelProfessorAlunoDto> Alunos { get; set; } = new();
    public bool TemMaisAlunos { get; set; }
    public List<PainelProfessorErroDto> Erros { get; set; } = new();
    public List<PainelProfessorCategoriaDto> Categorias { get; set; } = new();
    public int RespostasAguardandoClassificacao { get; set; }
    public List<PainelProfessorPalavraDto> Palavras { get; set; } = new();
    public bool TemMaisPalavras { get; set; }
    public PainelProfessorFeedbackDto? Feedback { get; set; }
    internal string? FeedbackEscopo { get; set; }
    internal int? FeedbackEscolaId { get; set; }
    internal int? TurmaId { get; set; }
    internal int? AlunoId { get; set; }
}

public sealed record PainelProfessorDitadoDto(int DitadoId, string Titulo, DateTime Data,
    List<string> Categorias, decimal? Nota, int Erros, int Lacunas, int? MelhorTentativaId);

public sealed record RespostaPeriodoProfessorDto(int Id, string Turma, string Aluno, string Ditado,
    DateTime Data, string Esperada, string Fornecida, bool Correta, bool Ausente);

public sealed record RespostasPeriodoProfessorDto(IReadOnlyList<RespostaPeriodoProfessorDto> Respostas, bool TemMais);

public sealed record PainelProfessorFeedbackDto(string Texto, DateTime CriadoEm, string? Provedor, string? Modelo);

public sealed record PainelProfessorAlunoDto(int AlunoId, int TurmaId, string Nome, string TurmaNome,
    decimal? AcertoMedio, DateTime? UltimoDitado);

public sealed record PainelProfessorErroDto(string Nome, int Ocorrencias, int RespostasAvaliadas);

public sealed record PainelProfessorCategoriaDto(string Codigo, string Nome, string? Familia, int Ocorrencias, int RespostasAvaliadas);

public sealed record PainelProfessorPalavraDto(string Palavra, int Erros, int Avaliacoes)
{
    public decimal PercentualErros => Math.Round(100m * Erros / Avaliacoes, 2);
}

public sealed class PainelProfessorEvolucaoDto
{
    public DateTime Periodo { get; set; }
    public decimal AcertoMedio { get; set; }
    public int RespostasAvaliadas { get; set; }
}

public sealed class PainelProfessorTurmaDto
{
    public int TurmaId { get; set; }
    public string TurmaNome { get; set; } = string.Empty;
    public int Serie { get; set; }
    public int AlunosAcompanhados { get; set; }
    public int DitadosRealizados { get; set; }
    /// <summary>Todas as tentativas elegíveis da turma no período do painel.</summary>
    public int TotalTentativas { get; set; }
    /// <summary>Ditados distintos atualmente atribuídos à turma, independentemente da data da atribuição.</summary>
    public int DitadosAtribuidos { get; set; }
    public int RespostasAvaliadas { get; set; }
    public decimal? AcertoMedio { get; set; }
}
