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
[assembly: AssemblyFixture(typeof(GRPCApplicationFactory<Program>))]
namespace Web.Api.IntegrationTests;

public class GRPCApplicationFactory<TStartup> : CustomWebApplicationFactory<TStartup> where TStartup : class
{
    private GrpcConfig _grpcConfig;
    private GrpcChannel _grpcChannel;
    public GrpcChannel GrpcChannel { get => _grpcChannel; }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices((context, services) =>
        {
            _grpcConfig = context.Configuration.GetSection(nameof(GrpcConfig)).Get<GrpcConfig>();
        });
    }
    public async override ValueTask InitializeAsync()
    {
        // If you need explicit certificate validation handling in tests:
        var handler = new HttpClientHandler()
        {
            AllowAutoRedirect = true, // Example customization
            UseDefaultCredentials = true,
            UseCookies = false, // Another example customization
            CheckCertificateRevocationList = false,
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        var handler1 = new HttpClientHandler()
        {
            AllowAutoRedirect = true, // Example customization
            UseDefaultCredentials = true,
            UseCookies = false, // Another example customization
            CheckCertificateRevocationList = false,
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                // Logic to accept your self-signed certificate
                return errors == SslPolicyErrors.None || cert.Subject.Contains("AspNetCoreWebApi");
            }
        };
        var handler2 = Server.CreateHandler();
        Server.BaseAddress = new Uri(_grpcConfig.Endpoint);
        _grpcChannel = GrpcChannel.ForAddress(Server.BaseAddress, new GrpcChannelOptions
        {
            HttpVersion = HttpVersion.Version30,
            LoggerFactory = new LoggerFactory(),
            //HttpHandler = new Http3Handler(Server.CreateHandler())
            HttpHandler = new Http3Handler(handler2)
            //HttpHandler = handler
            //HttpHandler = Server.CreateHandler()
        });
    }
}