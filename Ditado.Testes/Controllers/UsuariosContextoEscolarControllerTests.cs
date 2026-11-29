using System.Security.Claims;
using Ditado.API.Controllers;
using Ditado.Aplicacao.Services;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Infra.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Ditado.Testes.Controllers;

public sealed class UsuariosContextoEscolarControllerTests : IDisposable
{
    private readonly DitadoDbContext _context;
    private readonly UsuarioService _service;
    private readonly int _usuarioId;

    public UsuariosContextoEscolarControllerTests()
    {
        var options = new DbContextOptionsBuilder<DitadoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new DitadoDbContext(options);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:ChaveSecreta"] = "chave-de-teste-com-tamanho-suficiente-123456",
                ["Jwt:Emissor"] = "teste",
                ["Jwt:Audiencia"] = "teste"
            })
            .Build();
        _service = new UsuarioService(_context, new PasswordHasher(), new TokenService(configuration));

        var usuario = new Usuario { Nome = "Usuário", Login = "usuario@teste", Tipo = TipoUsuario.Professor, Ativo = true, SenhaHash = "hash" };
        _context.Usuarios.Add(usuario);
        _context.SaveChanges();
        _usuarioId = usuario.Id;
    }

    [Fact]
    public async Task ListarContexto_SemHeader_DeveRetornarLista()
    {
        await AdicionarVinculoAsync(7, true);
        var controller = CriarController();

        var resultado = await controller.ListarContextoEscolar();

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        var contextos = Assert.IsAssignableFrom<IReadOnlyList<ContextoEscolarResponse>>(ok.Value);
        Assert.Single(contextos);
    }

    [Fact]
    public async Task ListarContexto_ComHeaderInvalido_DeveRetornar400EAuditarNegado()
    {
        var controller = CriarController();
        controller.HttpContext.Request.Headers["X-Escola-Id"] = "abc";

        var resultado = await controller.ListarContextoEscolar();

        var erro = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, erro.StatusCode);
        Assert.Equal("Negado", await _context.AuditoriaEventos.Select(a => a.Resultado).SingleAsync());
    }

    [Fact]
    public async Task ListarContexto_SemVinculo_DeveRetornar403EAuditarNegado()
    {
        await AdicionarVinculoAsync(7, false);
        var controller = CriarController();
        controller.HttpContext.Request.Headers["X-Escola-Id"] = "7";

        var resultado = await controller.ListarContextoEscolar();

        var erro = Assert.IsType<ObjectResult>(resultado.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, erro.StatusCode);
        Assert.Equal("Negado", await _context.AuditoriaEventos.Select(a => a.Resultado).SingleAsync());
    }

    [Theory]
    [InlineData(true, TipoUsuario.AcessoSolicitado, true)]
    [InlineData(false, TipoUsuario.AcessoSolicitado, false)]
    [InlineData(true, TipoUsuario.Professor, false)]
    public async Task ExcluirCadastro_ComVinculoInativo_RespeitaTipoEScola(
        bool mesmaEscola, TipoUsuario tipoAlvo, bool podeExcluir)
    {
        await AdicionarVinculoAsync(7, true);
        if (!mesmaEscola)
            _context.Escolas.Add(new Escola { Id = 8, Nome = "Outra escola", Codigo = "ESC-8", Ativa = true });

        var alvo = new Usuario
        {
            Nome = "Cadastro", Login = "cadastro@teste", Tipo = tipoAlvo, Ativo = false, SenhaHash = "hash"
        };
        _context.Usuarios.Add(alvo);
        await _context.SaveChangesAsync();
        _context.VinculosEscolares.Add(new VinculoEscolar
        {
            EscolaId = mesmaEscola ? 7 : 8, UsuarioId = alvo.Id, Papel = PapelEscolar.Professor, Ativo = false
        });
        await _context.SaveChangesAsync();

        var controller = CriarController();
        ((ClaimsIdentity)controller.User.Identity!).AddClaim(new Claim(ClaimTypes.Role, nameof(TipoUsuario.Administrador)));
        var resposta = await controller.DeletarUsuario(alvo.Id);

        if (podeExcluir)
            Assert.IsType<NoContentResult>(resposta);
        else
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(resposta).StatusCode);
        Assert.Equal(!podeExcluir, await _context.Usuarios.AnyAsync(u => u.Id == alvo.Id));
        Assert.Equal(!podeExcluir, await _context.VinculosEscolares.AnyAsync(v => v.UsuarioId == alvo.Id));
    }

    [Fact]
    public async Task ExcluirSolicitacaoPendente_ProfessorNaoPodeExcluirCadastroDeOutraEscola()
    {
        await AdicionarVinculoAsync(7, true);
        _context.Escolas.Add(new Escola { Id = 8, Nome = "Outra escola", Codigo = "ESC-8", Ativa = true });
        var cadastro = new Usuario
        {
            Nome = "Cadastro", Login = "outro@teste", Tipo = TipoUsuario.AcessoSolicitado, Ativo = false, SenhaHash = "hash"
        };
        _context.Usuarios.Add(cadastro);
        await _context.SaveChangesAsync();
        _context.VinculosEscolares.Add(new VinculoEscolar
        {
            EscolaId = 8, UsuarioId = cadastro.Id, Papel = PapelEscolar.Professor, Ativo = false
        });
        await _context.SaveChangesAsync();

        var controller = CriarController();
        ((ClaimsIdentity)controller.User.Identity!).AddClaim(new Claim(ClaimTypes.Role, nameof(TipoUsuario.Professor)));
        var resposta = Assert.IsType<ObjectResult>(await controller.ExcluirSolicitacaoPendente(cadastro.Id));
        Assert.Equal(StatusCodes.Status403Forbidden, resposta.StatusCode);
        Assert.True(await _context.Usuarios.AnyAsync(u => u.Id == cadastro.Id));
    }

    private UsuariosController CriarController()
    {
        var controller = new UsuariosController(_service)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, _usuarioId.ToString())
        }, "Teste"));
        return controller;
    }

    private async Task AdicionarVinculoAsync(int escolaId, bool ativo)
    {
        _context.Escolas.Add(new Escola { Id = escolaId, Nome = "Escola", Codigo = $"ESC-{Guid.NewGuid()}", Ativa = true });
        await _context.SaveChangesAsync();
        _context.VinculosEscolares.Add(new VinculoEscolar { EscolaId = escolaId, UsuarioId = _usuarioId, Papel = PapelEscolar.Professor, Ativo = ativo });
        await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
