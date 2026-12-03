using Ditado.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ditado.Infra.Configurations;

public class TurmaConfiguration : IEntityTypeConfiguration<Turma>
{
    public void Configure(EntityTypeBuilder<Turma> builder)
    {
        builder.ToTable("Turmas");
        
        builder.HasKey(t => t.Id);
        
        builder.Property(t => t.Nome)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(t => t.Serie)
            .IsRequired();
        
        builder.Property(t => t.AnoLetivo)
            .IsRequired();
        
        builder.Property(t => t.Semestre)
            .HasMaxLength(16);
        
        builder.Property(t => t.Descricao)
            .HasMaxLength(500);
        
        builder.Property(t => t.Ativo)
            .IsRequired();
        
        builder.Property(t => t.DataCriacao)
            .IsRequired();

        builder.HasIndex(t => t.EscolaId);
        builder.HasOne(t => t.Escola)
            .WithMany()
            .HasForeignKey(t => t.EscolaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relacionamento: Turma -> Professor Respons�vel
        builder.HasOne(t => t.ProfessorResponsavel)
            .WithMany(u => u.TurmasComoProfessor)
            .HasForeignKey(t => t.ProfessorResponsavelId)
            .OnDelete(DeleteBehavior.Restrict); // N�o permite deletar professor se tiver turma

        builder.HasMany(t => t.Coprofessores).WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "TurmaCoprofessor",
                j => j.HasOne<Usuario>().WithMany().HasForeignKey("ProfessorId").OnDelete(DeleteBehavior.Cascade),
                j => j.HasOne<Turma>().WithMany().HasForeignKey("TurmaId").OnDelete(DeleteBehavior.Cascade));

        // Relacionamento: Turma -> Alunos (N:N)
        builder.HasMany(t => t.Alunos)
            .WithMany(u => u.TurmasComoAluno)
            .UsingEntity<Dictionary<string, object>>(
                "TurmaAluno",
                j => j.HasOne<Usuario>().WithMany().HasForeignKey("AlunoId").OnDelete(DeleteBehavior.Cascade),
                j => j.HasOne<Turma>().WithMany().HasForeignKey("TurmaId").OnDelete(DeleteBehavior.Cascade)
            );
    }
}
