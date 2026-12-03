using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Ditado.Testes.Infra;

internal static class BancoRelatoriosFixture
{
    internal static bool ConfigurarMySqlDescartavel(DbContextOptionsBuilder options)
    {
        var mysql = Environment.GetEnvironmentVariable("DITADO_PER98_MYSQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(mysql)) return false;
        var conexao = new MySqlConnectionStringBuilder(mysql);
        if (conexao.Server != "127.0.0.1" || !Regex.IsMatch(conexao.Database, @"\Aditado_per98_[a-f0-9]{12}\z"))
            throw new InvalidOperationException("O teste relacional exige um schema descartável PER-98 em loopback.");
        options.UseMySql(mysql, new MySqlServerVersion(new Version(8, 0, 21)));
        return true;
    }
}
