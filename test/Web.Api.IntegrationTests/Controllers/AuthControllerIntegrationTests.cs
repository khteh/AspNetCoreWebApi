using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;
using static System.Net.Mime.MediaTypeNames;
namespace Web.Api.IntegrationTests.Controllers;

public class AuthControllerIntegrationTests
{
    private readonly HttpClient _client;
    private readonly ITestOutputHelper _output;
    public AuthControllerIntegrationTests(CustomWebApplicationFactory<Program> factory, ITestOutputHelper output) => (_output, _client) = (output, factory.CreateHttpsClient());

    [Fact]
    public async Task LoginWithValidCredentials_ShouldSucceed()
    {
        var httpResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(new Models.Request.LogInRequest("testuser", "P@$$w0rd")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.NotNull(result["accessToken"]);
        Assert.False(string.IsNullOrEmpty((string)result["accessToken"]["token"]));
        Assert.Equal(600, (int)result["accessToken"]["expiresIn"]);
        Assert.False(string.IsNullOrEmpty((string)result["refreshToken"]));
    }
    [Fact]
    public async Task LoginWithInvalidCredentials_ShouldFail()
    {
        var httpResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(new Models.Request.LogInRequest("unknown", "Rhcp1234")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        Assert.Contains("Invalid username or password!", stringResponse);
    }
    [Fact]
    public async Task ExchangeValidRefreshToken_ShouldSucceed()
    {
        var httpResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(new Models.Request.LogInRequest("testuser", "P@$$w0rd")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.NotNull(result["accessToken"]);
        Assert.False(string.IsNullOrEmpty((string)result["accessToken"]["token"]));
        Assert.Equal(600, (int)result["accessToken"]["expiresIn"]);
        Assert.False(string.IsNullOrEmpty((string)result["refreshToken"]));
        string token = (string)result["accessToken"]["token"];
        string refreshToken = (string)result["refreshToken"];
        var refreshTokenResponse = await _client.PostAsync("/api/auth/refreshtoken", new StringContent(JsonSerializer.Serialize(new Models.Request.ExchangeRefreshTokenRequest(token, refreshToken)), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        refreshTokenResponse.EnsureSuccessStatusCode();
        string strRefreshTokenResponse = await refreshTokenResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strRefreshTokenResponse));
        Models.Response.ExchangeRefreshTokenResponse response = Serialization.JsonSerializer.DeSerializeObject<Models.Response.ExchangeRefreshTokenResponse>(strRefreshTokenResponse);
        Assert.NotNull(response);
        Assert.NotNull(response.AccessToken);
        Assert.NotNull(response.AccessToken.Token);
        Assert.False(string.IsNullOrEmpty(response.RefreshToken));
        Assert.Equal(600, (int)response.AccessToken.ExpiresIn);
        Assert.Empty(response.Errors);
    }
    [Fact]
    public async Task ExchangeInvalidRefreshToken_ShouldFail()
    {
        var httpResponse = await _client.PostAsync("/api/auth/refreshtoken", new StringContent(JsonSerializer.Serialize(new Models.Request.ExchangeRefreshTokenRequest("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJtbWFjbmVpbCIsImp0aSI6IjA0YjA0N2E4LTViMjMtNDgwNi04M2IyLTg3ODVhYmViM2ZjNyIsImlhdCI6MTUzOTUzNzA4Mywicm9sIjoiYXBpX2FjY2VzcyIsImlkIjoiNDE1MzI5NDUtNTk5ZS00OTEwLTk1OTktMGU3NDAyMDE3ZmJlIiwibmJmIjoxNTM5NTM3MDgyLCJleHAiOjE1Mzk1NDQyODIsImlzcyI6IndlYkFwaSIsImF1ZCI6Imh0dHA6Ly9sb2NhbGhvc3Q6NTAwMC8ifQ.xzDQOKzPZarve68Np8Iu8sh2oqoCpHSmp8fMdYRHC_k", "unknown")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, httpResponse.StatusCode);
        string strResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strResponse));
        Models.Response.ExchangeRefreshTokenResponse response = Serialization.JsonSerializer.DeSerializeObject<Models.Response.ExchangeRefreshTokenResponse>(strResponse);
        Assert.NotNull(response);
        Assert.Null(response.AccessToken);
        Assert.True(string.IsNullOrEmpty(response.RefreshToken));
        Assert.NotNull(response.Errors);
        Assert.NotEmpty(response.Errors);
        Assert.Equal(HttpStatusCode.BadRequest.ToString(), response.Errors.First().Code);
        Assert.Equal("Invalid credential!", response.Errors.First().Description);
    }
    private async Task<(string AccessToken, string RefreshToken)> LogIn(string userName)
    {
        var httpResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(new Models.Request.LogInRequest(userName, "P@$$w0rd")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        JsonNode result = JsonNode.Parse(await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return ((string)result["accessToken"]["token"], (string)result["refreshToken"]);
    }
    private async Task<(HttpStatusCode Status, Models.Response.ExchangeRefreshTokenResponse Response)> Refresh(string accessToken, string refreshToken)
    {
        var httpResponse = await _client.PostAsync("/api/auth/refreshtoken", new StringContent(JsonSerializer.Serialize(new Models.Request.ExchangeRefreshTokenRequest(accessToken, refreshToken)), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        string body = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (httpResponse.StatusCode, Serialization.JsonSerializer.DeSerializeObject<Models.Response.ExchangeRefreshTokenResponse>(body));
    }
    [Fact]
    public async Task RefreshTokenIsRotatedAndTheNewOneCanBeExchanged()
    {
        (string accessToken, string refreshToken0) = await LogIn("testuser");

        (HttpStatusCode status1, Models.Response.ExchangeRefreshTokenResponse response1) = await Refresh(accessToken, refreshToken0);
        Assert.Equal(HttpStatusCode.OK, status1);
        Assert.False(string.IsNullOrEmpty(response1.RefreshToken));
        Assert.NotEqual(refreshToken0, response1.RefreshToken); // a new refresh token is issued on every exchange

        // The returned refresh token must be usable for the next exchange.
        (HttpStatusCode status2, Models.Response.ExchangeRefreshTokenResponse response2) = await Refresh(response1.AccessToken.Token, response1.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, status2);
        Assert.NotNull(response2.AccessToken);
        Assert.False(string.IsNullOrEmpty(response2.RefreshToken));
        Assert.NotEqual(response1.RefreshToken, response2.RefreshToken);
    }
    [Fact]
    public async Task ReusedRefreshTokenIsRejectedAndRevokesAllRefreshTokens()
    {
        (string accessToken, string refreshToken0) = await LogIn("refreshreuseuser");
        (HttpStatusCode status1, Models.Response.ExchangeRefreshTokenResponse response1) = await Refresh(accessToken, refreshToken0);
        Assert.Equal(HttpStatusCode.OK, status1);

        // Replaying the already-exchanged refresh token is rejected...
        (HttpStatusCode status2, Models.Response.ExchangeRefreshTokenResponse response2) = await Refresh(accessToken, refreshToken0);
        Assert.Equal(HttpStatusCode.BadRequest, status2);
        Assert.Null(response2.AccessToken);
        Assert.NotNull(response2.Errors);
        Assert.Equal("Invalid refresh token!", response2.Errors.First().Description);

        // ...and revokes every refresh token of the user, including the newest one.
        (HttpStatusCode status3, _) = await Refresh(response1.AccessToken.Token, response1.RefreshToken);
        Assert.Equal(HttpStatusCode.BadRequest, status3);
    }
}