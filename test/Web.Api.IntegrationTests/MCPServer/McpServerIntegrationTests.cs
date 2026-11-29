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
    public async Task EchoTool_RoundTripsThroughStreamableHttpShouldSucceedTest()
    {
        McpClient client = await _factory.CreateMcpClient();
        CallToolResult result = await client.CallToolAsync(
            "echo",
            new Dictionary<string, object?> { ["message"] = "Hello MCP" },
            cancellationToken: TestContext.Current.CancellationToken);
        TextContentBlock text = Assert.Single(result.Content.OfType<TextContentBlock>());
        Assert.Equal("Echo: Hello MCP", text.Text);
    }
    [Fact(Skip = "https://github.com/modelcontextprotocol/csharp-sdk/pull/1834/changes#r4730794403")]
    public async Task GreetTool_StreamableHttpShouldSucceedTest()
    {
        McpClient client = await _factory.CreateMcpClient();
        CallToolResult result = await client.CallToolAsync(
            "greet",
            new Dictionary<string, object?> { ["message"] = "MCP Server" },
            cancellationToken: TestContext.Current.CancellationToken);
        TextContentBlock text = Assert.Single(result.Content.OfType<TextContentBlock>());
        Assert.Equal("Hello, MCP Server", text.Text);
    }
    [Fact(Skip = "https://github.com/modelcontextprotocol/csharp-sdk/pull/1834/changes#r4730794403")]
    public async Task AddNumbersTool_StreamableHttpShouldSucceedTest()
    {
        McpClient client = await _factory.CreateMcpClient();
        decimal a = 123.456M;
        decimal b = 789.012M;
        CallToolResult result = await client.CallToolAsync(
            "addnumbers",
            new Dictionary<string, object?>
            {
                ["a"] = a,
                ["b"] = b,
            },
            cancellationToken: TestContext.Current.CancellationToken);
        //decimal result = Assert.Single(result.Content.OfType<decimal>());
        //Assert.Equal(a + b, result);
    }
#if false
Create an IArithmetic and concrete class in Web.Api.Core project referenced by both Web.Api
    [Fact(Skip = "https://github.com/modelcontextprotocol/csharp-sdk/pull/1834/changes#r4730794403")]
    public async Task FibonacciTool_StreamableHttpShouldSucceedTest()
    {
        McpClient client = await _factory.CreateMcpClient();
        CallToolResult result = await client.CallToolAsync(
            "fibonacci",
            new Dictionary<string, object?>
            {
                ["n"] = 26
            },
            cancellationToken: TestContext.Current.CancellationToken);
        TextContentBlock text = Assert.Single(result.Content.OfType<TextContentBlock>());
        Assert.Equal("Hello, MCP Server", text.Text);
    }
#endif
}