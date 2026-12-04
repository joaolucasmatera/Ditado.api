using Ditado.Aplicacao.DTOs.Professores;
using Ditado.Dominio.Entidades;
using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Ditado.Aplicacao.Services;

public sealed class FeedbackProfessorOptions
{
    public int RetencaoDias { get; set; } = 60;
}

public sealed class FeedbackProfessorService(DitadoDbContext context, ProfessorService professores,
    IOptions<FeedbackProfessorOptions> options)
{
    public async Task<PainelProfessorFeedbackDto?> BuscarAsync(int professorId, PainelProfessorDto painel, CancellationToken ct)
    {
        if (painel.FeedbackEscopo is null || painel.RespostasAvaliadas == 0) return null;
        var corte = DateTime.UtcNow.AddDays(-options.Value.RetencaoDias);
        var salvo = await context.FeedbacksProfessores.AsNoTracking().Where(f =>
                f.ProfessorId == professorId && f.EscolaId == painel.FeedbackEscolaId &&
                f.Escopo == painel.FeedbackEscopo && f.PeriodoInicio == painel.PeriodoInicio &&
                f.PeriodoFim == painel.PeriodoFim && f.CriadoEm > corte)
            .OrderByDescending(f => f.CriadoEm).ThenByDescending(f => f.Id)
            .Select(f => new { f.Texto, f.CriadoEm, f.Provedor, f.Modelo }).FirstOrDefaultAsync(ct);
        return salvo is null ? null : new(salvo.Texto, DateTime.SpecifyKind(salvo.CriadoEm, DateTimeKind.Utc), salvo.Provedor, salvo.Modelo);
    }

    public async Task<PainelProfessorFeedbackDto?> SalvarAsync(int professorId, PainelProfessorDto painel,
        string texto, string promptVersao, string? provedor, string? modelo, CancellationToken ct)
    {
        if (painel.FeedbackEscopo is null ||
            painel.FeedbackEscopo != await professores.ObterEscopoFeedbackAsync(professorId, ct, painel.TurmaId, painel.AlunoId)) return null;
        var feedback = new FeedbackProfessor
        {
            ProfessorId = professorId, EscolaId = painel.FeedbackEscolaId, Escopo = painel.FeedbackEscopo,
            PeriodoInicio = painel.PeriodoInicio, PeriodoFim = painel.PeriodoFim, CriadoEm = DateTime.UtcNow,
            Texto = texto, PromptVersao = promptVersao, Provedor = provedor, Modelo = modelo
        };
        context.FeedbacksProfessores.Add(feedback);
        await context.SaveChangesAsync(ct);
        return new(feedback.Texto, feedback.CriadoEm, feedback.Provedor, feedback.Modelo);
    }

    public async Task RemoverExpiradosAsync(CancellationToken ct)
    {
        const int lote = 500;
        var corte = DateTime.UtcNow.AddDays(-options.Value.RetencaoDias);
        var expirados = context.FeedbacksProfessores.Where(f => f.CriadoEm <= corte);
        while (true)
        {
            var ids = await expirados.OrderBy(f => f.CriadoEm).ThenBy(f => f.Id).Select(f => f.Id).Take(lote).ToListAsync(ct);
            if (ids.Count == 0) return;
            await expirados.Where(f => ids.Contains(f.Id)).ExecuteDeleteAsync(ct);
            if (ids.Count < lote) return;
        }
    }
}
