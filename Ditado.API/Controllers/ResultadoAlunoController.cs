using System.Security.Claims;
using Ditado.Aplicacao.DTOs;
using Ditado.Aplicacao.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ditado.API.Controllers;

[ApiController]
[Route("api/Alunos/tentativas")]
[Authorize(Roles = "Aluno")]
public sealed class ResultadoAlunoController(AlunoService alunoService) : ControllerBase
{
    /// <summary>Consulta a correção de uma tentativa do aluno autenticado.</summary>
    /// <remarks>
    /// Requer vínculo ativo na escola registrada na tentativa. Inclui nota, gabarito, escrita do aluno
    /// e dicas do catálogo para lacunas incorretas. Quando ausentes, as dicas são uma lista vazia.
    /// errosIdentificados lista somente os nomes dos erros confirmados em cada lacuna incorreta.
    /// feedbackPedagogicoErro contém a dica da IA por lacuna e feedbackPedagogicoTentativa contém o feedback geral.
    /// Ambos são nulos até que o texto correspondente esteja disponível.
    /// ditadoId identifica o ditado para consultar as outras tentativas do mesmo aluno.
    /// estadoDica indica Aguardando, EmRevisao ou Indisponivel. Nos demais casos é nulo.
    /// </remarks>
    /// <param name="tentativaId">Identificador retornado na submissão ou no histórico.</param>
    /// <response code="200">Resultado da tentativa.</response>
    /// <response code="401">Token ausente ou inválido.</response>
    /// <response code="403">Perfil diferente de Aluno.</response>
    /// <response code="404">Tentativa indisponível ao aluno.</response>
    [HttpGet("{tentativaId:int}/resultado")]
    [ProducesResponseType(typeof(ResultadoAlunoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResultadoAlunoResponse>> ObterMeuResultado(int tentativaId)
    {
        var alunoId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var resultado = await alunoService.ObterMeuResultadoAsync(alunoId, tentativaId);
        return resultado is null ? NotFound() : Ok(resultado);
    }
}
