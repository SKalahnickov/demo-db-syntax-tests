using Demo.DAL.Interfaces;
using Demo.DAL.Models;
using Demo.DAL.Infrastructure;
using Dapper;
using Npgsql;

namespace Demo.DAL.Repositories;

public class UserRepository : DbRepository<NpgsqlConnection>, IUserRepository
{
    public UserRepository(
        IDbConnectionFactory<NpgsqlConnection> connectionFactory,
        ITransactionScopeFactory scopeFactory,
        ILogger<UserRepository> logger)
        : base(connectionFactory, scopeFactory, logger)
    {
    }

    public async Task<UserModel[]> Insert(UserModel[] models, long? userId, CancellationToken token)
    {
        const string sql = @"
            INSERT INTO users (name, email, created_at, is_active)
            SELECT name, email, created_at, is_active
            FROM unnest(@Models)
            RETURNING id, name, email, created_at, is_active;";

        var param = new { Models = models };
        var connection = await GetConnectionAsync(token);
        var result = await connection.QueryAsync<UserModel>(
            new CommandDefinition(sql, param, commandTimeout: CommandTimeout.Short, cancellationToken: token));

        return result.ToArray();
    }

    public async Task<(long TotalCount, UserModel[] Models)> Select(QueryUserModel query, CancellationToken token)
    {
        var sql = @"
            SELECT id, name, email, created_at, is_active
            FROM users";

        var conditions = new List<string>();
        var param = new DynamicParameters();

        if (!string.IsNullOrEmpty(query.Name))
        {
            param.Add("Name", $"%{query.Name}%");
            conditions.Add("name ILIKE @Name");
        }

        if (!string.IsNullOrEmpty(query.Email))
        {
            param.Add("Email", query.Email);
            conditions.Add("email = @Email");
        }

        if (query.IsActive.HasValue)
        {
            param.Add("IsActive", query.IsActive.Value);
            conditions.Add("is_active = @IsActive");
        }

        if (conditions.Count > 0)
        {
            sql += " WHERE " + string.Join(" AND ", conditions);
        }

        var sqlCount = $"SELECT count(*) FROM ({sql}) x;";

        sql += $" LIMIT {query.PageSize} OFFSET {(query.Page - 1) * query.PageSize}";

        var cmd = new CommandDefinition(
            $"{sql}; {sqlCount}",
            param,
            commandTimeout: CommandTimeout.Short,
            cancellationToken: token);

        var connection = await GetConnectionAsync(token);
        using var multi = await connection.QueryMultipleAsync(cmd);

        var result = multi.Read<UserModel>().ToArray();
        var totalCount = multi.Read<long>().Single();

        return (totalCount, result);
    }

    public async Task Update(UserModel[] models, long? userId, CancellationToken token)
    {
        const string sql = @"
            UPDATE users
            SET name = x.name, email = x.email, is_active = x.is_active
            FROM unnest(@Models) x
            WHERE users.id = x.id;";

        var param = new { Models = models };
        var cmd = new CommandDefinition(sql, param, commandTimeout: CommandTimeout.Medium, cancellationToken: token);
        var connection = await GetConnectionAsync(token);

        await connection.ExecuteAsync(cmd);
    }

    public async Task Delete(long[] ids, CancellationToken token)
    {
        const string sql = "DELETE FROM users WHERE id = ANY(@Ids);";

        var param = new { Ids = ids };
        var connection = await GetConnectionAsync(token);
        await connection.ExecuteAsync(new CommandDefinition(
            sql, param, commandTimeout: CommandTimeout.Short, cancellationToken: token));
    }

    public async Task<UserModel[]> GetActiveUsers(CancellationToken token)
    {
        const string sql = "SELECT id, name, email, created_at, is_active FROM users WHERE is_active = true;";

        var connection = await GetConnectionAsync(token);
        var result = await connection.QueryAsync<UserModel>(
            new CommandDefinition(sql, commandTimeout: CommandTimeout.Short, cancellationToken: token));

        return result.ToArray();
    }

    public async Task<UserModel[]> SearchByEmail(string email, CancellationToken token)
    {
        const string sql = "SELECT id, name, email, created_at, is_active FROM users WHERE email ILIKE @Email;";

        var param = new { Email = $"%{email}%" };
        var connection = await GetConnectionAsync(token);
        var result = await connection.QueryAsync<UserModel>(
            new CommandDefinition(sql, param, commandTimeout: CommandTimeout.Short, cancellationToken: token));

        return result.ToArray();
    }
}
