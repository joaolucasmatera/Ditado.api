using Ditado.Aplicacao.DTOs;
using Ditado.Aplicacao.DTOs.Turmas;
using Ditado.Aplicacao.Services;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Ditado.Testes.Services;

public sealed class Per96VisibilidadeDitadoTests : IDisposable
{
    private readonly DitadoDbContext _db = new(new DbContextOptionsBuilder<DitadoDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData(NivelVisibilidade.PublicoGeral, NivelVisibilidade.PublicoGeral, true)]
    [InlineData(NivelVisibilidade.PublicoGeral, NivelVisibilidade.Instituicao, false)]
    [InlineData(NivelVisibilidade.PublicoGeral, NivelVisibilidade.Turmas, false)]
    [InlineData(NivelVisibilidade.Instituicao, NivelVisibilidade.PublicoGeral, true)]
    [InlineData(NivelVisibilidade.Instituicao, NivelVisibilidade.Instituicao, true)]
    [InlineData(NivelVisibilidade.Instituicao, NivelVisibilidade.Turmas, false)]
    [InlineData(NivelVisibilidade.Turmas, NivelVisibilidade.PublicoGeral, true)]
    [InlineData(NivelVisibilidade.Turmas, NivelVisibilidade.Instituicao, true)]
    [InlineData(NivelVisibilidade.Turmas, NivelVisibilidade.Turmas, true)]
    public async Task CriarEPublicar_VerificaCadaErro(NivelVisibilidade destino, NivelVisibilidade nivelErro, bool permitido)
    {
        var (ator, escola, _, turmaA, turmaB) = await ContextoAsync();
        var publico = await ErroAsync(ator, NivelVisibilidade.PublicoGeral);
        var outro = await ErroAsync(ator, nivelErro, escola, turmaA, turmaB);
        var request = NovoDitado([publico.Id, outro.Id], Destino(destino, escola, turmaA, turmaB));

        if (!permitido)
        {
            var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => Service.CriarDitadoAsync(request, ator.Id));
            Assert.Contains("Ajuste os erros selecionados", erro.Message);
            Assert.Empty(await _db.Ditados.ToListAsync());
            Assert.Empty(await _db.PublicacoesDitados.ToListAsync());
            Assert.All(await _db.ErrosCatalogo.ToListAsync(), e => Assert.Null(e.UtilizadoEm));
            return;
        }

