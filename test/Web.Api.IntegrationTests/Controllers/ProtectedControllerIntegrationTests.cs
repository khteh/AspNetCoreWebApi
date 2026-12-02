using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;
using static System.Net.Mime.MediaTypeNames;
namespace Web.Api.IntegrationTests.Controllers;

public class ProtectedControllerIntegrationTests
{
    private readonly HttpClient _client;
    // Own HTTPS client per test: see CustomWebApplicationFactory.CreateHttpsClient.
    public ProtectedControllerIntegrationTests(CustomWebApplicationFactory<Program> factory) => _client = factory.CreateHttpsClient();

    [Fact]
    public async Task AccessProtectedResourceWithoutLogin_ShouldFail()
    {
        var httpResponse = await _client.GetAsync("api/protected/home", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, httpResponse.StatusCode);
    }
    [Fact]
    public async Task AccessProtectedResourceAfterLogin_ShouldSucceed()
    {
        var httpResponse = await _client.PostAsync("/api/auth/login", new StringContent(System.Text.Json.JsonSerializer.Serialize(new Models.Request.LogInRequest("testuser", "P@$$w0rd")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.NotNull(result["accessToken"]);
        Assert.False(string.IsNullOrEmpty((string)result["accessToken"]["token"]));
        Assert.Equal(600, (int)result["accessToken"]["expiresIn"]);
        Assert.False(string.IsNullOrEmpty((string)result["refreshToken"]));

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (string)result["accessToken"]["token"]);
        var httpResponse1 = await _client.GetAsync("api/protected/home", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, httpResponse1.StatusCode);
    }
}