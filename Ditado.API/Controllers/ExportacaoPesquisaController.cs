using System.Security.Claims;
using Ditado.API.Pesquisa;
using Ditado.Aplicacao.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ditado.API.Controllers;

/// <summary>Gera e baixa microdados de pesquisa limitados às turmas do professor.</summary>
[ApiController]
[Authorize(Roles = "Professor")]
[Route("api/exportacoes/pesquisa")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExportacaoPesquisaController(ProfessorService professor, ExportacaoPesquisaWorker worker) : ControllerBase
{
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Inicia a preparação dos dois CSVs em um ZIP temporário.</summary>
    /// <response code="202">Exportação aceita. Use o ID para consultar o andamento.</response>
    /// <response code="403">Professor sem acesso a turmas.</response>
    /// <response code="409">A instância já está preparando um arquivo ou atingiu o limite de arquivos temporários.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Solicitar(CancellationToken ct)
    {
        var turmas = await professor.EscopoPesquisaAsync(UsuarioId, ct);
        if (turmas.Length == 0)
        {
            await professor.AuditarPesquisaAsync(UsuarioId, Guid.NewGuid(), turmas, "Negado", ct);
            return Forbid();
        }
        var id = worker.Solicitar(UsuarioId, turmas);
        return id is null
            ? Conflict(new { mensagem = "Há outra exportação em andamento. Tente novamente em instantes." })
            : AcceptedAtAction(nameof(Estado), new { id }, new { id });
    }

    /// <summary>Consulta o estado de uma exportação solicitada pelo professor autenticado.</summary>
    /// <param name="id">Identificador retornado ao solicitar a exportação.</param>
    /// <response code="200">Estado: preparando, pronto ou falhou.</response>
    /// <response code="404">Identificador indisponível ou expirado.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Estado(Guid id)
    {
        var trabalho = worker.Obter(id, UsuarioId);
        return trabalho is null ? NotFound() : Ok(new { trabalho.Estado });
    }

    /// <summary>Baixa o ZIP pronto após verificar novamente o acesso às turmas exportadas.</summary>
    /// <param name="id">Identificador da exportação pronta.</param>
    /// <response code="200">ZIP com respostas.csv e classificacoes.csv.</response>
    /// <response code="403">O professor perdeu o acesso a uma turma exportada.</response>
    /// <response code="404">Arquivo indisponível, incompleto ou expirado.</response>
    [HttpGet("{id:guid}/arquivo")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Baixar(Guid id, CancellationToken ct)
    {
        var trabalho = worker.Obter(id, UsuarioId);
        if (trabalho is not { Estado: "pronto" }) return NotFound();

        var atual = await professor.EscopoPesquisaAsync(UsuarioId, ct);
        if (trabalho.Turmas.Except(atual).Any())
        {
            await professor.AuditarPesquisaAsync(UsuarioId, id, trabalho.Turmas, "Negado", ct);
            return Forbid();
        }

        FileStream arquivo;
        try { arquivo = System.IO.File.OpenRead(trabalho.Arquivo); }
        catch (FileNotFoundException) { return NotFound(); }
        try
        {
            await professor.AuditarPesquisaAsync(UsuarioId, id, trabalho.Turmas, "DownloadAutorizado", ct);
            return File(arquivo, "application/zip", "ditado-base-de-pesquisa.zip");
        }
        catch
        {
            await arquivo.DisposeAsync();
            throw;
        }
    }
}
