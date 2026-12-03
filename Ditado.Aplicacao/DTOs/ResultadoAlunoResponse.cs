namespace Ditado.Aplicacao.DTOs;

public sealed record ResultadoAlunoResponse(
    int RespostaDitadoId, int DitadoId, decimal Nota, int TotalLacunas, int Acertos, int Erros,
    IReadOnlyList<DetalheRespostaAlunoDto> Detalhes, string? FeedbackPedagogicoTentativa = null);

public sealed record DetalheRespostaAlunoDto(
    int SegmentoId, string RespostaFornecida, string RespostaEsperada, bool RespostaAusente,
    bool Correto, string? EstadoDica, IReadOnlyList<string> Dicas,
    IReadOnlyList<string> ErrosIdentificados, string? FeedbackPedagogicoErro = null);
