using System.ComponentModel.DataAnnotations;
using Ditado.Aplicacao.DTOs.Marketplace;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace Ditado.Aplicacao.Services;

public class MarketplaceService(DitadoDbContext context, VisibilidadeService visibilidade)
{
    public async Task<ErroPublicadoResponse> PublicarAsync(PublicarErroRequest request, int autorId,
        CancellationToken cancellationToken = default)
    {
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        var ator = await context.Usuarios.SingleOrDefaultAsync(u => u.Id == autorId && u.Ativo, cancellationToken);
        if (ator is null || (ator.Tipo != TipoUsuario.Professor && ator.Tipo != TipoUsuario.Administrador))
            throw new UnauthorizedAccessException("Ator não autorizado.");

        var escolasAtivas = await context.VinculosEscolares
            .Where(v => v.UsuarioId == autorId && v.Ativo && v.Escola.Ativa)
            .Select(v => v.EscolaId)
            .ToListAsync(cancellationToken);
        var administradorGeral = ator.Tipo == TipoUsuario.Administrador && ator.AdministradorGeral;
        if (!administradorGeral && escolasAtivas.Count == 0)
            throw new UnauthorizedAccessException("Ator sem vínculo escolar ativo.");

        var categoria = CategoriasPedagogicas.Validar(request.CategoriaPedagogica);
        var escolaId = request.EscolaId;
        if (request.Nivel is NivelVisibilidade.Instituicao or NivelVisibilidade.Turmas)
        {
            escolaId ??= escolasAtivas.Select(id => (int?)id).FirstOrDefault();
            if (escolaId is int escolaAlvo && !administradorGeral && !escolasAtivas.Contains(escolaAlvo))
                throw new UnauthorizedAccessException("Ator sem vínculo ativo com a escola.");
        }

        var publicacao = await visibilidade.PrepararPublicacaoErroAsync(
            request.Nivel, escolaId, request.TurmaIds, autorId, versao: 1, cancellationToken);
        var agora = DateTime.UtcNow;
        publicacao.VigenteDesde = agora;
        var erro = new ErroCatalogo
        {
            Codigo = $"ERR_{Guid.NewGuid():N}",
            Nome = request.Nome.Trim(), Descricao = request.Descricao.Trim(),
            CategoriaPedagogicaCodigo = categoria.Codigo, CategoriaPedagogicaNome = categoria.Nome,
            ObservacaoPedagogica = NormalizarOpcional(request.ObservacaoPedagogica),
            SerieAno = NormalizarOpcional(request.SerieAno),
            AutorId = autorId, Autor = ator, Ativo = true, DataCriacao = agora, DataAlteracao = agora
        };
        AtualizarExemplos(erro, request);
        erro.Publicacoes.Add(publicacao);
        context.ErrosCatalogo.Add(erro);
        await context.SaveChangesAsync(cancellationToken);
        return Mapear(erro);
    }

