namespace Ditado.Aplicacao.DTOs;

public sealed record ResultadoAlunoResponse(
    int RespostaDitadoId, decimal Nota, int TotalLacunas, int Acertos, int Erros,
    IReadOnlyList<DetalheRespostaAlunoDto> Detalhes);

public sealed record DetalheRespostaAlunoDto(
    int SegmentoId, string RespostaFornecida, string RespostaEsperada, bool RespostaAusente,
    bool Correto, string? EstadoDica, IReadOnlyList<string> Dicas);
