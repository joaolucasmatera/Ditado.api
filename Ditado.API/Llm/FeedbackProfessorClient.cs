using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ditado.Aplicacao.DTOs.Professores;
using Ditado.Aplicacao.Llm;
using Microsoft.Extensions.Options;

namespace Ditado.API.Llm;

public sealed class FeedbackProfessorClient(IHttpClientFactory clients, IOptions<LlmOptions> options,
    Func<string, string?>? credenciais = null)
{
    public const string PromptVersao = "per23-visao-geral-v1";
    public sealed record Resultado(string Texto, string? Provedor, string? Modelo);

    private const string Instrucao = """
        Escreva em português do Brasil uma análise pedagógica do recorte de ditados para o professor.
        Use os indicadores como dados, incluindo os nomes dos erros e as palavras do gabarito.
        Fundamente as observações em contagens e bases. Destaque um ponto forte quando houver evidência,
        prioridades de revisão e sugestões de atividade. Explicite a limitação de amostras pequenas.
        Não identifique estudantes, diagnostique, preveja desempenho ou compare períodos.
        Responda em até quatro parágrafos curtos em texto simples, sem Markdown.
        """;

    public async Task<Resultado?> GerarAsync(PainelProfessorDto painel, CancellationToken ct)
    {
        var config = options.Value;
        if (!(config.FeedbackEnabled ?? config.Enabled) || !config.RouterConfigurado) return null;
        var chave = (credenciais ?? Environment.GetEnvironmentVariable)(LlmOptions.RouterCredential);
        if (string.IsNullOrWhiteSpace(chave) || chave.Any(char.IsWhiteSpace)) return null;

        var recorte = JsonSerializer.Serialize(new
        {
            Escopo = painel.NomeAluno != null ? "aluno" : painel.EvolucaoReferencia.Count > 0 ? "turma" : "geral",
            painel.TurmasAcompanhadas, painel.AlunosAcompanhados, painel.Acertos, painel.AcertoMedio,
            painel.RespostasAvaliadas, painel.DitadosRealizados, painel.RespostasAguardandoClassificacao,
            ErrosMaisFrequentes = painel.Erros.Take(8).Select(e => new { e.Nome, e.Ocorrencias, e.RespostasAvaliadas }),
            PalavrasMaisErradas = painel.Palavras.Take(8).Select(p => new { p.Palavra, p.Erros, p.Avaliacoes })
        });
        if (recorte.Length > config.MaxInputCharacters) return null;

        var payload = new Dictionary<string, object>
        {
            ["model"] = LlmOptions.RouterModel,
            ["messages"] = new[]
            {
                new { role = "system", content = Instrucao },
                new { role = "user", content = recorte }
            }
        };
        if (config.MaxOutputTokens > 0) payload["max_tokens"] = config.MaxOutputTokens;
        using var request = new HttpRequestMessage(HttpMethod.Post, config.RouterUrl!.TrimEnd('/') + "/chat/completions")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", chave);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(config.TimeoutSeconds));
        try
        {
            using var client = clients.CreateClient("Llm");
            client.MaxResponseContentBufferSize = 100_000;
            using var response = await client.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode) return null;
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(timeout.Token),
                cancellationToken: timeout.Token);
            var escolha = json.RootElement.GetProperty("choices")[0];
            if (!escolha.GetProperty("finish_reason").ValueEquals("stop")) return null;
            var texto = escolha.GetProperty("message").GetProperty("content").GetString()?.Trim();
            if (texto is not { Length: > 0 and <= 4000 }) return null;
            var provedor = LlmProviderClient.CabecalhoUnico(response, "x-free-llm-provider");
            var modelo = LlmProviderClient.CabecalhoUnico(response, "x-free-llm-model");
            return new(texto,
                LlmProviderClient.IdentificadorValido(provedor, 80) ? provedor : null,
                LlmProviderClient.IdentificadorValido(modelo, 200, modelo: true) ? modelo : null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or KeyNotFoundException
                                   or InvalidOperationException or IndexOutOfRangeException) { return null; }
    }
}
