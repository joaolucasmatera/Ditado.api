using Microsoft.EntityFrameworkCore.Migrations;


#nullable disable

namespace Ditado.Infra.Migrations
{
    /// <inheritdoc />
    public partial class CriarUsuarioAdminInicialTemp : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			// Preserva o registro histórico sem habilitar a credencial padrão em bancos novos.
			migrationBuilder.InsertData(
				table: "Usuarios",
				columns: new[] { "Nome", "Login", "SenhaHash", "Tipo", "Ativo", "DataCriacao", "DataUltimoAcesso" },
				values: new object[]
				{
					"Administrador Temporário",
					"admin@admin.com",
					string.Empty,
					1, // TipoUsuario.Administrador
                    false,
					DateTime.UtcNow,
					null
				}
			);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.Sql("DELETE FROM Usuarios WHERE Login = 'admin@admin.com'");
		}

	}
}
