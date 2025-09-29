using System.Data;

namespace Demo.DAL.Infrastructure;

public abstract class DbRepository<TConnection> where TConnection : IDbConnection
{
    protected readonly IDbConnectionFactory<TConnection> ConnectionFactory;
    protected readonly ITransactionScopeFactory ScopeFactory;
    protected readonly ILogger Logger;

    protected DbRepository(
        IDbConnectionFactory<TConnection> connectionFactory,
        ITransactionScopeFactory scopeFactory,
        ILogger logger)
    {
        ConnectionFactory = connectionFactory;
        ScopeFactory = scopeFactory;
        Logger = logger;
    }

    protected async Task<TConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        return await ConnectionFactory.CreateConnectionAsync(cancellationToken);
    }
}
