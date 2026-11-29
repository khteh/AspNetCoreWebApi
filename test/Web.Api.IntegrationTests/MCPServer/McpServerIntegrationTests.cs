using Microsoft.Net.Http.Headers;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;
using static System.Net.Mime.MediaTypeNames;
namespace Web.Api.IntegrationTests.MCPServer;

public class MCPServerIntegrationTests
{
    private readonly ITestOutputHelper _output;
    private readonly MCPApplicationFactory<Program> _factory;
    public MCPServerIntegrationTests(ITestOutputHelper output, MCPApplicationFactory<Program> factory) => (_output, _factory) = (output, factory);
    [Fact(Skip = "https://github.com/modelcontextprotocol/csharp-sdk/pull/1834/changes#r4730794403")]
    public async Task EchoTool_RoundTripsThroughStreamableHttp()
    {
        McpClient client = await _factory.CreateMcpClient();
        var result = await client.CallToolAsync(
            "echo",
            new Dictionary<string, object?> { ["message"] = "Hello MCP" },
            cancellationToken: TestContext.Current.CancellationToken);
        var text = Assert.Single(result.Content.OfType<TextContentBlock>());
        Assert.Equal("Echo: Hello MCP", text.Text);
    }
}