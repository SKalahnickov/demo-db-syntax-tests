using System.Data;

namespace Demo.DAL.Infrastructure;

public interface IDbConnectionFactory<TConnection> where TConnection : IDbConnection
{
    Task<TConnection> CreateConnectionAsync(CancellationToken cancellationToken = default);
}

public interface ITransactionScopeFactory
{
    IDisposable CreateScope();
}