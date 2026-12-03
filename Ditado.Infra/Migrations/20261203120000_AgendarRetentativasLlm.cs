using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ditado.Infra.Migrations;

[DbContext(typeof(DitadoDbContext))]
[Migration("20261203120000_AgendarRetentativasLlm")]
public sealed class AgendarRetentativasLlm : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>("ProximaTentativaEm", "LlmAnalisesTarefas", type: "datetime(6)", nullable: true);
        migrationBuilder.CreateIndex("IX_LlmAnalisesTarefas_Estado_ProximaTentativaEm", "LlmAnalisesTarefas",
            new[] { "Estado", "ProximaTentativaEm" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_LlmAnalisesTarefas_Estado_ProximaTentativaEm", "LlmAnalisesTarefas");
        migrationBuilder.DropColumn("ProximaTentativaEm", "LlmAnalisesTarefas");
    }
}
