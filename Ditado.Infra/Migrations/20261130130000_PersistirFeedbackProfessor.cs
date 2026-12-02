using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ditado.Infra.Migrations;

[DbContext(typeof(DitadoDbContext))]
[Migration("20261130130000_PersistirFeedbackProfessor")]
public sealed class PersistirFeedbackProfessor : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FeedbacksProfessores",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                ProfessorId = table.Column<int>(type: "int", nullable: false),
                EscolaId = table.Column<int>(type: "int", nullable: true),
                Escopo = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                PeriodoInicio = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                PeriodoFim = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                CriadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                Texto = table.Column<string>(type: "varchar(4000)", maxLength: 4000, nullable: false),
                PromptVersao = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                Provedor = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true),
                Modelo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FeedbacksProfessores", x => x.Id);
                table.ForeignKey("FK_FeedbacksProfessores_Usuarios_ProfessorId", x => x.ProfessorId, "Usuarios", "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_FeedbacksProfessores_Escolas_EscolaId", x => x.EscolaId, "Escolas", "Id",
                    onDelete: ReferentialAction.Cascade);
            }).Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex("IX_FeedbacksProfessores_Recorte", "FeedbacksProfessores",
            new[] { "ProfessorId", "Escopo", "PeriodoFim", "CriadoEm" });
        migrationBuilder.CreateIndex("IX_FeedbacksProfessores_CriadoEm", "FeedbacksProfessores", "CriadoEm");
        migrationBuilder.CreateIndex("IX_FeedbacksProfessores_EscolaId", "FeedbacksProfessores", "EscolaId");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("FeedbacksProfessores");
}
