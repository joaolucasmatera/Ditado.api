using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Ditado.Aplicacao.DTOs.Usuarios;
using Ditado.Aplicacao.Services;
using Ditado.Dominio.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ExcelDataReader;
using System.Globalization;
using System.Text;
using System.Data;
using Ditado.API.Importacao;

namespace Ditado.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsuariosController : ControllerBase
{
	private readonly UsuarioService _usuarioService;

	public UsuariosController(UsuarioService usuarioService)
	{
		_usuarioService = usuarioService;
	}

	/// <summary>
	/// Cria um novo usu�rio (Admin apenas)
	/// </summary>
	/// <remarks>
	/// Apenas Administradores podem criar usu�rios diretamente no sistema.
	/// O tipo de usu�rio (Aluno, Professor, Administrador) � definido no momento da cria��o.
	/// 
	/// Para auto-cadastro de alunos, use o endpoint `/solicitar-acesso`.
	/// 
	/// Exemplo de requisi��o:
	/// 
	///     POST /api/usuarios
	///     {
	///        "nome": "Jo�o Silva",
	///        "login": "joao.silva@escola.com",
	///        "senha": "senha123",
	///        "matricula": "2024001",
	///        "tipo": "Aluno"
	///     }
	/// </remarks>
	/// <param name="request">Dados do usu�rio a ser criado</param>
	/// <returns>Usu�rio criado</returns>
	/// <response code="201">Usu�rio criado com sucesso</response>
	/// <response code="400">Dados inv�lidos (email duplicado, tipo inv�lido, etc.)</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Sem permiss�o (apenas Administrador)</response>
	[HttpPost]
	[Authorize(Roles = "Administrador")]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status201Created)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<UsuarioResponse>> CriarUsuario([FromBody] CriarUsuarioRequest request)
	{
		try
		{
			var usuario = await _usuarioService.CriarUsuarioAsync(request);
			return CreatedAtAction(nameof(ObterUsuario), new { id = usuario.Id }, usuario);
		}
		catch (InvalidOperationException ex)
		{
			return BadRequest(new { mensagem = ex.Message });
		}
	}

	/// <summary>
	/// Solicita acesso ao sistema (auto-cadastro)
	/// </summary>
	/// <remarks>
	/// Endpoint p�blico para que novos usu�rios solicitem acesso.
	/// O usu�rio � criado com tipo "AcessoSolicitado" e status inativo.
	/// 
	/// Ap�s a solicita��o:
	/// 1. Aguardar aprova��o de um Administrador ou Professor
	/// 2. Ap�s aprova��o, o login ser� liberado com o tipo apropriado (Aluno, Professor)
	/// 
	/// N�o � poss�vel fazer login enquanto o acesso n�o for aprovado.
	/// 
	/// Exemplo de requisi��o:
	/// 
	///     POST /api/usuarios/solicitar-acesso
	///     {
	///        "nome": "Maria Santos",
	///        "login": "maria.santos@escola.com",
	///        "senha": "senhaSegura123",
	///        "matricula": "2024002"
	///     }
	/// </remarks>
	/// <param name="request">Dados do usu�rio solicitante</param>
	/// <returns>Confirma��o de solicita��o enviada</returns>
	/// <response code="200">Solicita��o enviada com sucesso</response>
	/// <response code="400">Dados inv�lidos (email j� cadastrado, etc.)</response>
	[HttpPost("solicitar-acesso")]
	[AllowAnonymous]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<UsuarioResponse>> SolicitarAcesso([FromBody] CriarUsuarioRequest request)
	{
		try
		{
			var usuario = await _usuarioService.SolicitarAcessoAsync(request);
			return Ok(new
			{
				mensagem = "Solicita��o de acesso enviada com sucesso! Aguarde a aprova��o de um administrador ou professor.",
				usuario
			});
		}
		catch (InvalidOperationException ex)
		{
			return BadRequest(new { mensagem = ex.Message });
		}
	}

	/// <summary>Solicita cadastro de professor.</summary>
	/// <remarks>
	/// Cria uma solicitação de acesso para professor vinculada a uma escola existente
	/// ou a uma nova escola, conforme <c>OpcaoEscola</c>. A senha é armazenada apenas
	/// como hash e nunca é retornada na resposta.
	/// </remarks>
	/// <param name="request">Dados do professor e opção de escola.</param>
	/// <response code="200">Solicitação criada com sucesso.</response>
	/// <response code="400">Dados inválidos, login duplicado ou escola inexistente.</response>
	[HttpPost("cadastro-professor")]
	[AllowAnonymous]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<UsuarioResponse>> CadastroProfessor([FromBody] CadastroProfessorRequest request)
	{
		try { return Ok(await _usuarioService.CadastrarProfessorAsync(request)); }
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	/// <summary>Solicita pré-cadastro de aluno sem definir PIN.</summary>
	/// <remarks>Gera um código de cadastro. O PIN é criado pelo próprio aluno no primeiro acesso.</remarks>
	/// <param name="request">Nome e matrícula do aluno.</param>
	/// <response code="200">Pré-cadastro criado e código de cadastro retornado.</response>
	/// <response code="400">Matrícula inválida ou já cadastrada.</response>
	[HttpPost("solicitar-acesso-aluno")]
	[AllowAnonymous]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<UsuarioResponse>> SolicitarAcessoAluno([FromBody] SolicitarAcessoAlunoRequest request)
	{
		try { return Ok(new { mensagem = "Solicitação enviada com sucesso! Aguarde a aprovação.", usuario = await _usuarioService.SolicitarAcessoAlunoAsync(request) }); }
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	/// <summary>
	/// Lista solicita��es de acesso pendentes
	/// </summary>
	/// <remarks>
	/// Retorna as solicita��es com tipo "AcessoSolicitado" e status inativo
	/// dentro das escolas vinculadas ao operador. Administrador Geral consulta todas.
	/// 
	/// Usado para:
	/// - Administradores e Professores revisarem novos cadastros
	/// - Aprovar ou rejeitar solicita��es de acesso
	/// </remarks>
	/// <returns>Lista de solicita��es pendentes</returns>
	/// <response code="200">Lista retornada com sucesso</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Sem permiss�o ou solicita��o fora do escopo escolar</response>
	[HttpGet("solicitacoes-pendentes")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(typeof(List<UsuarioResponse>), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<List<UsuarioResponse>>> ListarSolicitacoesPendentes()
	{
		if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var atorId)) return Unauthorized();
		var tipoAtor = Enum.Parse<TipoUsuario>(User.FindFirstValue(ClaimTypes.Role) ?? nameof(TipoUsuario.Aluno));
		var solicitacoes = await _usuarioService.ListarSolicitacoesPendentesAsync(atorId, tipoAtor);
		return Ok(solicitacoes);
	}

	/// <summary>
	/// Aprova uma solicita��o de acesso
	/// </summary>
	/// <remarks>
	/// Permite que Administradores e Professores aprovem solicita��es pendentes
	/// apenas quando a solicita��o pertence � mesma escola; Administrador Geral � global.
	/// 
	/// **Regras de aprova��o:**
	/// - **Administrador**: Pode aprovar para qualquer tipo (Aluno, Professor, Administrador)
	/// - **Professor**: Pode aprovar apenas como Aluno ou Professor (n�o pode criar Administradores)
	/// 
	/// Ap�s aprova��o:
	/// - Usu�rio fica ativo
	/// - Tipo � alterado conforme especificado
	/// - Usu�rio pode fazer login no sistema
	/// 
	/// Exemplo de requisi��o:
	/// 
	///     POST /api/usuarios/5/aprovar-acesso
	///     {
	///        "novoTipo": "Aluno"
	///     }
	/// </remarks>
	/// <param name="id">ID do usu�rio a ser aprovado</param>
	/// <param name="request">Novo tipo de usu�rio ap�s aprova��o</param>
	/// <returns>Usu�rio aprovado</returns>
	/// <response code="200">Acesso aprovado com sucesso</response>
	/// <response code="400">Dados inv�lidos (tipo n�o permitido, usu�rio j� aprovado, etc.)</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Sem permiss�o ou usu�rio fora do escopo escolar</response>
	/// <response code="404">Usu�rio n�o encontrado</response>
	[HttpPost("{id}/aprovar-acesso")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UsuarioResponse>> AprovarAcesso(int id, [FromBody] AprovarAcessoRequest request)
	{
		try
		{
			var tipoUsuarioLogado = User.FindFirst(ClaimTypes.Role)?.Value;
			var tipoEnum = Enum.Parse<TipoUsuario>(tipoUsuarioLogado ?? "Aluno");
			var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

			var usuario = await _usuarioService.AprovarAcessoAsync(id, request, atorId, tipoEnum);

			if (usuario == null)
				return NotFound(new { mensagem = "Usu�rio n�o encontrado." });

			return Ok(new
			{
				mensagem = "Acesso aprovado com sucesso!",
				usuario
			});
		}
		catch (InvalidOperationException ex)
		{
			if (ex.Message.Contains("escopo", StringComparison.OrdinalIgnoreCase))
				return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message });
			return BadRequest(new { mensagem = ex.Message });
		}
	}

	/// <summary>
	/// Faz login no sistema
	/// </summary>
	/// <remarks>
	/// Autentica um usu�rio e retorna um token JWT para acesso aos endpoints protegidos.
	/// 
	/// **Requisitos para login:**
	/// - Email e senha v�lidos
	/// - Usu�rio com status ativo (n�o pode estar bloqueado)
	/// - Acesso j� aprovado (n�o pode ter tipo "AcessoSolicitado")
	/// 
	/// O token JWT deve ser enviado no header `Authorization: Bearer {token}` nas requisi��es subsequentes.
	/// 
	/// Exemplo de requisi��o:
	/// 
	///     POST /api/usuarios/login
	///     {
	///        "login": "usuario@escola.com",
	///        "senha": "senha123"
	///     }
	///     
	/// Exemplo de resposta:
	/// 
	///     {
	///        "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
	///        "usuario": {
	///           "id": 1,
	///           "nome": "Jo�o Silva",
	///           "login": "usuario@escola.com",
	///           "tipo": "Aluno"
	///        }
	///     }
	/// </remarks>
	/// <param name="request">Credenciais de login</param>
	/// <returns>Token JWT e dados do usu�rio</returns>
	/// <response code="200">Login realizado com sucesso</response>
	/// <response code="401">Credenciais inv�lidas, acesso n�o aprovado ou conta inativa</response>
	[HttpPost("login")]
	[AllowAnonymous]
	[ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
	{
		try
		{
			var resultado = await _usuarioService.LoginAsync(request);

			if (resultado == null)
				return Unauthorized(new { mensagem = "Login ou senha inv�lidos." });

			return Ok(resultado);
		}
		catch (InvalidOperationException ex)
		{
			return Unauthorized(new { mensagem = ex.Message });
		}
	}

	/// <summary>Autentica aluno por matrícula ou código de cadastro e PIN.</summary>
	/// <remarks>O PIN nunca é definido ou retornado por professor ou administrador.</remarks>
	/// <param name="request">Identificador do aluno e PIN criado no primeiro acesso.</param>
	/// <response code="200">Token JWT e dados do aluno.</response>
	/// <response code="401">Identificador/PIN inválido ou PIN ainda não configurado.</response>
	[HttpPost("login-aluno")]
	[AllowAnonymous]
	[ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<ActionResult<LoginResponse>> LoginAluno([FromBody] LoginAlunoRequest request)
	{
		try
		{
			var response = await _usuarioService.LoginAlunoAsync(request);
			return response is null ? Unauthorized(new { mensagem = "Matrícula ou código de cadastro, ou PIN, inválido." }) : Ok(response);
		}
		catch (InvalidOperationException ex) { return Unauthorized(new { mensagem = ex.Message }); }
	}

	/// <summary>Configura o PIN do aluno no primeiro acesso.</summary>
	/// <remarks>Disponível apenas para pré-cadastros ainda sem PIN configurado.</remarks>
	/// <param name="request">Matrícula ou código de cadastro e novo PIN.</param>
	/// <response code="200">PIN configurado.</response>
	/// <response code="400">Identificador inválido ou PIN já configurado.</response>
	[HttpPost("primeiro-acesso-aluno")]
	[AllowAnonymous]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<UsuarioResponse>> PrimeiroAcessoAluno([FromBody] PrimeiroAcessoAlunoRequest request)
	{
		var usuario = await _usuarioService.ConfigurarPrimeiroPinAlunoAsync(request);
		return usuario is null ? BadRequest(new { mensagem = "Você ainda não foi pré-cadastrado na plataforma. Fale com seu professor ou administrador da sua escola." }) : Ok(usuario);
	}

	/// <summary>Verifica se a matrícula ou código pertence a um aluno pré-cadastrado sem PIN.</summary>
	/// <remarks>Esta etapa não cria sessão nem altera dados; apenas libera a tela seguinte para criação do PIN.</remarks>
	/// <param name="request">Matrícula ou código de entrada do aluno.</param>
	/// <response code="200">Identificador elegível para criação do PIN.</response>
	/// <response code="400">Aluno não pré-cadastrado ou PIN já configurado.</response>
	[HttpPost("primeiro-acesso-aluno/verificar")]
	[AllowAnonymous]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult> VerificarPrimeiroAcessoAluno([FromBody] VerificarPrimeiroAcessoAlunoRequest request)
	{
		var existe = await _usuarioService.VerificarPrimeiroAcessoAlunoAsync(request);
		return existe ? Ok(new { podeConfigurarPin = true }) : BadRequest(new { mensagem = "Você ainda não foi pré-cadastrado na plataforma. Fale com seu professor ou administrador da sua escola." });
	}

	/// <summary>Cadastra manualmente um aluno em uma turma.</summary>
	/// <remarks>
	/// Gera código com IDs estáveis da escola e turma e o número da chamada, como <c>E12-T34-N003</c>,
	/// e vínculo escolar ativo. Códigos já emitidos continuam válidos. Requer professor responsável com
	/// vínculo ativo, administrador com vínculo ativo na escola da turma (inclusive conta de tipo Professor)
	/// ou Administrador Geral. Concede participação nas
	/// aplicações ativas da turma, inclusive para ingresso posterior à atribuição.
	/// O PIN será criado pelo aluno no primeiro acesso.
	/// </remarks>
	/// <param name="request">Nome, número de chamada, matrícula opcional e turma.</param>
	/// <response code="200">Aluno cadastrado com vínculo, participações e código para criar o PIN.</response>
	/// <response code="400">Dados inválidos, turma inativa ou aluno duplicado.</response>
	/// <response code="401">Token ausente ou inválido.</response>
	/// <response code="403">Usuário sem permissão para a turma.</response>
	[HttpPost("alunos-manual")]
	[Authorize(Roles = "Professor,Administrador")]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<UsuarioResponse>> CadastrarAlunoManual([FromBody] CadastrarAlunoManualRequest request)
	{
		var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
		try { return Ok(await _usuarioService.CadastrarAlunoManualAsync(request, atorId)); }
		catch (UnauthorizedAccessException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message }); }
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	/// <summary>Pré-visualiza uma lista de chamada em CSV, XLS, XLSX, DOC ou DOCX sem gravar dados.</summary>
	/// <remarks>
	/// Exemplo de cabeçalho CSV: numero_chamada,nome,matricula.
	/// No Word, use uma tabela com as colunas Chamada (ou Nº chamada), Nome e Matrícula (opcional).
	/// Cada linha retorna chamada inteira de 1 a 999, nome, matrícula opcional e pendências de revisão.
	/// </remarks>
	/// <param name="arquivo">Lista de chamada em multipart/form-data, com cabeçalho e até 1000 linhas.</param>
	/// <response code="200">Linhas extraídas e pendências de revisão.</response>
	/// <response code="400">Arquivo vazio, ilegível, sem cabeçalhos reconhecidos, com extensão inválida ou acima do limite.</response>
	/// <response code="401">Autenticação necessária.</response>
	/// <response code="403">Apenas professores e administradores podem importar.</response>
	[HttpPost("importar-alunos/preview")]
	[Authorize(Roles = "Professor,Administrador")]
	[RequestSizeLimit(10_000_000)]
	[ProducesResponseType(typeof(IReadOnlyList<ImportarAlunoLinhaResponse>), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<IReadOnlyList<ImportarAlunoLinhaResponse>>> ImportarAlunosPreview(IFormFile arquivo)
	{
		if (arquivo is null || arquivo.Length == 0) return BadRequest(new { mensagem = "Arquivo vazio." });
		var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
		var documentoWord = extensao is ".doc" or ".docx";
		if (!documentoWord && extensao is not ".csv" and not ".xls" and not ".xlsx")
			return BadRequest(new { mensagem = "Use um arquivo CSV, XLS, XLSX, DOC ou DOCX." });
		if (arquivo.Length > 10_000_000) return BadRequest(new { mensagem = "Arquivo excede 10 MB." });
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		await using var stream = arquivo.OpenReadStream();
		DataTable? table;
		if (documentoWord)
		{
			try
			{
				table = TabelaChamada.LerWord(stream, extensao);
			}
			catch (Exception erro) when (erro is not (OutOfMemoryException or OperationCanceledException))
			{
				return BadRequest(new { mensagem = "Não foi possível ler o arquivo do Word. Verifique se ele abre e tente novamente." });
			}
			if (table is null)
				return BadRequest(new { mensagem = "Inclua uma tabela com os cabeçalhos Chamada e Nome no arquivo do Word." });
		}
		else
		{
			using var reader = extensao == ".csv"
				? ExcelReaderFactory.CreateCsvReader(stream, new ExcelReaderConfiguration { AutodetectSeparators = new[] { ',', ';', '\t' }, FallbackEncoding = Encoding.UTF8 })
				: ExcelReaderFactory.CreateReader(stream);
			var data = reader.AsDataSet(new ExcelDataSetConfiguration { ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true } });
			table = data.Tables.Count == 0 ? null : data.Tables[0];
			if (table is null) return BadRequest(new { mensagem = "Nenhuma planilha encontrada." });
		}
		if (table.Rows.Count > TabelaChamada.LimiteLinhas)
			return BadRequest(new { mensagem = "A lista de chamada pode conter no máximo 1000 linhas." });
		var rows = new List<ImportarAlunoLinhaResponse>();
		for (var i = 0; i < table.Rows.Count; i++)
		{
			var row = table.Rows[i];
			var nome = Valor(row, table, TabelaChamada.CabecalhosNome);
			var chamadaTexto = Valor(row, table, TabelaChamada.CabecalhosChamada);
			var matricula = Valor(row, table, "matrícula", "matricula");
			var turma = Valor(row, table, "turma");
			var pendencias = new List<string>();
			var chamadaValida = int.TryParse(chamadaTexto, NumberStyles.None, CultureInfo.InvariantCulture, out var chamada)
				&& chamada is >= 1 and <= 999;
			if (!chamadaValida) pendencias.Add("Informe um número da chamada inteiro de 1 a 999.");
			if (nome is not { Length: >= 3 and <= 200 }) pendencias.Add("Informe um nome de 3 a 200 caracteres.");
			if (matricula is { Length: > 20 }) pendencias.Add("A matrícula deve ter até 20 caracteres.");
			rows.Add(new ImportarAlunoLinhaResponse { Linha = i + 2, Nome = nome, NumeroChamada = chamadaValida ? chamada : null,
				Matricula = matricula, Turma = turma, Valida = pendencias.Count == 0, Pendencias = pendencias.ToArray() });
		}
		return Ok(rows);
	}

	private static string? Valor(DataRow row, DataTable table, params string[] nomes)
	{
		foreach (DataColumn col in table.Columns)
		{
			var normalizado = TabelaChamada.NormalizarCabecalho(col.ColumnName);
			if (nomes.Any(n => normalizado == n)) return row[col]?.ToString()?.Trim();
		}
		return null;
	}

	[HttpPost("sessao/revogar")]
	[Authorize]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult> RevogarSessaoAtual()
	{
		var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
		var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
		if (!Guid.TryParse(jti, out var sessaoId))
			return BadRequest(new { mensagem = "Sessão inválida." });

		var revogada = await _usuarioService.RevogarSessaoAsync(sessaoId, usuarioId, "Revogação solicitada pelo usuário.");
		return revogada ? NoContent() : BadRequest(new { mensagem = "Sessão já revogada ou inexistente." });
	}

	[HttpGet("contexto-escolar")]
	[Authorize]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<IReadOnlyList<ContextoEscolarResponse>>> ListarContextoEscolar()
	{
		var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
		var contextos = await _usuarioService.ListarContextosEscolaresAsync(usuarioId);
		var escolaHeader = Request.Headers["X-Escola-Id"].FirstOrDefault();

		if (string.IsNullOrWhiteSpace(escolaHeader))
			return Ok(contextos);

		if (!int.TryParse(escolaHeader, out var escolaId))
		{
			await _usuarioService.RegistrarAuditoriaAsync(usuarioId, null, "SelecionarContextoEscolar", "Escola", "Negado", "X-Escola-Id inválido.");
			return BadRequest(new { mensagem = "X-Escola-Id deve ser um identificador numérico." });
		}

		var autorizado = await _usuarioService.PossuiAcessoEscolarAsync(usuarioId, escolaId);
		await _usuarioService.RegistrarAuditoriaAsync(usuarioId, escolaId, "SelecionarContextoEscolar", "Escola", autorizado ? "Permitido" : "Negado", autorizado ? "Vínculo escolar ativo." : "Usuário sem vínculo escolar ativo.");

		if (!autorizado)
			return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = "Usuário não possui vínculo ativo com a escola informada." });

		return Ok(contextos.Where(c => c.EscolaId == escolaId).ToList());
	}

	/// <summary>Lista escolas ativas para seleção no cadastro de professor.</summary>
	[HttpGet("escolas-disponiveis")]
	[AllowAnonymous]
	[ProducesResponseType(typeof(IReadOnlyList<EscolaDisponivelResponse>), StatusCodes.Status200OK)]
	public async Task<ActionResult<IReadOnlyList<EscolaDisponivelResponse>>> ListarEscolasDisponiveis()
		=> Ok(await _usuarioService.ListarEscolasDisponiveisAsync());

	/// <summary>
	/// Obt�m um usu�rio por ID
	/// </summary>
	/// <remarks>
	/// Retorna os dados completos de um usu�rio espec�fico.
	/// Qualquer usu�rio autenticado pode acessar este endpoint.
	/// </remarks>
	/// <param name="id">ID do usu�rio</param>
	/// <returns>Dados do usu�rio</returns>
	/// <response code="200">Usu�rio encontrado</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="404">Usu�rio n�o encontrado</response>
	[HttpGet("{id}")]
	[Authorize]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UsuarioResponse>> ObterUsuario(int id)
	{
		var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
		var tipo = Enum.Parse<TipoUsuario>(User.FindFirstValue(ClaimTypes.Role) ?? "Aluno");
		var usuario = await _usuarioService.ObterPorIdAsync(id, atorId, tipo);

		if (usuario == null)
			return NotFound(new { mensagem = "Usu�rio n�o encontrado." });

		return Ok(usuario);
	}

	/// <summary>
	/// Lista todos os usu�rios
	/// </summary>
	/// <remarks>
	/// Retorna uma lista completa de todos os usu�rios cadastrados no sistema.
	/// Administradores e Professores podem acessar este endpoint.
	/// </remarks>
	/// <returns>Lista de usu�rios</returns>
	/// <response code="200">Lista retornada com sucesso</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Sem permiss�o (apenas Administrador e Professor)</response>
	[HttpGet]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(typeof(List<UsuarioResponse>), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<List<UsuarioResponse>>> ListarUsuarios()
	{
		var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
		var tipo = Enum.Parse<TipoUsuario>(User.FindFirstValue(ClaimTypes.Role) ?? "Aluno");
		var usuarios = await _usuarioService.ListarUsuariosAsync(atorId, tipo);
		return Ok(usuarios);
	}

	/// <summary>
	/// Atualiza um usu�rio
	/// </summary>
	/// <remarks>
	/// Permite atualizar dados de um usu�rio com diferentes n�veis de permiss�o:
	/// 
	/// **Edi��o pr�pria (qualquer usu�rio autenticado):**
	/// - Nome, Matr�cula, Senha (com senha atual)
	/// - N�O pode alterar pr�prio Tipo ou Status Ativo
	/// 
	/// **Edi��o de outros usu�rios:**
	/// 
	/// **Alterar Status Ativo:**
	/// - Aluno: N�o pode alterar ningu�m
	/// - Professor: Pode ativar/desativar apenas Alunos
	/// - Administrador: Pode ativar/desativar qualquer um
	/// 
	/// **Alterar Tipo:**
	/// - Aluno: N�o pode alterar ningu�m
	/// - Professor: Pode promover Aluno > Professor (n�o pode criar Administrador nem reduzir tipos)
	/// - Administrador: Pode promover ou reduzir qualquer tipo (exceto para "AcessoSolicitado")
	/// 
	/// Exemplo de requisi��o (edi��o pr�pria):
	/// 
	///     PUT /api/usuarios/5
	///     {
	///        "nome": "Jo�o Silva Santos",
	///        "senhaAtual": "senha123",
	///        "senhaNova": "novaSenha456"
	///     }
	///     
	/// Exemplo de requisi��o (Admin alterando tipo):
	/// 
	///     PUT /api/usuarios/10
	///     {
	///        "tipo": "Professor",
	///        "ativo": true
	///     }
	/// </remarks>
	/// <param name="id">ID do usu�rio</param>
	/// <param name="request">Dados a serem atualizados</param>
	/// <returns>Usu�rio atualizado</returns>
	/// <response code="200">Usu�rio atualizado com sucesso</response>
	/// <response code="400">Dados inv�lidos (senha incorreta, tipo n�o permitido, etc.)</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Usu�rio alvo fora do escopo escolar do operador</response>
	/// <response code="404">Usu�rio n�o encontrado</response>
	[HttpPut("{id}")]
	[Authorize]
	[ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UsuarioResponse>> AtualizarUsuario(int id, [FromBody] AtualizarUsuarioRequest request)
	{
		try
		{
			// Obter ID e Tipo do usu�rio logado
			var usuarioLogadoId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
			var tipoUsuarioLogado = Enum.Parse<TipoUsuario>(User.FindFirst(ClaimTypes.Role)?.Value ?? "Aluno");

			var usuario = await _usuarioService.AtualizarUsuarioAsync(id, request, usuarioLogadoId, tipoUsuarioLogado);

			if (usuario == null)
				return NotFound(new { mensagem = "Usu�rio n�o encontrado." });

			return Ok(usuario);
		}
		catch (InvalidOperationException ex)
		{
			if (ex.Message.Contains("escopo", StringComparison.OrdinalIgnoreCase))
				return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message });
			return BadRequest(new { mensagem = ex.Message });
		}
	}

	[HttpPatch("{id}/administrador-geral")]
	[Authorize(Roles = "Administrador")]
	public async Task<ActionResult> AlterarAdministradorGeral(int id, [FromBody] AlterarAdministradorGeralRequest request)
	{
		if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var atorId)) return Unauthorized();
		try
		{
			await _usuarioService.AlterarAdministradorGeralAsync(id, request.Habilitar, atorId, request.Motivo, request.CorrelacaoId);
			return NoContent();
		}
		catch (InvalidOperationException ex) { return BadRequest(new { mensagem = ex.Message }); }
	}

	/// <summary>
	/// Bloqueia um usu�rio
	/// </summary>
	/// <remarks>
	/// Define o status do usu�rio como inativo, impedindo login no sistema.
	/// Apenas Administradores podem bloquear usu�rios.
	/// 
	/// O usu�rio bloqueado n�o ser� exclu�do, apenas ficar� inativo.
	/// Use `/desbloquear` para reativar o acesso.
	/// </remarks>
	/// <param name="id">ID do usu�rio</param>
	/// <response code="204">Usu�rio bloqueado com sucesso</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Sem permiss�o (apenas Administrador)</response>
	/// <response code="404">Usu�rio n�o encontrado</response>
	[HttpPatch("{id}/bloquear")]
	[Authorize(Roles = "Administrador")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult> BloquearUsuario(int id)
	{
		try
		{
			var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
			var tipoAtor = Enum.Parse<TipoUsuario>(User.FindFirstValue(ClaimTypes.Role) ?? nameof(TipoUsuario.Aluno));
			var sucesso = await _usuarioService.BloquearUsuarioAsync(id, atorId, tipoAtor);
			if (!sucesso) return NotFound(new { mensagem = "Usu�rio n�o encontrado." });
			return NoContent();
		}
		catch (InvalidOperationException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message }); }
	}

	/// <summary>
	/// Desbloqueia um usu�rio
	/// </summary>
	/// <remarks>
	/// Reativa um usu�rio bloqueado, permitindo login novamente.
	/// Apenas Administradores podem desbloquear usu�rios.
	/// </remarks>
	/// <param name="id">ID do usu�rio</param>
	/// <response code="204">Usu�rio desbloqueado com sucesso</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">Sem permiss�o (apenas Administrador)</response>
	/// <response code="404">Usu�rio n�o encontrado</response>
	[HttpPatch("{id}/desbloquear")]
	[Authorize(Roles = "Administrador")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult> DesbloquearUsuario(int id)
	{
		try
		{
			var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
			var tipoAtor = Enum.Parse<TipoUsuario>(User.FindFirstValue(ClaimTypes.Role) ?? nameof(TipoUsuario.Aluno));
			var sucesso = await _usuarioService.DesbloquearUsuarioAsync(id, atorId, tipoAtor);
			if (!sucesso) return NotFound(new { mensagem = "Usu�rio n�o encontrado." });
			return NoContent();
		}
		catch (InvalidOperationException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message }); }
	}

	/// <summary>
	/// Exclui um usu�rio permanentemente
	/// </summary>
	/// <remarks>
	/// Remove um usu�rio do sistema de forma irrevers�vel.
	/// Apenas Administradores podem excluir usu�rios.
	/// 
	/// **ATEN��O**: Esta opera��o � permanente e n�o pode ser desfeita!
	/// Considere usar `/bloquear` ao inv�s de excluir para manter o hist�rico.
	/// </remarks>
	/// <param name="id">ID do usuário ou da solicitação de cadastro pendente da escola do administrador.</param>
	/// <response code="204">Usuário ou solicitação pendente excluída com sucesso.</response>
	/// <response code="401">N�o autenticado</response>
	/// <response code="403">A conta não é de administrador ou o cadastro está fora do seu escopo escolar.</response>
	/// <response code="404">Usu�rio n�o encontrado</response>
	[HttpDelete("{id}")]
	[Authorize(Roles = "Administrador")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult> DeletarUsuario(int id)
	{
		return await ExcluirUsuarioAsync(id, somentePendente: false);
	}

	/// <summary>Exclui uma solicitação de cadastro pendente.</summary>
	/// <remarks>Disponível a professores e administradores dentro do seu escopo escolar.</remarks>
	/// <param name="id">ID da solicitação pendente.</param>
	/// <response code="204">Solicitação pendente excluída.</response>
	/// <response code="401">Sessão ausente ou inválida.</response>
	/// <response code="403">Papel sem permissão ou solicitação fora do escopo escolar.</response>
	/// <response code="404">Solicitação inexistente ou cadastro já processado.</response>
	[HttpDelete("solicitacoes-pendentes/{id:int}")]
	[Authorize(Roles = "Administrador,Professor")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status403Forbidden)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult> ExcluirSolicitacaoPendente(int id)
	{
		return await ExcluirUsuarioAsync(id, somentePendente: true);
	}

	private async Task<ActionResult> ExcluirUsuarioAsync(int id, bool somentePendente)
	{
		try
		{
			var atorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
			var tipoAtor = Enum.Parse<TipoUsuario>(User.FindFirstValue(ClaimTypes.Role) ?? nameof(TipoUsuario.Aluno));
			var sucesso = await _usuarioService.DeletarUsuarioAsync(id, atorId, tipoAtor, somentePendente);
			if (!sucesso && somentePendente)
				return NotFound(new { mensagem = "A solicitação não está mais pendente." });
			if (!sucesso) return NotFound(new { mensagem = "Usu�rio n�o encontrado." });
			return NoContent();
		}
		catch (InvalidOperationException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = ex.Message }); }
	}
}
