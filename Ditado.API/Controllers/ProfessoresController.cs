using Ditado.Aplicacao.DTOs.Professores;
using Ditado.API.Llm;
using Ditado.Aplicacao.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Ditado.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador,Professor")]
[Produces("application/json")]
public class ProfessoresController : ControllerBase
{
    private readonly ProfessorService _professorService;

    public ProfessoresController(ProfessorService professorService)
    {
        _professorService = professorService;
    }

    /// <summary>
    /// Retorna o painel geral do professor no período observado dos últimos 90 dias.
    /// </summary>
    /// <remarks>
    /// Acerto médio usa as lacunas das melhores tentativas do período, uma por aluno e atribuição.
    /// Ditados realizados conta cada atribuição com pelo menos uma entrega. O ranking de palavras
    /// usa todas as tentativas elegíveis. Todos os dados respeitam o escopo do professor autenticado.
    /// O feedback salvo é incluído quando pertence ao mesmo recorte e continua dentro da retenção.
    /// </remarks>
    /// <param name="paginaAlunos">Página de alunos acompanhados, a partir de 1 (20 itens por página).</param>
    /// <param name="paginaPalavras">Página de palavras com mais erros, a partir de 1 (10 itens por página).</param>
    /// <param name="ordenarPalavras">Coluna da ordenação do ranking: palavra, erros, avaliacoes ou percentual.</param>
    /// <param name="direcaoPalavras">Sentido da ordenação: asc ou desc (padrão).</param>
    /// <param name="ordenarAlunos">Coluna da ordenação de alunos: nome, turma, acerto (padrão) ou ultimoDitado.</param>
    /// <param name="direcaoAlunos">Sentido da ordenação de alunos: asc (padrão) ou desc. Valores ausentes ficam no fim.</param>
    /// <param name="agrupamento">Agrupamento da evolução em UTC: dia, semana (padrão, em blocos de 7 dias a partir do início do recorte) ou mes (mês civil).</param>
    /// <param name="turmaId">Restringe o relatório à turma autorizada e inclui a referência geral.</param>
    /// <param name="alunoId">Restringe a ficha ao aluno ativo da turma e inclui a referência da turma. Exige turmaId.</param>
    /// <response code="200">Painel calculado com sucesso; quando não há dados, os contadores ficam em zero e a média é nula.</response>
    /// <response code="400">Parâmetro de paginação ou agrupamento inválido.</response>
    /// <response code="401">Não autenticado.</response>
    /// <response code="403">Sem permissão para consultar o painel.</response>
    /// <response code="404">Turma ou aluno indisponível no escopo autorizado.</response>
    [HttpGet("painel")]
    [ProducesResponseType(typeof(PainelProfessorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PainelProfessorDto>> ObterPainel(
        [FromServices] FeedbackProfessorService feedbackService, CancellationToken ct,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100000)] int paginaAlunos = 1,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100000)] int paginaPalavras = 1,
        [FromQuery, System.ComponentModel.DataAnnotations.RegularExpression("dia|semana|mes")] string agrupamento = "semana",
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? turmaId = null,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? alunoId = null,
        [FromQuery, System.ComponentModel.DataAnnotations.RegularExpression("palavra|erros|avaliacoes|percentual")] string ordenarPalavras = "erros",
        [FromQuery, System.ComponentModel.DataAnnotations.RegularExpression("asc|desc")] string direcaoPalavras = "desc",
        [FromQuery, System.ComponentModel.DataAnnotations.RegularExpression("nome|turma|acerto|ultimoDitado")] string ordenarAlunos = "acerto",
        [FromQuery, System.ComponentModel.DataAnnotations.RegularExpression("asc|desc")] string direcaoAlunos = "asc")
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var professorId)) return Unauthorized();
        if (alunoId.HasValue && !turmaId.HasValue) return BadRequest();
        var painel = turmaId is int id
            ? await _professorService.ObterRecortePainelAsync(professorId, id, alunoId, paginaAlunos, paginaPalavras,
                agrupamento, ordenarPalavras, direcaoPalavras, ordenarAlunos, direcaoAlunos)
            : await _professorService.ObterPainelAsync(professorId, paginaAlunos, paginaPalavras,
                agrupamento, ordenarPalavras, direcaoPalavras, ordenarAlunos, direcaoAlunos);
        if (painel is null) return NotFound();
        painel.Feedback = await feedbackService.BuscarAsync(professorId, painel, ct);
        return Ok(painel);
    }

    /// <summary>Lista as lacunas avaliadas que compõem um intervalo do gráfico de evolução.</summary>
    /// <param name="de">Primeiro dia em UTC, inclusivo.</param>
    /// <param name="ate">Último dia em UTC, inclusivo.</param>
    /// <param name="turmaId">Turma autorizada. Sem filtro, consulta todas as turmas autorizadas.</param>
    /// <param name="alunoId">Aluno ativo da turma, quando informado. Exige turmaId.</param>
    /// <param name="pagina">Página da consulta, com até 30 respostas.</param>
    /// <param name="ct">Cancelamento da solicitação.</param>
    /// <response code="200">Respostas das melhores tentativas no recorte de 90 dias e no intervalo informado.</response>
    /// <response code="400">Intervalo, paginação ou escopo inválido.</response>
    /// <response code="401">Não autenticado.</response>
    /// <response code="403">Perfil sem permissão.</response>
    /// <response code="404">Turma ou aluno indisponível no escopo autorizado.</response>
    [HttpGet("painel/respostas")]
    [ProducesResponseType(typeof(RespostasPeriodoProfessorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RespostasPeriodoProfessorDto>> ListarRespostasPainel(CancellationToken ct,
        [FromQuery, Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] DateOnly de,
        [FromQuery, Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] DateOnly ate,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? turmaId = null,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? alunoId = null,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100000)] int pagina = 1)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var professorId)) return Unauthorized();
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        if (de > ate || de < hoje.AddDays(-89) || ate > hoje || (alunoId.HasValue && !turmaId.HasValue))
            return BadRequest();
        var respostas = await _professorService.ListarRespostasPeriodoAsync(professorId, turmaId, alunoId, de, ate, pagina, ct);
        return respostas is null ? NotFound() : Ok(respostas);
    }

    /// <summary>Gera ou atualiza o feedback pedagógico do recorte autorizado do professor.</summary>
    /// <remarks>Envia ao provedor apenas os agregados do recorte. Se a geração falhar, o feedback anterior continua disponível no GET do painel.</remarks>
    /// <param name="client">Cliente de feedback pedagógico.</param>
    /// <param name="feedbackService">Serviço de leitura e persistência do feedback.</param>
    /// <param name="geracoes">Coordena as gerações simultâneas nesta instância da API.</param>
    /// <param name="ct">Cancelamento da solicitação.</param>
    /// <param name="regenerar">Quando verdadeiro, gera um novo feedback com os agregados atuais. O padrão é reutilizar o feedback salvo, se disponível.</param>
    /// <param name="turmaId">Turma autorizada para o feedback, quando informado.</param>
    /// <param name="alunoId">Aluno ativo da turma, quando informado. Exige turmaId.</param>
    /// <response code="200">Feedback salvo, com texto, data de geração e identificação do provedor/modelo de IA quando disponível.</response>
    /// <response code="400">O recorte não possui respostas suficientes para a análise.</response>
    /// <response code="401">Não autenticado.</response>
    /// <response code="403">Sem permissão para consultar o recorte.</response>
    /// <response code="409">Já existe uma geração de feedback em andamento para o professor autenticado.</response>
    /// <response code="404">Turma ou aluno indisponível no escopo autorizado.</response>
    /// <response code="503">A geração de feedback está indisponível.</response>
    [HttpPost("painel/feedback")]
    [ProducesResponseType(typeof(PainelProfessorFeedbackDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PainelProfessorFeedbackDto>> GerarFeedbackPainel(
        [FromServices] FeedbackProfessorClient client, [FromServices] FeedbackProfessorService feedbackService,
        [FromServices] FeedbackProfessorGeracoes geracoes, CancellationToken ct, [FromQuery] bool regenerar = false,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? turmaId = null,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? alunoId = null)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var professorId)) return Unauthorized();
        if (alunoId.HasValue && !turmaId.HasValue) return BadRequest();
        if (!geracoes.TentarIniciar(professorId))
            return Conflict(new { mensagem = "Já existe uma geração de feedback em andamento." });

        try
        {
            var painel = turmaId is int id
                ? await _professorService.ObterRecortePainelAsync(professorId, id, alunoId)
                : await _professorService.ObterPainelAsync(professorId);
            if (painel is null) return NotFound();
            if (painel.RespostasAvaliadas == 0) return BadRequest(new { mensagem = "O recorte não tem respostas avaliadas." });
            if (!regenerar && await feedbackService.BuscarAsync(professorId, painel, ct) is { } anterior)
                return Ok(anterior);

            var gerado = await client.GerarAsync(painel, ct);
            if (gerado is null) return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensagem = "Não foi possível gerar o feedback." });
            var salvo = await feedbackService.SalvarAsync(professorId, painel, gerado.Texto,
                FeedbackProfessorClient.PromptVersao, gerado.Provedor, gerado.Modelo, ct);
            return salvo is null ? Forbid() : Ok(salvo);
        }
        finally
        {
            geracoes.Concluir(professorId);
        }
    }

    /// <summary>
    /// Lista todos os ditados atribu�dos pelo professor logado
    /// </summary>
    /// <remarks>
    /// Retorna os ditados atribuídos às turmas em que o professor é responsável ou coprofessor.
    /// 
    /// **Ordena��o:** Data limite ASC (vencidos primeiro)
    /// 
    /// **Inclui:**
    /// - Dados da turma (nome, s�rie, ano letivo)
    /// - Dados do ditado (t�tulo, descri��o, categorias)
    /// - Data de atribui��o e data limite
    /// - **% de conclus�o** (quantos alunos j� fizeram)
    /// - **Nota média** (baseada no melhor resultado de cada aluno)
    /// 
    /// **Critério:** considera o melhor resultado de cada aluno; todas as tentativas permanecem preservadas.
    /// 
    /// **Exemplo de resposta:**
    /// 
    ///     [
    ///       {
    ///         "turmaId": 5,
    ///         "turmaNome": "5� Ano A",
    ///         "ditadoId": 10,
    ///         "ditadoTitulo": "Ortografia B�sica",
    ///         "dataLimite": "2024-12-10T23:59:59Z",
    ///         "vencido": true,
    ///         "totalAlunos": 25,
    ///         "alunosQueFizeram": 18,
    ///         "percentualConclusao": 72.0,
    ///         "notaMedia": 78.5
    ///       }
    ///     ]
    /// </remarks>
    /// <returns>Lista de ditados atribu�dos</returns>
    /// <param name="turmaId">Quando informado, limita a lista à turma autorizada.</param>
    /// <response code="400">Identificador de turma inválido.</response>
    /// <response code="200">Lista retornada com sucesso</response>
    /// <response code="401">N�o autenticado</response>
    /// <response code="403">Sem permiss�o (apenas Professor e Admin)</response>
    [HttpGet("meus-ditados-atribuidos")]
    [ProducesResponseType(typeof(List<DitadoAtribuidoResumoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<DitadoAtribuidoResumoDto>>> ListarMeusDitadosAtribuidos(
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] int? turmaId = null)
    {
        var professorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        var resultado = await _professorService.ListarMeusDitadosAtribuidosAsync(professorId, turmaId);
        return Ok(resultado);
    }

    /// <summary>
    /// Obt�m detalhes de um ditado atribu�do a uma turma (drill-down)
    /// </summary>
    /// <remarks>
    /// Retorna informa��es detalhadas sobre os resultados dos alunos em um ditado espec�fico.
    /// 
    /// **Inclui:**
    /// 
    /// **1. Lista de Alunos:**
    /// - Nome, matr�cula
    /// - Se fez o ditado
    /// - Data de entrega do melhor resultado
    /// - Nota do melhor resultado
    /// - Erro mais comum
    /// - Se entregou atrasado
    /// 
    /// **2. Gr�fico de Erros por Tipo:**
    /// - Agrega��o de todos os erros da turma
    /// - Considera o melhor resultado de cada aluno
    /// - Inclui achados por Código e LLM com a origem e o ID do catálogo quando disponível.
    /// - Cada categoria conta uma vez por lacuna. Para LLM, tipoErroId é 0.
    /// - Os contadores de lacunas incorretas sem classificação e aguardando LLM distinguem ausência de achados de ausência de erros.
    /// - Exemplo: `[{ tipoErroId: 0, erroCatalogoId: 31, origem: "LLM", descricaoCurta: "Concordância verbal", quantidade: 1 }]`
    /// 
    /// **3. Gr�fico de Erros por Palavra:**
    /// - Lista de palavras (lacunas) do ditado
    /// - Quantidade de alunos que erraram cada palavra
    /// - Percentual de erro em rela��o aos alunos que fizeram
    /// - Considera o melhor resultado de cada aluno
    /// - Ordenado pela ordem das palavras no ditado
    /// 
    /// **Critério:** considera o melhor resultado de cada aluno; todas as tentativas permanecem preservadas.
    /// 
    /// **Exemplo de resposta:**
    /// 
    ///     {
    ///       "turmaId": 5,
    ///       "turmaNome": "5� Ano A",
    ///       "ditadoId": 10,
    ///       "ditadoTitulo": "Ortografia B�sica",
    ///       "totalAlunos": 25,
    ///       "alunosQueFizeram": 18,
    ///       "percentualConclusao": 72.0,
    ///       "notaMedia": 78.5,
    ///       "alunos": [
    ///         {
    ///           "alunoId": 100,
    ///           "nome": "Jo�o Silva",
    ///           "matricula": "2024001",
    ///           "fez": true,
    ///           "dataEntrega": "2024-12-08T14:30:00Z",
    ///           "nota": 85.5,
    ///           "numeroTentativas": 3,
    ///           "erroMaisComum": "Erro de acentua��o",
    ///           "atrasado": false
    ///         }
    ///       ],
    ///       "errosPorTipo": [
    ///         {
    ///           "tipoErroId": 2,
    ///           "descricao": "Erro de acentua��o",
    ///           "descricaoCurta": "Acentua��o",
    ///           "quantidade": 12
    ///         },
    ///         {
    ///           "tipoErroId": 1,
    ///           "descricao": "Erro ortogr�fico",
    ///           "descricaoCurta": "Ortografia",
    ///           "quantidade": 8
    ///         }
    ///       ],
    ///       "errosPorCategoria": [
    ///         {
    ///           "categoriaPedagogica": { "codigo": "HIBRIDO_ACENTUACAO", "nome": "Acentuação", "familia": "Híbrida" },
    ///           "quantidade": 12
    ///         },
    ///         { "categoriaPedagogica": null, "quantidade": 1 }
    ///       ],
    ///       "errosPorPalavra": [
    ///         {
    ///           "palavra": "cachorro",
    ///           "quantidadeErros": 12,
    ///           "percentualErro": 66.67
    ///         },
    ///         {
    ///           "palavra": "�rvore",
    ///           "quantidadeErros": 15,
    ///           "percentualErro": 83.33
    ///         },
    ///         {
    ///           "palavra": "tr�s",
    ///           "quantidadeErros": 8,
    ///           "percentualErro": 44.44
    ///         }
    ///       ]
    ///     }
    /// </remarks>
    /// <param name="turmaId">ID da turma</param>
    /// <param name="ditadoId">ID do ditado</param>
    /// <returns>Detalhes da atribui��o com resultados dos alunos</returns>
    /// <response code="200">Detalhes retornados com sucesso</response>
    /// <response code="401">N�o autenticado</response>
    /// <response code="403">Sem permiss�o (turma n�o pertence ao professor)</response>
    /// <response code="404">Atribui��o n�o encontrada</response>
    [HttpGet("turmas/{turmaId}/ditados/{ditadoId}/resultados")]
    [ProducesResponseType(typeof(DitadoAtribuidoDetalheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DitadoAtribuidoDetalheDto>> ObterDetalhesAtribuicao(int turmaId, int ditadoId)
    {
        var professorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        var resultado = await _professorService.ObterDetalhesAtribuicaoAsync(turmaId, ditadoId, professorId);

        if (resultado == null)
            return NotFound(new { mensagem = "Atribui��o n�o encontrada ou voc� n�o tem permiss�o para visualiz�-la." });

        return Ok(resultado);
    }

    /// <summary>
    /// Lista o histórico de tentativas de um aluno em um ditado atribuído à turma.
    /// </summary>
    /// <remarks>
    /// O professor responsável ou coprofessor com vínculo na escola consulta as tentativas em ordem da mais recente para a
    /// mais antiga. Cada item traz a data e o resultado com nota, lacunas e classificações por origem.
    /// Cada achado traz categoriaPedagogica (codigo, nome e familia) preservada no histórico, ou nula
    /// quando ausente. Exemplo de categoria: {"codigo":"HIBRIDO_ACENTUACAO","nome":"Acentuação","familia":"Híbrida"}.
    /// Quando registrado, cada achado LLM inclui modeloLlm, o identificador efetivo da classificacao.
    /// Exemplo de item: {"dataRealizacao":"2026-11-23T14:30:00Z","resultado":{"respostaDitadoId":12,"nota":80,"totalLacunas":5,"acertos":4,"erros":1}}.
    /// </remarks>
    /// <param name="turmaId">ID da turma em que o docente é responsável ou coprofessor.</param>
    /// <param name="ditadoId">ID do ditado atribuído à turma.</param>
    /// <param name="alunoId">ID do aluno vinculado à atribuição.</param>
    /// <response code="200">Histórico do aluno no ditado da turma.</response>
    /// <response code="401">Autenticação necessária.</response>
    /// <response code="403">Papel de professor ou administrador necessário.</response>
    /// <response code="404">Histórico indisponível para a turma, o aluno ou o ditado informados.</response>
    [HttpGet("turmas/{turmaId:int}/alunos/{alunoId:int}/ditados/{ditadoId:int}/tentativas")]
    [ProducesResponseType(typeof(List<TentativaAlunoProfessorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TentativaAlunoProfessorDto>>> ListarTentativasAluno(
        int turmaId, int ditadoId, int alunoId)
    {
        var professorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        var tentativas = await _professorService.ListarTentativasAlunoAsync(turmaId, ditadoId, alunoId, professorId);
        return tentativas is null
            ? NotFound(new { mensagem = "Histórico indisponível para esta turma, aluno e ditado." })
            : Ok(tentativas);
    }
}

