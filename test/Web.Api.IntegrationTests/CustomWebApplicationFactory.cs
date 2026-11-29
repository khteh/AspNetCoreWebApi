using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Threading;
using System.Threading.Tasks;
using Web.Api.Core.Configuration;
using Web.Api.Infrastructure.Data;
using Web.Api.Infrastructure.Identity;
using Web.Api.IntegrationTests;
using Web.Api.IntegrationTests.Services;
using Xunit;
using static System.Console;
using ILogger = Microsoft.Extensions.Logging.ILogger;
// https://github.com/xunit/xunit/issues/3305
[assembly: AssemblyFixture(typeof(CustomWebApplicationFactory<Program>))]
namespace Web.Api.IntegrationTests;

public class CustomWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup>, IAsyncLifetime where TStartup : class
{
    /// <summary>
    /// A new client on the shared in-memory TestServer: its own DefaultRequestHeaders and cookies, so tests can't leak state into each other.
    /// Always HTTPS: over http:// UseHttpsRedirection (https_port 4433) answers 307, and the redirect drops the Authorization header.
    /// Cheap (no sockets), so create one per test, e.g. in the test class constructor.
    /// </summary>
    public HttpClient CreateHttpsClient()
    {
        HttpClient client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:4433")
        });
        client.DefaultRequestVersion = HttpVersion.Version30;
        /*
         * https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/http3
         * client.DefaultRequestVersion = HttpVersion.Version30; // Configure for HTTP/3
         * client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact; // Ensure HTTP/3 is used
        */
        client.Timeout = TimeSpan.FromSeconds(10);
        return client;
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Route the application's logs to the xunit output
        builder.UseEnvironment("IntegrationTests");
        builder.ConfigureLogging((p) => p.SetMinimumLevel(LogLevel.Debug));
        builder.UseTestServer();
        builder.ConfigureServices((context, services) =>
        {
            // Create a new service provider.
            services.Configure<GrpcConfig>(context.Configuration.GetSection(nameof(GrpcConfig)));
            services.AddScoped<SignInManager<AppUser>>();
            services.AddScoped<ILogger<CustomWebApplicationFactory<TStartup>>>(provider =>
                {
                    ILoggerFactory loggerFactory = provider.GetRequiredService<ILoggerFactory>();
                    return loggerFactory.CreateLogger<CustomWebApplicationFactory<TStartup>>();
                });
            services.AddHttpClient("AspNetCoreWebApi", httpClient =>
            {
                httpClient.BaseAddress = new Uri("https://localhost:4433");
                httpClient.DefaultRequestVersion = HttpVersion.Version30;
                httpClient.Timeout = TimeSpan.FromSeconds(10);
            })
                .ConfigurePrimaryHttpMessageHandler(() =>
                {
                    // Create and configure your custom HttpClientHandler
                    return new HttpClientHandler
                    {
                        AllowAutoRedirect = true, // Example customization
                        UseDefaultCredentials = true,
                        UseCookies = false, // Another example customization
                        CheckCertificateRevocationList = false,
                        //ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                        //ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true
                        ServerCertificateCustomValidationCallback = (sender, cert, chain, errors) =>
                        {
                            WriteLine($"SSL Errors: {errors}");
                            foreach (var status in chain.ChainStatus)
                                WriteLine($"Chain Status: {status.Status} - {status.StatusInformation}");
                            return true; // Temporary for testing
                        }
                    };
                });
        });
    }
    public async virtual ValueTask InitializeAsync()
    {
        // Client = new HttpClient(...) No connection could be made because the target machine actively refused it. (localhost:4433)
        /* https://github.com/dotnet/aspnetcore/issues/61871
         * The HttpClient used with WebApplicationFactory uses an in-memory transport, so no actual network communication happens so I don't think it'll make any difference if you change it.
         */
        using (var scope = Services.CreateScope())
            try
            {
                var scopedServices = scope.ServiceProvider;
                var appDb = scopedServices.GetRequiredService<AppDbContext>();
                var identityDb = scopedServices.GetRequiredService<AppIdentityDbContext>();
                ILogger logger = scopedServices.GetRequiredService<ILogger<CustomWebApplicationFactory<TStartup>>>();
                //ILogger logger = loggerFactory.CreateLogger<CustomWebApplicationFactory<TStartup>>();
                // Ensure the database is created.
                await appDb.Database.EnsureCreatedAsync();
                await identityDb.Database.EnsureCreatedAsync();
                // Seed the database with test data.
                logger.LogDebug($"{nameof(InitializeAsync)} populate test data...");
                // Remove leftovers from a previous run that never reached DisposeAsync (e.g. debugger stopped),
                // otherwise registering "johndoe" etc. fails with DuplicateUserName (400).
                await SeedData.CleanUpTestData(identityDb, appDb);
                await SeedData.CleanUpGrpcTestData(identityDb, appDb);
                await SeedData.PopulateTestData(identityDb, appDb);
                await SeedData.PopulateGrpcTestData(identityDb, appDb); // testusergrpc, deletemegrpc for the gRPC service tests
            }
            catch (Exception ex)
            {
                WriteLine($"{nameof(InitializeAsync)} exception! {ex}");
                throw;
            }
    }
    public async override ValueTask DisposeAsync()
    {
        //var sp = _services.BuildServiceProvider();
        // Create a scope to obtain a reference to the database contexts
        //using (var scope = _sp.CreateScope())
        using (var scope = Services.CreateScope())
        {
            var scopedServices = scope.ServiceProvider;
            var appDb = scopedServices.GetRequiredService<AppDbContext>();
            var identityDb = scopedServices.GetRequiredService<AppIdentityDbContext>();
            await SeedData.CleanUpTestData(identityDb, appDb);
            await SeedData.CleanUpGrpcTestData(identityDb, appDb);
        }
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}