        var criado = await Service.CriarDitadoAsync(request, ator.Id);
        Assert.Equal(destino.ToString(), criado.NivelVisibilidade);
        Assert.Equal(2, criado.ErrosCatalogo.Count);
        var publicacao = await _db.PublicacoesDitados.Include(p => p.TurmasAlvo).SingleAsync();
        Assert.Equal(destino, publicacao.Nivel);
        Assert.Equal(destino == NivelVisibilidade.Turmas ? 2 : 0, publicacao.TurmasAlvo.Count);
    }

    [Theory]
    [InlineData(NivelVisibilidade.Instituicao)]
    [InlineData(NivelVisibilidade.Turmas)]
    public async Task ErroInstitucionalDeOutraEscola_NaoCobreDestino(NivelVisibilidade destino)
    {
        var (ator, escola, outra, turmaA, turmaB) = await ContextoAsync();
        var erro = await ErroAsync(ator, NivelVisibilidade.Instituicao, outra);
        var request = NovoDitado([erro.Id], Destino(destino, escola, turmaA, turmaB));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Service.CriarDitadoAsync(request, ator.Id));
        Assert.Empty(await _db.Ditados.ToListAsync());
    }

    [Fact]
    public async Task AmpliarTurmas_ExigeCoberturaCompletaEPreservaPublicacaoAnterior()
    {
        var (ator, escola, _, turmaA, turmaB) = await ContextoAsync();
        var restrito = await ErroAsync(ator, NivelVisibilidade.Turmas, escola, turmaA);
        var publico = await ErroAsync(ator, NivelVisibilidade.PublicoGeral);
        var criado = await Service.CriarDitadoAsync(NovoDitado([restrito.Id],
            Destino(NivelVisibilidade.Turmas, escola, turmaA)), ator.Id);
        var visibilidade = new VisibilidadeService(_db);
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => visibilidade.PublicarDitadoAsync(
            criado.Id, NivelVisibilidade.Turmas, escola.Id, [turmaA.Id, turmaB.Id], ator.Id));
        Assert.Contains("Ajuste os erros selecionados", erro.Message);
        var vigente = await _db.PublicacoesDitados.Include(p => p.TurmasAlvo).SingleAsync();
        Assert.Equal(1, vigente.ChaveVigente);
        Assert.Equal(turmaA.Id, Assert.Single(vigente.TurmasAlvo).TurmaId);

        var atualizado = await Service.AtualizarDitadoAsync(criado.Id, new AtualizarDitadoRequest
        {
            ErroCatalogoIds = [publico.Id],
            Visibilidade = Destino(NivelVisibilidade.Instituicao, escola),
        }, ator.Id, TipoUsuario.Professor);
        Assert.Equal("Instituicao", atualizado!.NivelVisibilidade);
        Assert.Equal(publico.Id, Assert.Single(atualizado.ErrosCatalogo).Id);
        Assert.Null(vigente.ChaveVigente);
        Assert.Equal(2, (await _db.PublicacoesDitados.SingleAsync(p => p.ChaveVigente == 1)).Versao);
    }

    [Fact]
    public async Task Atribuicao_RevalidaErroVigenteNoDestino()
    {
        var (ator, escola, _, turmaA, turmaB) = await ContextoAsync();
        var publico = await ErroAsync(ator, NivelVisibilidade.PublicoGeral);
        var porTurmas = await ErroAsync(ator, NivelVisibilidade.Turmas, escola, turmaA, turmaB);
        var criado = await Service.CriarDitadoAsync(NovoDitado([publico.Id, porTurmas.Id],
            Destino(NivelVisibilidade.Turmas, escola, turmaA, turmaB)), ator.Id);
        var atribuicao = new AtribuirDitadoRequest { DitadoId = criado.Id, DataLimite = DateTime.UtcNow.AddDays(1) };
        var turmas = new TurmaService(_db);
        Assert.True(await turmas.AtribuirDitadoAsync(turmaA.Id, atribuicao, ator.Id, TipoUsuario.Professor));

        var publicacao = Assert.Single(porTurmas.Publicacoes);
        _db.Remove(publicacao.TurmasAlvo.Single(t => t.TurmaId == turmaB.Id));
        await _db.SaveChangesAsync();
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            turmas.AtribuirDitadoAsync(turmaB.Id, atribuicao, ator.Id, TipoUsuario.Professor));
        Assert.Contains("turma da atribuição", erro.Message);
        Assert.Equal(turmaA.Id, (await _db.AplicacoesDitados.SingleAsync()).TurmaId);
    }

    private DitadoService Service => new(_db, new CategoriaService(_db));

    private async Task<(Usuario, Escola, Escola, Turma, Turma)> ContextoAsync()
    {
        var escola = new Escola { Nome = "Escola", Codigo = "PER96-A", Ativa = true };
        var outra = new Escola { Nome = "Outra escola", Codigo = "PER96-B", Ativa = true };
        var ator = new Usuario { Nome = "Professor", Login = "per96@teste.invalid", SenhaHash = "hash", Tipo = TipoUsuario.Professor, Ativo = true };
        ator.VinculosEscolares.Add(new() { Escola = escola, Papel = PapelEscolar.Professor, Ativo = true });
        var turmaA = new Turma { Nome = "A", Escola = escola, ProfessorResponsavel = ator };
        var turmaB = new Turma { Nome = "B", Escola = escola, ProfessorResponsavel = ator };
        _db.AddRange(ator, outra, turmaA, turmaB);
        await _db.SaveChangesAsync();
        return (ator, escola, outra, turmaA, turmaB);
    }

    private async Task<ErroCatalogo> ErroAsync(Usuario autor, NivelVisibilidade nivel, Escola? escola = null, params Turma[] turmas)
    {
        var erro = new ErroCatalogo { AutorId = autor.Id, Codigo = Guid.NewGuid().ToString("N"), Nome = "Erro PER-96" };
        erro.Publicacoes.Add(new()
        {
            Nivel = nivel, ChaveVigente = 1, Versao = 1, CriadaPorId = autor.Id,
            EscolaId = nivel == NivelVisibilidade.PublicoGeral ? null : escola!.Id,
            TurmasAlvo = nivel != NivelVisibilidade.Turmas ? [] : turmas.Select(t => new PublicacaoErroCatalogoTurma { TurmaId = t.Id }).ToList()
        });
        _db.Add(erro);
        await _db.SaveChangesAsync();
        return erro;
    }

    private static AlterarVisibilidadeRequest Destino(NivelVisibilidade nivel, Escola escola, params Turma[] turmas) =>
        new() { Nivel = nivel, EscolaId = nivel == NivelVisibilidade.PublicoGeral ? null : escola.Id,
            TurmaIds = nivel == NivelVisibilidade.Turmas ? turmas.Select(t => t.Id).ToList() : [] };

    private static CriarDitadoRequest NovoDitado(List<int> erros, AlterarVisibilidadeRequest visibilidade) =>
        new() { Titulo = "Ditado PER-96", TextoComMarcacoes = "O [ditado].", AudioBase64 = "SUQz", ErroCatalogoIds = erros, Visibilidade = visibilidade };

    public void Dispose() => _db.Dispose();
}
