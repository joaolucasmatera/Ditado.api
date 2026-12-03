using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ditado.Infra.Migrations;

[DbContext(typeof(DitadoDbContext))]
[Migration("20261201130000_AdicionarFeedbackPedagogicoAluno")]
public sealed class AdicionarFeedbackPedagogicoAluno : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("FeedbackPedagogicoTentativa", "RespostasDitados", type: "longtext", nullable: true);
        migrationBuilder.AddColumn<string>("FeedbackPedagogicoErro", "RespostaSegmentos", type: "longtext", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("FeedbackPedagogicoErro", "RespostaSegmentos");
        migrationBuilder.DropColumn("FeedbackPedagogicoTentativa", "RespostasDitados");
    }
}
