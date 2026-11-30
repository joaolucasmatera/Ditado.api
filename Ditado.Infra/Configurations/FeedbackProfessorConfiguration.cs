using Ditado.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ditado.Infra.Configurations;

public sealed class FeedbackProfessorConfiguration : IEntityTypeConfiguration<FeedbackProfessor>
{
    public void Configure(EntityTypeBuilder<FeedbackProfessor> builder)
    {
        builder.ToTable("FeedbacksProfessores");
        builder.HasKey(f => f.Id);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(f => f.ProfessorId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Escola>().WithMany().HasForeignKey(f => f.EscolaId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(f => f.Escopo).HasMaxLength(64).IsRequired();
        builder.Property(f => f.Texto).HasMaxLength(4000).IsRequired();
        builder.Property(f => f.PromptVersao).HasMaxLength(80).IsRequired();
        builder.Property(f => f.Provedor).HasMaxLength(80);
        builder.Property(f => f.Modelo).HasMaxLength(200);
        builder.HasIndex(f => new { f.ProfessorId, f.Escopo, f.PeriodoFim, f.CriadoEm })
            .HasDatabaseName("IX_FeedbacksProfessores_Recorte");
        builder.HasIndex(f => f.CriadoEm);
    }
}
