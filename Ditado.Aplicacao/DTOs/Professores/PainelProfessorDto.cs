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
}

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
    public int RespostasAvaliadas { get; set; }
    public decimal? AcertoMedio { get; set; }
}
