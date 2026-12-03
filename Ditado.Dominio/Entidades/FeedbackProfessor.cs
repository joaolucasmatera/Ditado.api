namespace Ditado.Dominio.Entidades;

public sealed class FeedbackProfessor
{
    public long Id { get; set; }
    public int ProfessorId { get; set; }
    public int? EscolaId { get; set; }
    public string Escopo { get; set; } = string.Empty;
    public DateTime PeriodoInicio { get; set; }
    public DateTime PeriodoFim { get; set; }
    public DateTime CriadoEm { get; set; }
    public string Texto { get; set; } = string.Empty;
    public string PromptVersao { get; set; } = string.Empty;
    public string? Provedor { get; set; }
    public string? Modelo { get; set; }
}
