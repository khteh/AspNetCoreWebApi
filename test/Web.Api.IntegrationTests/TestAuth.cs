using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;
using static System.Net.Mime.MediaTypeNames;
using static Web.Api.Identity.Auth.Auth;
namespace Web.Api.IntegrationTests;

/// <summary>
/// Obtains access tokens for endpoints protected by [Authorize(Policy = "ApiUser")].
/// The shared seeded users (testuser, testusergrpc) are read-only, so logging in as them is safe from any test.
/// </summary>
internal static class TestAuth
{
    public const string SeededPassword = "P@$$w0rd"; // password of every seeded user
    public const string RestUser = "testuser";
    public const string GrpcUser = "testusergrpc";
    public const string AdminUser = "adminuser"; // Identity role "Admin"
    public const string AdminId = "A1B2C3D4-E5F6-4A7B-8C9D-0E1F2A3B4C5E";
    public const string TestUserId = "41532945-599e-4910-9599-0e7402017fbe"; // testuser

    public static async Task<string> LogInAsync(HttpClient client, string userName = RestUser, string password = SeededPassword)
    {
        HttpResponseMessage response = await client.PostAsync("/api/auth/login",
            new StringContent(JsonSerializer.Serialize(new Models.Request.LogInRequest(userName, password)), Encoding.UTF8, Application.Json),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        JsonNode result = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (string)result["accessToken"]["token"];
    }
    /// <summary>
    /// Sets the Bearer token on this client. Only use it on a per-test client (CustomWebApplicationFactory.CreateHttpsClient()),
    /// never on a client shared between tests.
    /// </summary>
    public static void UseBearer(this HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    public static async Task AuthorizeAsync(this HttpClient client, string userName = RestUser, string password = SeededPassword) =>
        client.UseBearer(await LogInAsync(client, userName, password));

    public static Grpc.Core.Metadata BearerMetadata(string accessToken) => new() { { "Authorization", $"Bearer {accessToken}" } };
    public static async Task<Grpc.Core.Metadata> GrpcAuthHeadersAsync(AuthClient authClient, string userName = GrpcUser, string password = SeededPassword)
    {
        Identity.Auth.LogInResponse response = await authClient.LogInAsync(new Identity.Auth.LogInRequest() { UserName = userName, Password = password },
            null, null, TestContext.Current.CancellationToken);
        Assert.True(response.Response.Success, $"Log in as {userName} failed");
        return BearerMetadata(response.AccessToken.Token);
    }
}
