using Demo.DAL.Interfaces;
using Demo.DAL.Repositories;
using Demo.DAL.Infrastructure;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                      "Host=localhost;Database=demo_db;Username=postgres;Password=password;";

builder.Services.AddSingleton<IDbConnectionFactory<NpgsqlConnection>>(
    _ => new NpgsqlConnectionFactory(connectionString));
builder.Services.AddSingleton<ITransactionScopeFactory, TransactionScopeFactory>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

var app = builder.Build();

app.UseHttpsRedirection();

app.Run();
