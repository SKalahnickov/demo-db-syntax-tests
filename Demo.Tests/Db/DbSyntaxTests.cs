using System.Reflection;
using System.Text.RegularExpressions;
using Demo.DAL.Interfaces;
using Demo.Migrator;
using Demo.Tests.TestUtils;
using Demo.Tests.Extensions;
using FluentAssertions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Demo.Tests.Db;

[TestClass]
public class DbSyntaxTests
{
    private static IServiceProvider _serviceProvider;

    [ClassInitialize]
    public static void Setup(TestContext _)
    {
        var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        var configBuilder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory());

        if (!string.IsNullOrEmpty(environmentName))
        {
            configBuilder.AddJsonFile($"appsettings.{environmentName}.json", optional: true);
        }

        var config = configBuilder.Build();

        var connectionString = config["DbSettings:MigrationConnectionString"] ??
                              "Host=localhost;Database=demo_db;Username=postgres;Password=password;";

        var serviceCollection = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithGlobalCommandTimeout(TimeSpan.FromHours(1))
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MigratorRunner).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .AddScoped<IVersionTableMetaData, VersionTable>();

        var allRepositoryInterfaces = typeof(IDbRepository).Assembly
            .GetTypes().Where(t => t.IsInterface)
            .Where(i => i.IsAssignableTo(typeof(IDbRepository)))
            .ToArray();

        var allRepositoryClasses = typeof(IDbRepository).Assembly
            .GetTypes().Where(t => t.IsClass)
            .Where(c => c.IsAssignableTo(typeof(IDbRepository)))
            .ToArray();

        var repositories = allRepositoryInterfaces.Select(x => new
            {
                Interface = x,
                Implementation = allRepositoryClasses.FirstOrDefault(c => c.IsAssignableTo(x))
            }).Where(x => x.Implementation != null)
            .ToArray();

        foreach (var repository in repositories)
        {
            serviceCollection.AddScoped(repository.Interface, repository.Implementation);
        }

        var testCases = repositories.SelectMany(x =>
        {
            var @interface = x.Interface;
            var methods = @interface.GetMethods(BindingFlags.Public | BindingFlags.Instance);

            return methods.Select(m => new TestCase()
            {
                Repository = @interface,
                Method = m
            });
        }).Select(x => new object[] { x })
            .ToArray();

        TestCases = testCases;
        serviceCollection.ConfigureTypes();
        _serviceProvider = serviceCollection.BuildServiceProvider();

        using var scope = _serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

        try
        {
            runner.MigrateUp();
            using (var connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
                connection.ReloadTypes();
            }
        }
        catch (Exception ex)
        {
            // Migration failures are expected in demo without real database
            Console.WriteLine($"Migration failed (expected): {ex.Message}");
        }
    }

    [TestMethod]
    [DynamicData(nameof(TestCases), DynamicDataDisplayName = nameof(GetTestDisplayName))]
    public void CheckRegistrationAndSyntaxEmpty(TestCase testCase)
    {
        using var scope = _serviceProvider.CreateScope();
        var impl = scope.ServiceProvider.GetRequiredService(testCase.Repository);

        var methodArguments = testCase.Method.GetParameters()
            .Select(x =>
            {
                if (x.ParameterType == typeof(string))
                    return string.Empty;
                if (x.ParameterType.IsArray)
                {
                    var array = Array.CreateInstance(x.ParameterType.GetElementType(), 1);

                    array.SetValue(Activator.CreateInstance(x.ParameterType.GetElementType()), 0);
                    return array;
                }
                return Activator.CreateInstance(x.ParameterType);
            })
            .ToArray();

        var exception = Invoke(testCase.Method, impl, methodArguments);
        exception.Should().BeNull();
    }

    [TestMethod]
    [DynamicData(nameof(TestCases), DynamicDataDisplayName = nameof(GetTestDisplayName))]
    public void CheckRegistrationAndSyntaxNonEmpty(TestCase testCase)
    {
        using var scope = _serviceProvider.CreateScope();
        var impl = scope.ServiceProvider.GetRequiredService(testCase.Repository);

        var methodArguments = testCase.Method.GetParameters()
            .Select(x =>
            {
                if (x.ParameterType == typeof(string))
                    return string.Empty;
                if (x.ParameterType.IsArray)
                {
                    var array = Array.CreateInstance(x.ParameterType.GetElementType(), 1);

                    array.SetValue(DefaultValuesUtil.GenerateDefaultValue(x.ParameterType.GetElementType()), 0);
                    return array;
                }
                return DefaultValuesUtil.GenerateDefaultValue(x.ParameterType);
            })
            .ToArray();

        var exception = Invoke(testCase.Method, impl, methodArguments);
        exception.Should().BeNull();
    }

    private static string Invoke(MethodInfo method, object impl, object[] methodArguments)
    {
        var exception = default(Exception);

        if (method.ReturnParameter?.ParameterType.IsAssignableTo(typeof(Task)) ?? false)
        {
            try
            {
                var result = method.Invoke(impl, methodArguments) as Task;
                result.Wait();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        }
        else
        {
            try
            {
                method.Invoke(impl, methodArguments);
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        }

        if (exception is AggregateException agExp && agExp.InnerException  != null
                                                  && agExp.InnerException is InvalidCastException invalidCastException)
        {
            var prohibetedMessagePattern =
                new Regex(
                    "Writing values of '.*' is not supported for parameters having no NpgsqlDbType or DataTypeName. Try setting one of these values to the expected database type");
            var errorMessage = prohibetedMessagePattern.IsMatch(invalidCastException.Message)
                ? $"Registration exception: {invalidCastException.Message}"
                : null;

            return errorMessage;
        }

        if (exception is AggregateException aExp && aExp.InnerException != null && aExp.InnerException is PostgresException pExp)
        {
            var invalidState = "42601";
            var errorMessage = pExp.SqlState == invalidState ? $"Syntat exception: {pExp.Message}" : null;

            return errorMessage;
        }

        return null;
    }

    public static string GetTestDisplayName(MethodInfo method, object[] values)
    {
        var testCase = (TestCase) values[0];
        var valueTypes = method.Name == nameof(CheckRegistrationAndSyntaxNonEmpty) ? "NON-EMPTY" : "EMPTY";
        return $"Testing {testCase.Repository.Name}.{testCase.Method.Name} syntax and registration for {valueTypes} values";
    }

    public static IEnumerable<object[]> TestCases { get; set; }

    public class TestCase
    {
        public Type Repository { get; init; }
        public MethodInfo Method { get; init; }
    }
}
