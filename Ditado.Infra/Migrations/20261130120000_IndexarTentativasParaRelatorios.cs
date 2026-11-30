using Ditado.Infra.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ditado.Infra.Migrations;

[DbContext(typeof(DitadoDbContext))]
[Migration("20261130120000_IndexarTentativasParaRelatorios")]
public sealed class IndexarTentativasParaRelatorios : Migration
{
    private const string PorAplicacao = "IX_RespostasDitados_AplicacaoDitadoId_DataRealizacao";
    private const string PorDitado = "IX_RespostasDitados_DitadoId_AplicacaoDitadoId_DataRealizacao";
    private const string Tabela = "RespostasDitados";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(PorAplicacao, Tabela, new[] { "AplicacaoDitadoId", "DataRealizacao" });
        migrationBuilder.CreateIndex(PorDitado, Tabela, new[] { "DitadoId", "AplicacaoDitadoId", "DataRealizacao" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(PorDitado, Tabela);
        migrationBuilder.DropIndex(PorAplicacao, Tabela);
    }
}
