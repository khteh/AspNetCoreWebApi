using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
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
[assembly: AssemblyFixture(typeof(MCPApplicationFactory<Program>))]
namespace Web.Api.IntegrationTests;

public class MCPApplicationFactory<TStartup> : CustomWebApplicationFactory<TStartup> where TStartup : class
{
    public async Task<McpClient> CreateMcpClient()
    {
        HttpClient httpClient = CreateHttpsClient();
        await using HttpClientTransport transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(httpClient.BaseAddress!, "/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
            },
            httpClient);
        await using McpClient client = await McpClient.CreateAsync(
            transport,
            cancellationToken: TestContext.Current.CancellationToken);
        return client;
    }
}