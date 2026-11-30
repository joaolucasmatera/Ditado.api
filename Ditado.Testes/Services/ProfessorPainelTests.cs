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
        var options = new DbContextOptionsBuilder<DitadoDbContext>();
        var mysql = Environment.GetEnvironmentVariable("DITADO_PER98_MYSQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(mysql))
            options.UseInMemoryDatabase(Guid.NewGuid().ToString());
        else
        {
            var conexao = new MySqlConnector.MySqlConnectionStringBuilder(mysql);
            if (conexao.Server != "127.0.0.1" ||
                !System.Text.RegularExpressions.Regex.IsMatch(conexao.Database, @"\Aditado_per98_[a-f0-9]{12}\z"))
                throw new InvalidOperationException("O teste relacional exige um schema descartável PER-98 em loopback.");
            options.UseMySql(mysql, new MySqlServerVersion(new Version(8, 0, 21)));
        }
        _context = new DitadoDbContext(options.Options);
        if (_context.Database.IsRelational())
            _context.Database.Migrate();
        _service = new ProfessorService(_context);
    }

    public void Dispose()
    {
        if (!_context.Database.IsRelational())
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
    public async Task UsaMelhorTentativaPorAtribuicaoECalculaAcertoPorLacuna()
    {
        var professor = new Usuario { Nome = "Professor", Login = "professor@teste", Tipo = TipoUsuario.Professor, Ativo = true };
        var aluno = new Usuario { Nome = "Aluno", Login = "aluno@teste", Tipo = TipoUsuario.Aluno, Ativo = true };
        var ditado = new Dominio.Entidades.Ditado { Titulo = "Ditado curto", Autor = professor, Ativo = true };
        var segundo = new Dominio.Entidades.Ditado { Titulo = "Ditado longo", Autor = professor, Ativo = true };
        var semEntrega = new Dominio.Entidades.Ditado { Titulo = "Sem entrega", Autor = professor, Ativo = true };
        ditado.Segmentos = CriarLacunas(2);
        segundo.Segmentos = CriarLacunas(8);
        var turma = new Turma { Nome = "5º A", Serie = 5, AnoLetivo = 2026, ProfessorResponsavel = professor };
        turma.Alunos.Add(aluno);
        _context.AddRange(professor, aluno, ditado, segundo, semEntrega, turma);
        await _context.SaveChangesAsync();
        var agora = DateTime.UtcNow;
        var acentuacao = new ErroCatalogo { Codigo = "PER98-ACENTO", Nome = "Acentuação", Autor = professor };
        var nasalizacao = new ErroCatalogo { Codigo = "PER98-NASAL", Nome = "Nasalização", Autor = professor };
        static List<DitadoSegmento> CriarLacunas(int total) => Enumerable.Range(0, total)
            .Select(i => new DitadoSegmento { Ordem = i, Conteudo = "janela", Tipo = TipoSegmento.Lacuna }).ToList();
        _context.TurmaDitados.AddRange(new[] { ditado, segundo, semEntrega }.Select(d => new TurmaDitado
        {
            TurmaId = turma.Id,
            DitadoId = d.Id,
            DataAtribuicao = d == semEntrega ? agora.AddDays(-2) : agora.AddDays(-120),
            DataLimite = agora.AddDays(5)
        }));

        void AdicionarTentativa(Dominio.Entidades.Ditado d, int acertos, int total, DateTime data)
        {
            var tentativa = new RespostaDitado
            {
                DitadoId = d.Id, AlunoId = aluno.Id, DataRealizacao = data, Nota = 100m * acertos / total,
                RespostasSegmentos = d.Segmentos.Select((segmento, i) => new RespostaSegmento
                    { Segmento = segmento, RespostaEsperada = "janela", Correto = i < acertos }).ToList()
            };
            if (d == segundo && acertos == 4)
            {
                var incorretas = tentativa.RespostasSegmentos.Where(s => !s.Correto).ToList();
                incorretas[0].TiposErro.Add(new RespostaSegmentoTipoErro { TipoErro = TipoErro.Acentuacao, ErroCatalogo = acentuacao });
                incorretas[0].AnaliseLlm = new LlmAnaliseTarefa
                {
                    Estado = LlmAnaliseEstado.Concluida, PromptVersao = "fixture",
                    Candidatos =
                    {
                        new LlmAnaliseCandidato { ErroCatalogo = acentuacao, Estado = LlmCandidatoEstado.Correspondente },
                        new LlmAnaliseCandidato { ErroCatalogo = nasalizacao, Estado = LlmCandidatoEstado.Correspondente }
                    }
                };
                incorretas[1].AnaliseLlm = new LlmAnaliseTarefa { PromptVersao = "fixture" };
            }
            _context.RespostaDitados.Add(tentativa);
        }
        AdicionarTentativa(ditado, 2, 2, agora.AddDays(-1));
        AdicionarTentativa(ditado, 0, 2, agora.AddDays(-2));
        AdicionarTentativa(segundo, 4, 8, agora.AddDays(-1));
        AdicionarTentativa(segundo, 8, 8, agora.AddDays(-100));
        await _context.SaveChangesAsync();

        var painel = await _service.ObterPainelAsync(professor.Id);

        var resumo = Assert.Single(painel.Turmas);
        Assert.Equal(1, painel.TurmasAcompanhadas);
        Assert.Equal(1, painel.AlunosAcompanhados);
        Assert.Equal(2, painel.DitadosRealizados);
        Assert.Equal(10, painel.RespostasAvaliadas);
        Assert.Equal(60m, painel.AcertoMedio);
        Assert.Single(painel.Evolucao);
        Assert.Equal(2, resumo.DitadosRealizados);
        Assert.Equal(60m, resumo.AcertoMedio);
        Assert.Equal(60m, Assert.Single(painel.Alunos).AcertoMedio);
        var palavra = Assert.Single(painel.Palavras);
        Assert.Equal(12, palavra.Avaliacoes);
        Assert.Equal(6, palavra.Erros);
        Assert.Equal(2, painel.Erros.Count);
        Assert.All(painel.Erros, erro =>
        {
            Assert.Equal(1, erro.Ocorrencias);
            Assert.Equal(10, erro.RespostasAvaliadas);
        });
        Assert.Equal(1, painel.RespostasAguardandoClassificacao);
    }

    [Fact]
    public async Task ContaMesmoDitadoEmTurmasDistintasEExcluiOutraEscola()
    {
        var escola = new Escola { Nome = "Escola 1", Codigo = "PER98-1" };
        var outraEscola = new Escola { Nome = "Escola 2", Codigo = "PER98-2" };
        var professor = new Usuario { Nome = "Professor", Login = "prof@per98", Tipo = TipoUsuario.Professor, Ativo = true };
        var aluno = new Usuario { Nome = "Aluno", Login = "aluno@per98", Tipo = TipoUsuario.Aluno, Ativo = true };
        var outroAluno = new Usuario { Nome = "Outro aluno", Login = "outro@per98", Tipo = TipoUsuario.Aluno, Ativo = true };
        _context.VinculosEscolares.AddRange(
            new VinculoEscolar { Escola = escola, Usuario = professor, Papel = PapelEscolar.Professor },
            new VinculoEscolar { Escola = escola, Usuario = aluno, Papel = PapelEscolar.Aluno },
            new VinculoEscolar { Escola = outraEscola, Usuario = outroAluno, Papel = PapelEscolar.Aluno });

        var lacuna = new DitadoSegmento { Conteudo = "janela", Tipo = TipoSegmento.Lacuna };
        var ditado = new Dominio.Entidades.Ditado { Titulo = "Revisão", Autor = professor, Ativo = true, Segmentos = [lacuna] };
        var hoje = DateTime.UtcNow.Date;
        var inicio = hoje.AddDays(-89);
        var aplicacoes = new[] { escola, escola, outraEscola }.Select((tenant, i) =>
        {
            var participante = tenant == escola ? aluno : outroAluno;
            var turma = new Turma { Nome = $"Turma {i + 1}", Serie = 5, AnoLetivo = 2026,
                Escola = tenant, ProfessorResponsavel = professor, Alunos = { participante } };
            return new AplicacaoDitado
            {
                Escola = tenant, Turma = turma, Ditado = ditado, DataAtribuicao = inicio.AddDays(-20),
                Participacoes = { new ParticipacaoAplicacao { Aluno = participante, ConcedidaEm = inicio.AddDays(-20) } }
            };
        }).ToList();
        _context.AplicacoesDitados.AddRange(aplicacoes);
        await _context.SaveChangesAsync();

        void Registrar(AplicacaoDitado aplicacao, DateTime data, bool correto) =>
            _context.RespostaDitados.Add(new RespostaDitado
            {
                AplicacaoDitado = aplicacao, EscolaId = aplicacao.EscolaId, Ditado = ditado,
                Aluno = aplicacao.Participacoes.Single().Aluno,
                DataRealizacao = data, Nota = correto ? 100 : 0,
                RespostasSegmentos = [new RespostaSegmento { Segmento = lacuna, RespostaEsperada = "janela", Correto = correto }]
            });

        Registrar(aplicacoes[0], inicio, true);
        Registrar(aplicacoes[0], inicio.AddDays(1), false);
        Registrar(aplicacoes[1], hoje, true);
        Registrar(aplicacoes[1], hoje.AddDays(1), true);
        Registrar(aplicacoes[2], hoje, false);
        await _context.SaveChangesAsync();

        var painel = await _service.ObterPainelAsync(professor.Id);

        Assert.Equal(2, painel.TurmasAcompanhadas);
        Assert.Equal(1, painel.AlunosAcompanhados);
        Assert.Equal(2, painel.DitadosRealizados);
        Assert.Equal(2, painel.RespostasAvaliadas);
        Assert.Equal(100m, painel.AcertoMedio);
        Assert.Equal(3, Assert.Single(painel.Palavras).Avaliacoes);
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
