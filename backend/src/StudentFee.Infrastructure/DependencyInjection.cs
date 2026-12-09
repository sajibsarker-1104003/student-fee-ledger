using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using StudentFee.Application.Abstractions;

namespace StudentFee.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var pg = config["POSTGRES_CONNECTION"]
                 ?? throw new InvalidOperationException("POSTGRES_CONNECTION environment variable is not set.");
        var redis = config["REDIS_CONNECTION"]
                    ?? throw new InvalidOperationException("REDIS_CONNECTION environment variable is not set.");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(pg).UseSnakeCaseNamingConvention());
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IReceiptNumberService, ReceiptNumberService>();
        services.AddScoped<IStudentRowLocker, StudentRowLocker>();

        var redisOptions = ConfigurationOptions.Parse(redis);
        redisOptions.AbortOnConnectFail = false; // app can start before Redis; payments fail safely until it is up
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisOptions));
        services.AddSingleton<IDistributedLock, RedisDistributedLock>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }

    /// <summary>Creates the schema (retries while PostgreSQL is starting up).</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInit");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.EnsureCreatedAsync();
                log.LogInformation("Database ready.");
                return;
            }
            catch (Exception ex) when (attempt < 30)
            {
                log.LogWarning("Database not ready (attempt {Attempt}/30): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
    }
}
