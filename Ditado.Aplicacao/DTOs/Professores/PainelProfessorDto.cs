namespace Ditado.Aplicacao.DTOs.Professores;

public sealed class PainelProfessorDto
{
    public DateTime PeriodoInicio { get; set; }
    public DateTime PeriodoFim { get; set; }
    public int TurmasAcompanhadas { get; set; }
    public int AlunosAcompanhados { get; set; }
    public decimal? AcertoMedio { get; set; }
    public int RespostasAvaliadas { get; set; }
    public int DitadosRealizados { get; set; }
    public string ReferenciaComparativa { get; set; } = "Média das turmas autorizadas no período";
    public List<PainelProfessorEvolucaoDto> Evolucao { get; set; } = new();
    public List<PainelProfessorTurmaDto> Turmas { get; set; } = new();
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
