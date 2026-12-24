using Testcontainers.PostgreSql;
using Zapateria.Tests.Integracion;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace Zapateria.Tests.Integracion;

/// <summary>Un PostgreSQL 17 real en Docker para todas las pruebas de integración; cada prueba usa su propia base.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17").Build();

    public string CadenaDeConexion(string baseDeDatos) =>
        new Npgsql.NpgsqlConnectionStringBuilder(_contenedor.GetConnectionString()) { Database = baseDeDatos }.ConnectionString;

    public async ValueTask InitializeAsync() => await _contenedor.StartAsync();

    public async ValueTask DisposeAsync() => await _contenedor.DisposeAsync();
}
