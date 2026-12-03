using Ditado.Aplicacao.DTOs;
using Ditado.Aplicacao.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ditado.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class DitadosController : ControllerBase
{
	private readonly DitadoService _ditadoService;
	private readonly VisibilidadeService _visibilidadeService;

	public DitadosController(DitadoService ditadoService, VisibilidadeService visibilidadeService)
	{
		_ditadoService = ditadoService;
		_visibilidadeService = visibilidadeService;
	}

	/// <summary>Altera a visibilidade de um ditado existente.</summary>
	/// <remarks>Valida todos os erros selecionados no novo nível e destino antes de alterar a publicação vigente.
	/// Para mudar a seleção e a visibilidade no mesmo salvamento, use PUT /api/Ditados/{id}.</remarks>
	/// <param name="id">ID do ditado.</param>
	/// <param name="request">Nível de visibilidade, escola e turmas alvo quando aplicável.</param>
	/// <response code="204">Publicação atualizada.</response>
	/// <response code="400">Seleção incompatível, destino inválido ou publicação indisponível no escopo informado.</response>
	/// <response code="401">Sessão ausente ou inválida.</response>
	/// <response code="403">Perfil sem permissão.</response>
	[HttpPost("{id}/visibilidade")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult> AlterarVisibilidade(int id, [FromBody] AlterarVisibilidadeRequest request)
	{
		try
		{
			var atorId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
			await _visibilidadeService.PublicarDitadoAsync(id, request.Nivel, request.EscolaId, request.TurmaIds, atorId);
			return NoContent();
		}
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	[HttpPost("{id}/arquivar")]
	[Authorize(Roles = "Administrador,Professor")]
	public async Task<ActionResult> Arquivar(int id)
	{
		try { await _visibilidadeService.ArquivarDitadoAsync(id, int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0")); return NoContent(); }
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	[HttpPost("{id}/restaurar")]
	[Authorize(Roles = "Administrador,Professor")]
	public async Task<ActionResult> Restaurar(int id)
	{
		try { await _visibilidadeService.RestaurarDitadoAsync(id, int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0")); return NoContent(); }
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	/// <summary>
	/// Cria um novo ditado
	/// </summary>
	/// <remarks>
	/// Apenas Administradores e Professores podem criar ditados.
	/// 
	/// **Como funciona:**
	/// 1. Envie um texto corrido com palavras entre **colchetes** `[palavra]`
	/// 2. O sistema automaticamente transforma palavras entre colchetes em **lacunas** (campos vazios)
	/// 3. O restante do texto permanece como **texto fixo** (não editável)
	/// 4. Envie o áudio completo da leitura do ditado em Base64
	/// 
	/// **Exemplo de texto com marcações:**
	/// 
	///     "O [cachorro] late muito alto. A [gata] mia baixinho."
	///     
	/// **Resultado para o aluno:**
	/// - Texto fixo: "O "
	/// - **Lacuna 1**: campo vazio (resposta esperada: "cachorro")
	/// - Texto fixo: " late muito alto. A "
	/// - **Lacuna 2**: campo vazio (resposta esperada: "gata")
	/// - Texto fixo: " mia baixinho."
	/// 
	/// **Regras:**
	/// - Use colchetes [palavra] para marcar lacunas
	/// - Mantenha pontuação e espaços fora dos colchetes
	/// - O áudio deve ser o ditado completo (não apenas as palavras isoladas)
	/// - Formatos de áudio recomendado: Opus
	/// - Envie `erroCatalogoIds` com pelo menos um ID de erro ativo acessível no contexto escolar.
	/// - Para publicar na criação, envie `visibilidade` com nível, escola e turmas alvo quando aplicável.
	///   Exemplo de publicação pública: `"visibilidade": { "nivel": 1, "turmaIds": [] }`.
	/// - Todos os erros precisam ter visibilidade igual ou mais ampla e cobrir a escola ou todas as turmas alvo.
	/// - Ao omitir `visibilidade`, o ditado é salvo sem publicação.
	/// </remarks>
	/// <param name="request">Dados do ditado a ser criado</param>
	/// <returns>Ditado criado</returns>
	/// <response code="201">Ditado criado com sucesso</response>
	/// <response code="400">Dados inválidos, seleção vazia ou erro incompatível com a visibilidade ou destino.</response>
	/// <response code="401">Não autenticado</response>
	/// <response code="403">Sem permissão (apenas Admin e Professor)</response>
	/// <response code="409">A seleção foi registrada em outra operação simultânea. Tente salvar novamente.</response>
	[HttpPost]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(typeof(DitadoResponse), StatusCodes.Status201Created)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<DitadoResponse>> CriarDitado([FromBody] CriarDitadoRequest request)
	{
		var usuarioId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
		try
		{
			var resultado = await _ditadoService.CriarDitadoAsync(request, usuarioId);
			return CreatedAtAction(nameof(ObterDitadoParaRealizar), new { id = resultado.Id }, resultado);
		}
		catch (UnauthorizedAccessException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message }); }
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
		catch (DbUpdateConcurrencyException) { return Conflict(new { mensagem = "A seleção mudou durante a gravação. Tente novamente." }); }
	}

	/// <summary>
	/// Lista todos os ditados disponíveis
	/// </summary>
	/// <remarks>
	/// Retorna uma lista de ditados com diferentes visibilidades por perfil:
	/// 
	/// **Administrador/Professor:**
	/// - Vê todos os ditados cadastrados no sistema
	/// 
	/// **Aluno:**
	/// - Vê apenas ditados atribuídos às suas turmas
	/// - Não vê ditados não atribuídos
	/// 
	/// **Informações retornadas:**
	/// - ID, Título, Descrição
	/// - Autor do ditado
	/// - Categorias associadas
	/// - Data de criação
	/// 
	/// **Não inclui:** Conteúdo completo nem áudio.
	/// </remarks>
	/// <returns>Lista de ditados</returns>
	/// <response code="200">Lista retornada com sucesso</response>
	/// <response code="401">Não autenticado</response>
	[HttpGet]
	[Authorize(Roles = "Administrador,Professor,Aluno")]
	[ProducesResponseType(typeof(List<DitadoResponse>), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<ActionResult<List<DitadoResponse>>> ListarDitados()
	{
		var usuarioId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
		var tipoUsuario = Enum.Parse<Dominio.Enums.TipoUsuario>(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Aluno");
		var ditados = await _ditadoService.ListarDitadosAsync(usuarioId, tipoUsuario);
		return Ok(ditados);
	}

	/// <summary>
	/// Obtém um ditado para realização
	/// </summary>
	/// <remarks>
	/// Retorna o ditado formatado para o aluno realizar.
	/// 
	/// **Permissões:**
	/// - **Administrador/Professor**: Podem acessar qualquer ditado
	/// - **Aluno**: Pode acessar apenas ditados atribuídos às suas turmas
	/// 
	/// **O que é retornado:**
	/// - Título do ditado
	/// - Áudio completo em Base64 (para reproduzir)
	/// - Segmentos ordenados:
	///   - **Texto fixo**: Exibido como está (ex: "O ", " late muito alto. A ")
	///   - **Lacuna**: Campo vazio para o aluno preencher (ex: `[cachorro]` vira um campo input)
	/// 
	/// **O que NÃO é retornado:**
	/// - ❌ Respostas esperadas (para evitar "cola")
	/// - ❌ Texto original com marcações
	/// 
	/// **Exemplo de resposta:**
	/// 
	///     {
	///        "id": 1,
	///        "titulo": "Ditado sobre animais",
	///        "audioBase64": "data:audio/mpeg;base64,//uQxAAA...",
	///        "segmentos": [
	///           { "id": 1, "ordem": 1, "tipo": "TextoFixo", "conteudo": "O " },
	///           { "id": 2, "ordem": 2, "tipo": "Lacuna", "conteudo": "" },
	///           { "id": 3, "ordem": 3, "tipo": "TextoFixo", "conteudo": " late muito alto. A " },
	///           { "id": 4, "ordem": 4, "tipo": "Lacuna", "conteudo": "" },
	///           { "id": 5, "ordem": 5, "tipo": "TextoFixo", "conteudo": " mia baixinho." }
	///        ]
	///     }
	/// </remarks>
	/// <param name="id">ID do ditado</param>
	/// <returns>Ditado pronto para ser realizado</returns>
	/// <response code="200">Ditado encontrado</response>
	/// <response code="401">Não autenticado</response>
	/// <response code="403">Aluno tentando acessar ditado não atribuído à sua turma</response>
	/// <response code="404">Ditado não encontrado</response>
	[HttpGet("{id}/realizar")]
	[Authorize(Roles = "Administrador,Professor,Aluno")]
	[ProducesResponseType(typeof(DitadoParaRealizarResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<DitadoParaRealizarResponse>> ObterDitadoParaRealizar(int id)
	{
		var usuarioId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
		var tipoUsuario = Enum.Parse<Dominio.Enums.TipoUsuario>(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Aluno");
		var ditado = await _ditadoService.ObterDitadoParaRealizarAsync(id, usuarioId, tipoUsuario);

		if (ditado == null)
			return NotFound(new { mensagem = "Ditado não encontrado." });

		return Ok(ditado);
	}

	/// <summary>
	/// Obtém os detalhes completos de um ditado, incluindo o conteúdo das lacunas.
	/// </summary>
	/// <remarks>
	/// Disponível somente para professores e administradores. O conteúdo esperado das lacunas
	/// não é retornado ao aluno; para realização, use o endpoint /realizar, que as mantém ocultas.
	/// A visualização exige autoria, permissão global ou publicação vigente acessível no escopo do usuário.
	/// Quem pode administrar recebe também os erros selecionados e o indicador de respostas.
	/// </remarks>
	/// <param name="id">ID do ditado</param>
	/// <returns>Metadados, áudio e segmentos completos do ditado</returns>
	/// <response code="200">Ditado encontrado</response>
	/// <response code="401">Não autenticado</response>
	/// <response code="403">Perfil sem permissão para visualizar o gabarito</response>
	/// <response code="404">Ditado inexistente, inativo ou fora do escopo do usuário</response>
	[HttpGet("{id}/visualizar")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(typeof(DitadoCompletoDto), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<DitadoCompletoDto>> ObterDitadoCompleto(int id)
	{
			var usuarioId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
			var tipoUsuario = Enum.Parse<Dominio.Enums.TipoUsuario>(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Aluno");
			var ditado = await _ditadoService.ObterDitadoCompletoPorIdAsync(id, usuarioId, tipoUsuario);
		if (ditado == null)
			return NotFound(new { mensagem = "Ditado não encontrado." });

		return Ok(ditado);
	}

	/// <summary>
	/// Submete as respostas de um ditado
	/// </summary>
	/// <remarks>
	/// A submissão registra todas as lacunas apresentadas, inclusive as omitidas.
	/// O aluno recebe o identificador do ditado, nota, gabarito, a própria escrita e dicas disponíveis por lacuna.
	/// errosIdentificados lista os nomes dos erros confirmados que já estão disponíveis.
	/// Quando houver dicas em preparação, a tentativa pode ser consultada em GET /api/Alunos/tentativas/{tentativaId}/resultado.
	/// Etapas da correção:
	/// 1. Recebe as respostas do aluno (apenas para os segmentos tipo "Lacuna")
	/// 2. Compara com as respostas esperadas (palavras que estavam entre colchetes)
	/// 3. Classifica os erros
	/// 4. Calcula a nota (0-100)
	/// 5. Retorna o resultado detalhado com feedback para cada lacuna
	/// 
	/// **Permissões:**
	/// - **Aluno**: Pode submeter apenas ditados atribuídos às suas turmas
	/// - **Professor/Admin**: Podem submeter qualquer ditado (para testes)
	/// 
	/// **Observação importante:**
	/// - O aluno pode refazer o mesmo ditado múltiplas vezes
	/// - Todas as tentativas ficam registradas
	/// - Não há limite de tentativas
	/// 
	/// **Exemplo de requisição:**
	/// 
	///     POST /api/ditados/1/submeter
	///     {
	///        "respostas": [
	///           {
	///              "segmentoId": 2,
	///              "resposta": "cachoro"
	///           },
	///           {
	///              "segmentoId": 4,
	///              "resposta": "gata"
	///           }
	///        ]
	///     }
	///     
	/// **Exemplo de resposta para Aluno:**
	/// 
	///     {
	///        "respostaDitadoId": 15,
	///        "ditadoId": 4,
	///        "nota": 50.0,
	///        "totalLacunas": 2,
	///        "acertos": 1,
	///        "erros": 1,
	///        "detalhes": [
	///           {
	///              "segmentoId": 2,
	///              "respostaFornecida": "cachoro",
	///              "respostaEsperada": "cachorro",
	///              "respostaAusente": false,
	///              "correto": false,
	///              "estadoDica": null,
	///              "dicas": ["Entre duas vogais, escreva RR para o som forte do R."]
	///           },
	///           {
	///              "segmentoId": 4,
	///              "respostaFornecida": "gata",
	///              "respostaEsperada": "gata",
	///              "respostaAusente": false,
	///              "correto": true,
	///              "estadoDica": "Aguardando",
	///              "dicas": []
	///           }
	///        ]
	///     }
	/// 
	/// **Observações:**
	/// - Apenas segmentos tipo "Lacuna" precisam ser enviados
	/// - Segmentos tipo "TextoFixo" serão ignorados
	/// - A ordem das respostas não importa (usa `segmentoId` para mapear)
	/// - A classificação por código usa os vínculos programados da seleção. A nota continua objetiva.
	/// - Professor e Administrador recebem o resultado detalhado das submissões de teste, com classificações e categoriaPedagogica.
	/// - Em novas tentativas de ditados legados sem seleção, uma resposta incorreta fica não classificada e revisável.
	/// - Ditado com seleção exige participação vigente ou permissão administrativa sobre o ditado.
	/// </remarks>
	/// <param name="id">ID do ditado</param>
	/// <param name="request">Respostas do aluno (apenas para lacunas)</param>
	/// <returns>Resultado da correção com feedback detalhado</returns>
	/// <response code="200">Respostas corrigidas com sucesso</response>
	/// <response code="400">Dados inválidos (segmento não existe, etc.)</response>
	/// <response code="401">Não autenticado</response>
	/// <response code="403">Aluno tentando submeter ditado não atribuído à sua turma</response>
	/// <response code="404">Ditado inexistente ou participação indisponível para a submissão.</response>
	[HttpPost("{id}/submeter")]
	[Authorize(Roles = "Administrador,Professor,Aluno")]
	[ProducesResponseType(typeof(ResultadoAlunoResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> SubmeterResposta(int id, [FromBody] SubmeterRespostaRequest request)
	{
		var alunoId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
		object? resultado = User.IsInRole("Aluno")
			? await _ditadoService.SubmeterRespostaAlunoAsync(id, request, alunoId)
			: await _ditadoService.SubmeterRespostaAsync(id, request, alunoId);

		if (resultado == null)
			return NotFound(new { mensagem = "Ditado não encontrado." });

		return Ok(resultado);
	}

	/// <summary>
	/// Atualiza um ditado
	/// </summary>
	/// <remarks>
	/// Permite atualizar informações e categorias. Omitir `erroCatalogoIds` preserva a seleção.
	/// Uma seleção informada exige ao menos um ID válido e pode ser alterada antes da primeira resposta.
	/// Apenas Administradores e Professores podem atualizar recursos dentro do próprio escopo escolar;
	/// Administrador Geral possui escopo global e o professor pode atualizar o próprio ditado.
	/// 
	/// **Exemplo de requisição:**
	/// 
	///     PUT /api/ditados/5
	///     {
	///        "titulo": "Ditado sobre animais - Atualizado",
	///        "descricao": "Descrição atualizada",
	///        "categoriaIds": [1, 3, 5],
	///        "ativo": true
	///     }
	/// </remarks>
	/// <param name="id">ID do ditado</param>
	/// <param name="request">Dados atualizados. Envie visibilidade e, se precisar mudar a seleção, erroCatalogoIds no mesmo corpo.</param>
	/// <returns>Ditado atualizado</returns>
	/// <response code="200">Ditado atualizado com sucesso</response>
	/// <response code="400">Dados ou seleção incompatíveis com a publicação vigente ou escolhida.</response>
	/// <response code="401">Não autenticado</response>
	/// <response code="403">Sem permissão (apenas Admin e Professor)</response>
	/// <response code="404">Ditado não encontrado</response>
	/// <response code="409">A seleção foi registrada em outra operação simultânea. Tente salvar novamente.</response>
	[HttpPut("{id}")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(typeof(DitadoResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<DitadoResponse>> AtualizarDitado(int id, [FromBody] AtualizarDitadoRequest request)
	{
		try
		{
			var usuarioId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
			var tipoUsuario = Enum.Parse<Dominio.Enums.TipoUsuario>(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Aluno");
			var ditado = await _ditadoService.AtualizarDitadoAsync(id, request, usuarioId, tipoUsuario);

			if (ditado == null)
				return NotFound(new { mensagem = "Ditado não encontrado." });

			return Ok(ditado);
		}
		catch (UnauthorizedAccessException ex)
		{
			return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message });
		}
		catch (DbUpdateConcurrencyException)
		{
			return Conflict(new { mensagem = "A seleção mudou durante a gravação. Tente novamente." });
		}
		catch (InvalidOperationException ex)
		{
			return BadRequest(new { mensagem = ex.Message });
		}
	}

	/// <summary>
	/// Exclui um ditado permanentemente
	/// </summary>
	/// <remarks>
	/// Remove um ditado do sistema de forma irreversível.
	/// 
	/// **Permissões:**
	/// - **Administrador Geral**: Pode excluir qualquer ditado
	/// - **Administrador da Escola**: Pode excluir ditados da própria escola
	/// - **Professor**: Pode excluir apenas ditados que ele mesmo criou
	/// - **Aluno**: Não pode excluir ditados
	/// 
	/// **ATENÇÃO**: Esta operação é permanente e não pode ser desfeita!
	/// Considere desativar o ditado ao invés de excluir para manter o histórico.
	/// </remarks>
	/// <param name="id">ID do ditado</param>
	/// <response code="204">Ditado excluído com sucesso</response>
	/// <response code="401">Não autenticado</response>
	/// <response code="403">Sem permissão (apenas autor ou Admin)</response>
	/// <response code="404">Ditado não encontrado</response>
	[HttpDelete("{id}")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult> DeletarDitado(int id)
	{
		try
		{
			var usuarioId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
			var tipoUsuario = Enum.Parse<Dominio.Enums.TipoUsuario>(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Aluno");

			var sucesso = await _ditadoService.DeletarDitadoAsync(id, usuarioId, tipoUsuario);

			if (!sucesso)
				return NotFound(new { mensagem = "Ditado não encontrado." });

			return NoContent();
		}
		catch (InvalidOperationException ex)
		{
			return Forbid();
		}
	}
}
