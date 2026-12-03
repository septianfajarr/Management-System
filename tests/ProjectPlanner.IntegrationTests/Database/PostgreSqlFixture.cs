using Microsoft.EntityFrameworkCore;
using Npgsql;
using ProjectPlanner.Infrastructure.Persistence;

namespace ProjectPlanner.IntegrationTests.Database;

/// <summary>
/// Menyediakan database PostgreSQL sementara untuk integration test.
/// Database dibuat dari instance PostgreSQL lokal (Laragon) atau dari
/// connection string yang diberikan lewat
/// <c>PROJECTPLANNER_TEST_CONNECTION_STRING</c>, lalu dihapus setelah test.
/// </summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=postgres;Username=postgres";

    private readonly string _databaseName =
        $"projectplanner_test_{Guid.CreateVersion7():N}";

    private readonly NpgsqlConnectionStringBuilder _adminConnection;

    private DbContextOptions<AppDbContext>? _options;

    private bool _databaseCreated;

    public string DatabaseConnectionString { get; private set; } = string.Empty;

    public PostgreSqlFixture()
    {
        var configured = Environment.GetEnvironmentVariable(
            "PROJECTPLANNER_TEST_CONNECTION_STRING");

        _adminConnection = new NpgsqlConnectionStringBuilder(
            string.IsNullOrWhiteSpace(configured)
                ? DefaultConnectionString
                : configured);

        if (string.IsNullOrWhiteSpace(_adminConnection.Database))
        {
            _adminConnection.Database = "postgres";
        }
    }

    /// <summary>
    /// Membuat context baru agar setiap test memiliki change tracker sendiri.
    /// </summary>
    public AppDbContext CreateContext()
    {
        if (_options is null)
        {
            throw new InvalidOperationException(
                "Fixture database belum diinisialisasi.");
        }

        return new AppDbContext(_options);
    }

    public async Task InitializeAsync()
    {
        await ExecuteAdminCommandAsync($"CREATE DATABASE \"{_databaseName}\";");
        _databaseCreated = true;

        var databaseConnection = new NpgsqlConnectionStringBuilder(
            _adminConnection.ConnectionString)
        {
            Database = _databaseName,
        };

        DatabaseConnectionString = databaseConnection.ConnectionString;

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(databaseConnection.ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        await using var context = new AppDbContext(_options);
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        // Pastikan seluruh koneksi ke database test sudah dilepas sebelum drop.
        NpgsqlConnection.ClearAllPools();

        if (_databaseCreated)
        {
            await ExecuteAdminCommandAsync(
                $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE);");
        }
    }

    private async Task ExecuteAdminCommandAsync(string sql)
    {
        try
        {
            await using var connection = new NpgsqlConnection(
                _adminConnection.ConnectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException exception)
        {
            throw new InvalidOperationException(
                "PostgreSQL untuk integration test tidak dapat dihubungi. " +
                "Jalankan PostgreSQL di Laragon (port 5432) atau set " +
                "PROJECTPLANNER_TEST_CONNECTION_STRING ke database maintenance " +
                "PostgreSQL yang dapat membuat database.",
                exception);
        }
    }
}