    public async Task<ErroPublicadoResponse?> AtualizarAsync(PublicarErroRequest request, int erroId, int atorId,
        TipoUsuario tipoAtor, CancellationToken cancellationToken = default)
    {
        var erro = await context.ErrosCatalogo
            .Include(e => e.Autor)
            .Include(e => e.Publicacoes)
            .SingleOrDefaultAsync(e => e.Id == erroId, cancellationToken);
        if (erro is null)
            return null;
        if (!await visibilidade.PodeAdministrarErroAsync(erro, atorId, cancellationToken, tipoAtor))
            throw new UnauthorizedAccessException("Ator sem permissão para editar este erro no escopo atual.");
        if (!erro.Ativo || erro.ArquivadoEm.HasValue)
            throw new InvalidOperationException("Erros arquivados não podem ser editados.");
        if (erro.UtilizadoEm.HasValue || await context.AplicacoesErrosCatalogo.AnyAsync(a => a.ErroCatalogoId == erroId, cancellationToken))
            throw new InvalidOperationException("Este erro já foi utilizado em um ditado e não pode mais ser editado.");

        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
        if (request.CategoriaPedagogica is not null)
            (erro.CategoriaPedagogicaCodigo, erro.CategoriaPedagogicaNome) =
                CategoriasPedagogicas.Validar(request.CategoriaPedagogica);
        erro.Nome = request.Nome.Trim();
        erro.Descricao = request.Descricao.Trim();
        AtualizarExemplos(erro, request);
        erro.ObservacaoPedagogica = NormalizarOpcional(request.ObservacaoPedagogica);
        erro.SerieAno = NormalizarOpcional(request.SerieAno);
        erro.DataAlteracao = DateTime.UtcNow;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("O erro foi associado a um ditado durante a edição.", ex);
        }
        return Mapear(erro);
    }

    // Consulta mínima do recibo; a listagem compartilhada pertence à CAT-01.
    public async Task<ErroPublicadoResponse?> ObterReciboAsync(int id, int? usuarioId = null, TipoUsuario? tipoUsuario = null, CancellationToken cancellationToken = default)
    {
        var administradorGlobal = usuarioId.HasValue && tipoUsuario == TipoUsuario.Administrador && await context.Usuarios.AnyAsync(u => u.Id == usuarioId && u.Ativo && u.AdministradorGeral, cancellationToken);
        var erro = await context.ErrosCatalogo.AsNoTracking().Include(e => e.Autor).Include(e => e.Publicacoes).ThenInclude(p => p.TurmasAlvo)
            .SingleOrDefaultAsync(e => e.Id == id && e.Ativo && (usuarioId == null || administradorGlobal || e.AutorId == usuarioId ||
                e.Publicacoes.Any(p => p.ChaveVigente != null && (p.Nivel == NivelVisibilidade.PublicoGeral ||
                    (p.Nivel == NivelVisibilidade.Instituicao && p.EscolaId != null && context.VinculosEscolares.Any(v => v.UsuarioId == usuarioId && v.EscolaId == p.EscolaId && v.Ativo)) ||
                    (p.Nivel == NivelVisibilidade.Turmas && p.TurmasAlvo.Any(t => t.Turma.ProfessorResponsavelId == usuarioId || t.Turma.Alunos.Any(a => a.Id == usuarioId)))))), cancellationToken);
        return erro is null ? null : Mapear(erro);
    }

    public Task<List<ErroPublicadoResponse>> ListarAsync(int usuarioId, TipoUsuario tipoUsuario, CancellationToken cancellationToken = default)
        => ListarAsync(usuarioId, tipoUsuario, "ativo", cancellationToken);

    public async Task<List<ErroPublicadoResponse>> ListarAsync(int usuarioId, TipoUsuario tipoUsuario, string estado, CancellationToken cancellationToken = default)
    {
        var arquivado = string.Equals(estado, "arquivado", StringComparison.OrdinalIgnoreCase);
        var errosVisiveis = await ConsultarErrosVisiveisAsync(usuarioId, tipoUsuario, arquivado, cancellationToken);
        var erros = await errosVisiveis
            .Include(e => e.Autor)
            .Include(e => e.Publicacoes.Where(p => p.ChaveVigente != null))
                .ThenInclude(p => p.TurmasAlvo)
            .OrderByDescending(e => e.DataCriacao).ToListAsync(cancellationToken);
        return erros.Select(Mapear).ToList();
    }

    public async Task<IReadOnlyList<CategoriaPedagogicaDto>> ListarCategoriasPedagogicasAsync(int usuarioId,
        TipoUsuario tipoUsuario, CancellationToken cancellationToken)
    {
        var errosVisiveis = await ConsultarErrosVisiveisAsync(usuarioId, tipoUsuario, false, cancellationToken);
        var escolas = EscolasAtivasDe(usuarioId);
        var categorias = await errosVisiveis
            .Where(e => e.CategoriaPedagogicaNome != null &&
                (e.AutorId == usuarioId ||
                 context.VinculosEscolares.Any(v => v.UsuarioId == e.AutorId && v.Ativo && escolas.Contains(v.EscolaId)) ||
                 e.Publicacoes.Any(p => p.ChaveVigente != null && p.EscolaId != null && escolas.Contains(p.EscolaId.Value))))
            .Select(e => new { e.CategoriaPedagogicaCodigo, e.CategoriaPedagogicaNome })
            .Distinct()
            .ToListAsync(cancellationToken);

        return CategoriasPedagogicas.Opcoes.Concat(categorias
                .Where(c => CategoriasPedagogicas.Personalizada(c.CategoriaPedagogicaCodigo))
                .Select(c => CategoriasPedagogicas.Obter(c.CategoriaPedagogicaCodigo, c.CategoriaPedagogicaNome)!)
                .OrderBy(c => c.Nome, StringComparer.CurrentCultureIgnoreCase))
            .ToList();
    }

    private IQueryable<int> EscolasAtivasDe(int usuarioId) => context.VinculosEscolares
        .Where(v => v.UsuarioId == usuarioId && v.Ativo && v.Escola.Ativa)
        .Select(v => v.EscolaId);

    private async Task<IQueryable<ErroCatalogo>> ConsultarErrosVisiveisAsync(int usuarioId, TipoUsuario tipoUsuario,
        bool arquivado, CancellationToken cancellationToken)
    {
        var administradorGlobal = tipoUsuario == TipoUsuario.Administrador && await context.Usuarios
            .AnyAsync(u => u.Id == usuarioId && u.Ativo && u.AdministradorGeral, cancellationToken);
        var escolasDoAtor = EscolasAtivasDe(usuarioId);
        return context.ErrosCatalogo.AsNoTracking()
            .Where(e => arquivado ? !e.Ativo : e.Ativo)
            .Where(e => administradorGlobal || e.AutorId == usuarioId ||
                (tipoUsuario == TipoUsuario.Administrador && context.VinculosEscolares.Any(v => v.UsuarioId == e.AutorId && v.Ativo && v.Escola.Ativa && escolasDoAtor.Contains(v.EscolaId))) ||
                (!arquivado && e.Publicacoes.Any(p => p.ChaveVigente != null &&
                    (p.Nivel == NivelVisibilidade.PublicoGeral ||
                     (p.Nivel == NivelVisibilidade.Instituicao && p.EscolaId != null && escolasDoAtor.Contains(p.EscolaId.Value)) ||
                     (p.Nivel == NivelVisibilidade.Turmas && p.TurmasAlvo.Any(t => t.Turma.ProfessorResponsavelId == usuarioId || t.Turma.Alunos.Any(a => a.Id == usuarioId)))))));
    }

    private static string? NormalizarOpcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static void AtualizarExemplos(ErroCatalogo erro, PublicarErroRequest request)
    {
        var exemplos = request.Exemplos?.Select(e => new ExemploErroDto(e.Esperado.Trim(), e.Resposta.Trim())).ToArray()
            ?? ExemploErroDto.Ler(NormalizarOpcional(request.ExemploEsperado), NormalizarOpcional(request.ExemploResposta),
                erro.ExemplosAdicionaisJson);
        var primeiro = exemplos.FirstOrDefault();
        erro.ExemploEsperado = primeiro?.Esperado;
        erro.ExemploResposta = primeiro?.Resposta;
        erro.ExemplosAdicionaisJson = ExemploErroDto.GravarAdicionais(exemplos);
    }

    private static ErroPublicadoResponse Mapear(ErroCatalogo erro) => new(
        erro.Id, erro.Codigo, erro.Nome, erro.Descricao, erro.ExemploEsperado, erro.ExemploResposta,
        erro.ObservacaoPedagogica, erro.SerieAno, erro.AutorId, erro.Ativo, erro.DataCriacao, erro.DataAlteracao,
        erro.Autor?.Nome,
        erro.Publicacoes.Where(p => p.ChaveVigente != null).OrderByDescending(p => p.Versao).Select(p => p.Nivel.ToString()).FirstOrDefault() ?? NivelVisibilidade.Instituicao.ToString())
    {
        TemRegraExecutavel = erro.RegraClassificacao.HasValue,
        CategoriaPedagogica = CategoriasPedagogicas.DaDefinicao(erro),
        Exemplos = ExemploErroDto.Ler(erro.ExemploEsperado, erro.ExemploResposta, erro.ExemplosAdicionaisJson)
    };
}
