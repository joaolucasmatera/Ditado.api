using System.Threading.Channels;
using Ditado.Aplicacao.Services;

namespace Ditado.API.Pesquisa;

public sealed class ExportacaoPesquisaWorker(IServiceScopeFactory scopes, ILogger<ExportacaoPesquisaWorker> logger)
    : BackgroundService
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, TrabalhoPesquisa> _trabalhos = new();
    private readonly Channel<TrabalhoPesquisa> _fila = Channel.CreateBounded<TrabalhoPesquisa>(1);
    private readonly string _diretorio = Path.Combine(Path.GetTempPath(), "ditado-exportacao-pesquisa");

    public Guid? Solicitar(int usuario, int[] turmas)
    {
        lock (_gate)
        {
            LimparExpirados();
            var anterior = _trabalhos.Values.FirstOrDefault(t => t.Usuario == usuario &&
                t.Turmas.SequenceEqual(turmas) && t.Estado == "preparando");
            if (anterior is not null) return anterior.Id;
            if (_trabalhos.Count >= 4 || _trabalhos.Values.Any(t => t.Estado == "preparando")) return null;
            var id = Guid.NewGuid();
            var trabalho = new TrabalhoPesquisa(id, usuario, turmas, Path.Combine(_diretorio, $"{id:N}.zip"));
            _trabalhos.Add(id, trabalho);
            if (_fila.Writer.TryWrite(trabalho)) return id;
            _trabalhos.Remove(id);
            return null;
        }
    }

    public TrabalhoPesquisa? Obter(Guid id, int usuario)
    {
        lock (_gate)
        {
            LimparExpirados();
            return _trabalhos.TryGetValue(id, out var trabalho) && trabalho.Usuario == usuario ? trabalho : null;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(_diretorio);
        else
            Directory.CreateDirectory(_diretorio, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        foreach (var arquivo in Directory.EnumerateFiles(_diretorio))
        {
            var nome = Path.GetFileName(arquivo).Split('.')[0];
            if (Guid.TryParseExact(nome, "N", out _)) Apagar(arquivo);
        }
        await Task.WhenAll(ProcessarAsync(stoppingToken), LimparPeriodicamenteAsync(stoppingToken));
    }

    private async Task ProcessarAsync(CancellationToken stoppingToken)
    {
        await foreach (var trabalho in _fila.Reader.ReadAllAsync(stoppingToken))
        {
            var resultado = "Pronto";
            try
            {
                using var prazo = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                prazo.CancelAfter(TimeSpan.FromMinutes(10));
                await using var scope = scopes.CreateAsyncScope();
                var professor = scope.ServiceProvider.GetRequiredService<ProfessorService>();
                await professor.GerarExportacaoPesquisaAsync(trabalho.Usuario, trabalho.Turmas, trabalho.Arquivo, prazo.Token);
                await professor.AuditarPesquisaAsync(trabalho.Usuario, trabalho.Id, trabalho.Turmas, resultado, prazo.Token);
            }
            catch (Exception ex)
            {
                resultado = ex is UnauthorizedAccessException ? "Negado" : "Falhou";
                logger.LogWarning("Exportação {Id} encerrada com {Resultado} ({Tipo}).", trabalho.Id, resultado, ex.GetType().Name);
                Apagar(trabalho.Arquivo);
                try
                {
                    using var prazoAuditoria = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<ProfessorService>()
                        .AuditarPesquisaAsync(trabalho.Usuario, trabalho.Id, trabalho.Turmas, resultado, prazoAuditoria.Token);
                }
                catch (Exception erroAuditoria)
                {
                    logger.LogWarning("Não foi possível auditar a exportação {Id} ({Tipo}).", trabalho.Id, erroAuditoria.GetType().Name);
                }
            }

            lock (_gate)
                _trabalhos[trabalho.Id] = trabalho with
                {
                    Estado = resultado == "Pronto" ? "pronto" : "falhou",
                    ExpiraEm = DateTime.UtcNow.AddMinutes(resultado == "Pronto" ? 10 : 1)
                };
        }
    }

    private async Task LimparPeriodicamenteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(ct))
            lock (_gate) LimparExpirados();
    }

    private void LimparExpirados()
    {
        foreach (var trabalho in _trabalhos.Values.Where(t => t.ExpiraEm <= DateTime.UtcNow).ToArray())
            if (Apagar(trabalho.Arquivo)) _trabalhos.Remove(trabalho.Id);
    }

    private bool Apagar(string path)
    {
        try { File.Delete(path); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

public sealed record TrabalhoPesquisa(Guid Id, int Usuario, int[] Turmas, string Arquivo,
    string Estado = "preparando", DateTime? ExpiraEm = null);
