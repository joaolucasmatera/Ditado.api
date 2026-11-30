using Ditado.Aplicacao.Services;

namespace Ditado.API.Llm;

public sealed class FeedbackProfessorRetentionWorker(IServiceScopeFactory scopes,
    ILogger<FeedbackProfessorRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var feedback = scope.ServiceProvider.GetRequiredService<FeedbackProfessorService>();
                await feedback.RemoverExpiradosAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError("Falha na retenção de feedback dos professores: {Tipo}", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
