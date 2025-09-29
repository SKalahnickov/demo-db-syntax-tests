using Demo.DAL.Interfaces;
using Demo.DAL.Models;
using Demo.DAL.Infrastructure;
using Dapper;
using Npgsql;

namespace Demo.DAL.Repositories;

public class OrderRepository : DbRepository<NpgsqlConnection>, IOrderRepository
{
    public OrderRepository(
        IDbConnectionFactory<NpgsqlConnection> connectionFactory,
        ITransactionScopeFactory scopeFactory,
        ILogger<OrderRepository> logger)
        : base(connectionFactory, scopeFactory, logger)
    {
    }

    public async Task<OrderModel[]> Insert(OrderModel[] models, CancellationToken token)
    {
        const string sql = @"
            INSERT INTO orders (user_id, description, amount, created_at)
            SELECT user_id, description, amount, created_at
            FROM unnest(@Models)
            RETURNING id, user_id, description, amount, created_at;";

        var param = new { Models = models };
        var connection = await GetConnectionAsync(token);
        var result = await connection.QueryAsync<OrderModel>(
            new CommandDefinition(sql, param, commandTimeout: CommandTimeout.Short, cancellationToken: token));

        return result.ToArray();
    }

    public async Task<(long TotalCount, OrderModel[] Models)> Select(QueryOrderModel query, CancellationToken token)
    {
        var sql = @"
            SELECT id, user_id, description, amount, created_at
            FROM orders";

        var conditions = new List<string>();
        var param = new DynamicParameters();

        if (query.UserId.HasValue)
        {
            param.Add("UserId", query.UserId.Value);
            conditions.Add("user_id = @UserId");
        }

        if (query.MinAmount.HasValue)
        {
            param.Add("MinAmount", query.MinAmount.Value);
            conditions.Add("amount >= @MinAmount");
        }

        if (query.MaxAmount.HasValue)
        {
            param.Add("MaxAmount", query.MaxAmount.Value);
            conditions.Add("amount <= @MaxAmount");
        }

        if (query.DateFrom.HasValue)
        {
            param.Add("DateFrom", query.DateFrom.Value);
            conditions.Add("created_at >= @DateFrom");
        }

        if (query.DateTo.HasValue)
        {
            param.Add("DateTo", query.DateTo.Value);
            conditions.Add("created_at <= @DateTo");
        }

        if (conditions.Count > 0)
        {
            sql += " WHERE " + string.Join(" AND ", conditions);
        }

        var sqlCount = $"SELECT count(*) FROM ({sql}) x;";
        sql += " ORDER BY created_at DESC";

        var cmd = new CommandDefinition(
            $"{sql}; {sqlCount}",
            param,
            commandTimeout: CommandTimeout.Short,
            cancellationToken: token);

        var connection = await GetConnectionAsync(token);
        using var multi = await connection.QueryMultipleAsync(cmd);

        var result = multi.Read<OrderModel>().ToArray();
        var totalCount = multi.Read<long>().Single();

        return (totalCount, result);
    }

    public async Task<OrderModel[]> GetByUserId(long userId, CancellationToken token)
    {
        const string sql = "SELECT id, user_id, description, amount, created_at FROM orders WHERE user_id = @UserId ORDER BY created_at DESC;";

        var param = new { UserId = userId };
        var connection = await GetConnectionAsync(token);
        var result = await connection.QueryAsync<OrderModel>(
            new CommandDefinition(sql, param, commandTimeout: CommandTimeout.Short, cancellationToken: token));

        return result.ToArray();
    }

    public async Task Delete(long[] ids, CancellationToken token)
    {
        const string sql = "DELETE FROM orders WHERE id = ANY(@Ids);";

        var param = new { Ids = ids };
        var connection = await GetConnectionAsync(token);
        await connection.ExecuteAsync(new CommandDefinition(
            sql, param, commandTimeout: CommandTimeout.Short, cancellationToken: token));
    }
}
