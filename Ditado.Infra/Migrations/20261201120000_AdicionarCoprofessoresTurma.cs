using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ditado.Infra.Migrations;

[DbContext(typeof(DitadoDbContext))]
[Migration("20261201120000_AdicionarCoprofessoresTurma")]
public sealed class AdicionarCoprofessoresTurma : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TurmaCoprofessor",
            columns: table => new
            {
                ProfessorId = table.Column<int>(type: "int", nullable: false),
                TurmaId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TurmaCoprofessor", x => new { x.ProfessorId, x.TurmaId });
                table.ForeignKey("FK_TurmaCoprofessor_Usuarios_ProfessorId", x => x.ProfessorId, "Usuarios", "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_TurmaCoprofessor_Turmas_TurmaId", x => x.TurmaId, "Turmas", "Id",
                    onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("IX_TurmaCoprofessor_TurmaId", "TurmaCoprofessor", "TurmaId");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("TurmaCoprofessor");
}
