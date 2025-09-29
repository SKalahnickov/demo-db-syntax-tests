using Demo.DAL.Infrastructure;
using Demo.DAL.Interfaces;
using Demo.DAL.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Demo.Tests.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection ConfigureTypes(this IServiceCollection services)
    {
        services.AddSingleton<IDbConnectionFactory<NpgsqlConnection>>(
            _ => new NpgsqlConnectionFactory("Host=localhost;Database=demo_db;Username=postgres;Password=password;"));
        services.AddSingleton<ITransactionScopeFactory, TransactionScopeFactory>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();

        return services;
    }
}
