using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Web.Api.Infrastructure.Data;
using Web.Api.Infrastructure.Identity;
namespace Web.Api.IntegrationTests;

/// <summary>
/// Seeds the shared integration test database exactly once per test run, however many test hosts (assembly fixtures) are created,
/// and cleans it up once, when the last host is disposed.
/// xUnit initializes / disposes assembly fixtures one at a time, but the lock keeps this correct even if that ever changes.
/// </summary>
internal static class TestDatabase
{
    private static readonly SemaphoreSlim _lock = new(1, 1);
    private static bool _seeded;
    private static int _hosts;

    public static async Task AcquireAsync(IServiceProvider services)
    {
        await _lock.WaitAsync();
        try
        {
            _hosts++;
            if (!_seeded)
            {
                using IServiceScope scope = services.CreateScope();
                AppDbContext appDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                AppIdentityDbContext identityDb = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
                ILogger logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(TestDatabase));
                await appDb.Database.EnsureCreatedAsync();
                await identityDb.Database.EnsureCreatedAsync();
                logger.LogDebug("Seeding integration test data (once per test run)...");
                // Remove leftovers from a previous run that never reached cleanup (e.g. debugger stopped),
                // otherwise registering "johndoe" etc. fails with DuplicateUserName (400).
                await SeedData.CleanUpTestData(identityDb, appDb);
                await SeedData.CleanUpGrpcTestData(identityDb, appDb);
                await SeedData.PopulateTestData(identityDb, appDb);
                await SeedData.PopulateGrpcTestData(identityDb, appDb); // testusergrpc, deletemegrpc for the gRPC service tests
                _seeded = true;
            }
        }
        finally
        {
            _lock.Release();
        }
    }
    public static async Task ReleaseAsync(IServiceProvider services)
    {
        await _lock.WaitAsync();
        try
        {
            if (--_hosts <= 0 && _seeded)
            {
                using IServiceScope scope = services.CreateScope();
                AppDbContext appDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                AppIdentityDbContext identityDb = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
                await SeedData.CleanUpTestData(identityDb, appDb);
                await SeedData.CleanUpGrpcTestData(identityDb, appDb);
                _seeded = false;
            }
        }
        finally
        {
            _lock.Release();
        }
    }
}
