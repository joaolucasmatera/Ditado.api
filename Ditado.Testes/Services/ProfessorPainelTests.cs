using Ditado.Aplicacao.Services;
using Ditado.Dominio.Entidades;
using Ditado.Dominio.Enums;
using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Ditado.Testes.Services;

public sealed class ProfessorPainelTests : IDisposable
{
    private readonly DitadoDbContext _context;
    private readonly ProfessorService _service;

    public ProfessorPainelTests()
    {
        _context = new DitadoDbContext(new DbContextOptionsBuilder<DitadoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        _service = new ProfessorService(_context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task SemTurmasAutorizadas_RetornaBaseZero()
    {
        var professor = new Usuario { Nome = "Professor", Login = "professor@teste", Tipo = TipoUsuario.Professor, Ativo = true };
        _context.Usuarios.Add(professor);
        await _context.SaveChangesAsync();

        var painel = await _service.ObterPainelAsync(professor.Id);

        Assert.Equal(0, painel.TurmasAcompanhadas);
        Assert.Equal(0, painel.AlunosAcompanhados);
        Assert.Equal(0, painel.RespostasAvaliadas);
        Assert.Equal(0, painel.DitadosRealizados);
        Assert.Null(painel.AcertoMedio);
        Assert.Empty(painel.Evolucao);
    }

    [Fact]
    public async Task ComTurmaEResposta_AgregaAlunosDitadosEvolucao()
    {
        var professor = new Usuario { Nome = "Professor", Login = "professor@teste", Tipo = TipoUsuario.Professor, Ativo = true };
        var aluno = new Usuario { Nome = "Aluno", Login = "aluno@teste", Tipo = TipoUsuario.Aluno, Ativo = true };
        var ditado = new Dominio.Entidades.Ditado { Titulo = "Ditado", AutorId = 1, Ativo = true };
        var turma = new Turma { Nome = "5º A", Serie = 5, AnoLetivo = 2026, ProfessorResponsavel = professor };
        turma.Alunos.Add(aluno);
        _context.AddRange(professor, aluno, ditado, turma);
        await _context.SaveChangesAsync();
        _context.TurmaDitados.Add(new TurmaDitado
        {
            TurmaId = turma.Id,
            DitadoId = ditado.Id,
            DataAtribuicao = DateTime.UtcNow.AddDays(-2),
            DataLimite = DateTime.UtcNow.AddDays(5)
        });
        _context.RespostaDitados.Add(new RespostaDitado
        {
            DitadoId = ditado.Id,
            AlunoId = aluno.Id,
            DataRealizacao = DateTime.UtcNow.AddDays(-1),
            Nota = 82
        });
        await _context.SaveChangesAsync();

        var painel = await _service.ObterPainelAsync(professor.Id);

        var resumo = Assert.Single(painel.Turmas);
        Assert.Equal(1, painel.TurmasAcompanhadas);
        Assert.Equal(1, painel.AlunosAcompanhados);
        Assert.Equal(1, painel.DitadosRealizados);
        Assert.Equal(1, painel.RespostasAvaliadas);
        Assert.Equal(82m, painel.AcertoMedio);
        Assert.Single(painel.Evolucao);
        Assert.Equal(1, resumo.DitadosRealizados);
        Assert.Equal(82m, resumo.AcertoMedio);
    }

    [Fact]
    public async Task NaoIncluiTurmaDeOutroProfessor()
    {
        var professor = new Usuario { Nome = "Professor 1", Login = "p1@teste", Tipo = TipoUsuario.Professor, Ativo = true };
        var outro = new Usuario { Nome = "Professor 2", Login = "p2@teste", Tipo = TipoUsuario.Professor, Ativo = true };
        _context.Usuarios.AddRange(professor, outro);
        _context.Turmas.Add(new Turma { Nome = "Permitida", Serie = 5, AnoLetivo = 2026, ProfessorResponsavel = professor });
        _context.Turmas.Add(new Turma { Nome = "Fora do escopo", Serie = 5, AnoLetivo = 2026, ProfessorResponsavel = outro });
        await _context.SaveChangesAsync();

        var painel = await _service.ObterPainelAsync(professor.Id);

        var turma = Assert.Single(painel.Turmas);
        Assert.Equal("Permitida", turma.TurmaNome);
    }
}
