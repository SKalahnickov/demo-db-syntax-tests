using System.Transactions;
using Npgsql;

namespace Demo.DAL.Infrastructure;

public class NpgsqlConnectionFactory : IDbConnectionFactory<NpgsqlConnection>
{
    private readonly string _connectionString;

    public NpgsqlConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<NpgsqlConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}

public class TransactionScopeFactory : ITransactionScopeFactory
{
    public IDisposable CreateScope()
    {
        return new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
    }
}

public static class CommandTimeout
{
    public const int Short = 30;
    public const int Medium = 120;
    public const int Long = 300;
}
