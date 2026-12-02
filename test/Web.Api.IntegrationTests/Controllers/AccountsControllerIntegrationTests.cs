using Microsoft.Net.Http.Headers;
using System;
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
namespace Web.Api.IntegrationTests.Controllers;

public class AccountsControllerIntegrationTests
{
    private readonly HttpClient _client;
    private readonly ITestOutputHelper _output;
    private readonly CustomWebApplicationFactory<Program> _factory;
    public AccountsControllerIntegrationTests(ITestOutputHelper output, CustomWebApplicationFactory<Program> factory) => (_output, _factory, _client) = (output, factory, factory.CreateHttpsClient());
    private Task<HttpResponseMessage> PostJsonAsync<T>(string url, T body) =>
        _client.PostAsync(url, new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
    private async Task<string> RegisterAsync(string userName, string email, string password)
    {
        var httpResponse = await PostJsonAsync("/api/accounts/register", new Models.Request.RegisterUserRequest("First", "Last", email, userName, password));
        Assert.Equal(HttpStatusCode.Created, httpResponse.StatusCode);
        string id = (string)JsonNode.Parse(await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["id"];
        Assert.False(string.IsNullOrEmpty(id));
        return id;
    }
    [Fact]
    public async Task RegisterUserWithValidAccountDetails_ShouldSucceed()
    {
        var httpResponse = await _client.PostAsync("/api/accounts/register", new StringContent(JsonSerializer.Serialize(new Models.Request.RegisterUserRequest("John", "Doe", "jdoe@gmail.com", "johndoe", "Pa$$word1")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.True((bool)result["success"]);
        Assert.Empty(result["errors"]!.AsArray());
        Assert.False(string.IsNullOrEmpty((string)result["id"]));
    }
    [Fact]
    public async Task DeleteUserWithValidAccountDetails_ShouldSucceed()
    {
        await _client.AuthorizeAsync("deleteme"); // own account (owner or admin)
        var httpResponse = await _client.DeleteAsync("/api/accounts/deleteme", TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.True((bool)result["success"]);
    }
    [Fact]
    public async Task RegisterUserWithInvalidAccountDetailsAndFailsFluentValidation_ShouldFail()
    {
        var httpResponse = await _client.PostAsync("/api/accounts/register", new StringContent(JsonSerializer.Serialize(new Models.Request.RegisterUserRequest("John", "Doe", "me@email.com", string.Empty, "Pa$$word")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.False((bool)result["success"]);
        Assert.NotNull(result["errors"]);
        Assert.Single(result["errors"].AsArray());
        foreach (JsonNode error in result["errors"].AsArray())
        {
            // HttpStatusCode.BadRequest.ToString(), "Invalid request input!"
            Assert.False(string.IsNullOrEmpty((string)error["code"]));
            Assert.Equal(HttpStatusCode.BadRequest.ToString(), (string)error["code"]);
            Assert.False(string.IsNullOrEmpty((string)error["description"]));
            Assert.Equal("Invalid request input!", (string)error["description"]);
        }
    }
    [Fact]
    public async Task RegisterUserWithInvalidEmailAndFailsFluentValidation_ShouldFail()
    {
        var httpResponse = await _client.PostAsync("/api/accounts/register", new StringContent(JsonSerializer.Serialize(new Models.Request.RegisterUserRequest("John", "Doe", "email.com", string.Empty, "Pa$$word")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.False((bool)result["success"]);
        Assert.NotNull(result["errors"]);
        Assert.Single(result["errors"].AsArray());
        foreach (JsonNode error in result["errors"].AsArray())
        {
            // HttpStatusCode.BadRequest.ToString(), "Invalid request input!"
            Assert.False(string.IsNullOrEmpty((string)error["code"]));
            Assert.Equal(HttpStatusCode.BadRequest.ToString(), (string)error["code"]);
            Assert.False(string.IsNullOrEmpty((string)error["description"]));
            Assert.Equal("Invalid request input!", (string)error["description"]);
        }
    }
    [Fact]
    public async Task DeleteUserWithInvalidAccountDetails_ShouldFail()
    {
        await _client.AuthorizeAsync(TestAuth.AdminUser); // only an admin gets past the owner check to "Invalid user!"
        var httpResponse = await _client.DeleteAsync("/api/accounts/DeleteMeNot", TestContext.Current.CancellationToken); // UserManager is NOT case sensitive!
        Assert.Equal(HttpStatusCode.BadRequest, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        Assert.Contains("Invalid user!", stringResponse);
    }
    [Fact]
    public async Task FindUserById_ShouldSucceed()
    {
        await _client.AuthorizeAsync(); // ApiUser policy
        string ifModifiedSince = DateTimeOffset.UtcNow.ToString("R", CultureInfo.InvariantCulture);
        // Per-request header: never mutate DefaultRequestHeaders, it would stick to every later request from this client.
        HttpRequestMessage ConditionalGet()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/accounts/id/41532945-599e-4910-9599-0e7402017fbe"); // UserManager is NOT case sensitive!
            request.Headers.TryAddWithoutValidation(HeaderNames.IfModifiedSince, ifModifiedSince);
            return request;
        }
        var httpResponse = await _client.SendAsync(ConditionalGet(), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.True((bool)result["success"]);
        string id = (string)result["id"];
        Assert.False(string.IsNullOrEmpty(id));
        Assert.Equal("41532945-599e-4910-9599-0e7402017fbe", id);
        httpResponse = await _client.SendAsync(ConditionalGet(), TestContext.Current.CancellationToken);
        /*
         * FindById now requires the ApiUser policy, so the request carries an Authorization header and OutputCachePolicy
         * neither stores nor serves it from the output cache (a cached copy would bypass authorization and could leak one user's view to another).
         * So the second request is answered fresh with 200 OK instead of 304 Not Modified.
         */
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        Assert.Equal("41532945-599e-4910-9599-0e7402017fbe", (string)JsonNode.Parse(stringResponse)["id"]);
    }
    [Fact]
    public async Task FindUserByUsername_ShouldSucceed()
    {
        await _client.AuthorizeAsync(); // ApiUser policy
        var httpResponse = await _client.GetAsync("/api/accounts/username/testuser", TestContext.Current.CancellationToken); // UserManager is NOT case sensitive!
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.True((bool)result["success"]);
        string id = (string)result["id"];
        Assert.False(string.IsNullOrEmpty(id));
        Assert.Equal("41532945-599e-4910-9599-0e7402017fbe", id);
    }
    [Fact]
    public async Task FindUserByEmail_ShouldSucceed()
    {
        await _client.AuthorizeAsync(); // ApiUser policy
        //var httpResponse = await _client.GetAsync(WebUtility.UrlEncode("/api/accounts/email/testuser@email.com")); // UserManager is NOT case sensitive!
        var httpResponse = await _client.GetAsync("/api/accounts/email/testuser@email.com", TestContext.Current.CancellationToken); // UserManager is NOT case sensitive!
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        string stringResponse = await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(stringResponse));
        JsonNode result = JsonNode.Parse(stringResponse);
        Assert.True((bool)result["success"]);
        string id = (string)result["id"];
        Assert.False(string.IsNullOrEmpty(id));
        Assert.Equal("41532945-599e-4910-9599-0e7402017fbe", id);
    }
    [Fact]
    public async Task ChangePasswordWithValidAccountDetails_ShouldSucceed()
    {
        // Create User
        var httpResponse = await _client.PostAsync("/api/accounts/register", new StringContent(JsonSerializer.Serialize(new Models.Request.RegisterUserRequest("FirstName", "LastName", "user@gmail.com", "user1", "Pa$$word1")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, httpResponse.StatusCode);
        JsonNode result = JsonNode.Parse(await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.True((bool)result["success"]);
        string id = (string)result["id"];
        Assert.False(string.IsNullOrEmpty(id));

        // Login
        Models.Request.LogInRequest loginRequest = new Models.Request.LogInRequest("user1", "Pa$$word1");
        var loginResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        loginResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        string strLoginResponse = await loginResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (!loginResponse.IsSuccessStatusCode)
            _output.WriteLine($"{nameof(ChangePasswordWithValidAccountDetails_ShouldSucceed)} failed with error message:  {strLoginResponse}");
        string strLoginSuccessResponse = await loginResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strLoginSuccessResponse));
        Models.Response.LogInResponse loginResult = Serialization.JsonSerializer.DeSerializeObject<Models.Response.LogInResponse>(strLoginSuccessResponse);
        Assert.NotNull(loginResult);
        Assert.True(loginResult.Success);
        Assert.Empty(loginResult.Errors);
        Assert.NotNull(loginResult.AccessToken);
        Assert.NotNull(loginResult.AccessToken.Token);
        Assert.Equal(600, (int)loginResult.AccessToken.ExpiresIn);
        Assert.NotNull(loginResult.RefreshToken);

        // Change Password: ApiUser policy, as the user whose password is changed
        _client.UseBearer(loginResult.AccessToken.Token);
        var pwdResponse = await _client.PostAsync("/api/accounts/changepassword", new StringContent(JsonSerializer.Serialize(new Models.Request.ChangePasswordRequest(id, "Pa$$word1", "Pa$$word2")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        pwdResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, pwdResponse.StatusCode);
        string strPwdResponse = await pwdResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strPwdResponse));
        Models.Response.ChangePasswordResponse pwdResponse1 = Serialization.JsonSerializer.DeSerializeObject<Models.Response.ChangePasswordResponse>(strPwdResponse);
        Assert.True(pwdResponse1.Success);
        Assert.Empty(pwdResponse1.Errors);

        // Should fail login with previous password
        var loginFailResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, loginFailResponse.StatusCode);
        string strLoginFailResponse = await loginFailResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strLoginFailResponse));
        Models.Response.LogInResponse response = Serialization.JsonSerializer.DeSerializeObject<Models.Response.LogInResponse>(strLoginFailResponse);
        Assert.NotNull(response);
        Assert.NotNull(response.Errors);
        Assert.NotEmpty(response.Errors);
        Assert.Contains(HttpStatusCode.Unauthorized.ToString(), response.Errors.First().Code);
        Assert.Contains("Invalid username", response.Errors.First().Description);

        // Login
        var loginSuccessResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(loginRequest with { Password = "Pa$$word2" }), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        loginSuccessResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, loginSuccessResponse.StatusCode);
        string strLoginSuccessResponse1 = await loginSuccessResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strLoginSuccessResponse1));
        JsonNode loginResult1 = JsonNode.Parse(strLoginSuccessResponse1);
        Assert.NotNull(loginResult1["accessToken"]);
        Assert.False(string.IsNullOrEmpty((string)loginResult1["accessToken"]["token"]));
        Assert.Equal(600, (int)loginResult1["accessToken"]["expiresIn"]);
        Assert.False(string.IsNullOrEmpty((string)loginResult1["refreshToken"]));
    }
    [Fact]
    public async Task ResetPasswordWithValidAccountDetails_ShouldSucceed()
    {
        // Create User
        var httpResponse = await _client.PostAsync("/api/accounts/register", new StringContent(JsonSerializer.Serialize(new Models.Request.RegisterUserRequest("FirstName", "LastName", "user1@gmail.com", "user2", "Pa$$word1")), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        httpResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, httpResponse.StatusCode);
        JsonNode result = JsonNode.Parse(await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.True((bool)result["success"]);
        string id = (string)result["id"];
        Assert.False(string.IsNullOrEmpty(id));

        // Login
        Models.Request.LogInRequest loginRequest = new Models.Request.LogInRequest("user2", "Pa$$word1");
        var loginResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        loginResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        string strLoginSuccessResponse = await loginResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strLoginSuccessResponse));
        Models.Response.LogInResponse loginResult = Serialization.JsonSerializer.DeSerializeObject<Models.Response.LogInResponse>(strLoginSuccessResponse);
        Assert.NotNull(loginResult);
        Assert.True(loginResult.Success);
        Assert.Empty(loginResult.Errors);
        Assert.NotNull(loginResult.AccessToken);
        Assert.Equal(600, (int)loginResult.AccessToken.ExpiresIn);
        Assert.False(string.IsNullOrEmpty(loginResult.AccessToken.Token));
        Assert.False(string.IsNullOrEmpty(loginResult.RefreshToken));

        // Reset Password by id: admins only (no old password, no code)
        await _client.AuthorizeAsync(TestAuth.AdminUser);
        var pwdResponse = await _client.PostAsync("/api/accounts/resetpassword", new StringContent(JsonSerializer.Serialize(new Models.Request.ResetPasswordRequest(id, string.Empty, "Pa$$word2", string.Empty)), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        pwdResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, pwdResponse.StatusCode);
        string strPwdResponse = await pwdResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strPwdResponse));
        Models.Response.ResetPasswordResponse pwdResponse1 = Serialization.JsonSerializer.DeSerializeObject<Models.Response.ResetPasswordResponse>(strPwdResponse);
        Assert.True(pwdResponse1.Success);
        Assert.Equal(HttpStatusCode.OK, pwdResponse.StatusCode);
        Assert.Empty(pwdResponse1.Errors);

        // Should fail login with previous password
        var loginFailResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, loginFailResponse.StatusCode);
        string strLoginFailResponse = await loginFailResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strLoginFailResponse));
        Models.Response.LogInResponse response = Serialization.JsonSerializer.DeSerializeObject<Models.Response.LogInResponse>(strLoginFailResponse);
        Assert.NotNull(response);
        Assert.NotNull(response.Errors);
        Assert.NotEmpty(response.Errors);
        Assert.Contains(HttpStatusCode.Unauthorized.ToString(), response.Errors.First().Code);
        Assert.Contains("Invalid username", response.Errors.First().Description);

        // Login
        var loginSuccessResponse = await _client.PostAsync("/api/auth/login", new StringContent(JsonSerializer.Serialize(loginRequest with { Password = "Pa$$word2" }), Encoding.UTF8, Application.Json), TestContext.Current.CancellationToken);
        loginSuccessResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, loginSuccessResponse.StatusCode);
        string strLoginSuccessResponse1 = await loginSuccessResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(strLoginSuccessResponse1));
        JsonNode loginResult1 = JsonNode.Parse(strLoginSuccessResponse1);
        Assert.NotNull(loginResult1["accessToken"]);
        Assert.False(string.IsNullOrEmpty((string)loginResult1["accessToken"]["token"]));
        Assert.Equal(600, (int)loginResult1["accessToken"]["expiresIn"]);
        Assert.False(string.IsNullOrEmpty((string)loginResult1["refreshToken"]));
    }
    [Theory]
    [InlineData("GET", "/api/accounts/id/41532945-599e-4910-9599-0e7402017fbe")]
    [InlineData("GET", "/api/accounts/username/testuser")]
    [InlineData("GET", "/api/accounts/email/testuser@email.com")]
    [InlineData("GET", "/api/accounts/lock/41532945-599e-4910-9599-0e7402017fbe")]
    [InlineData("GET", "/api/accounts/unlock/41532945-599e-4910-9599-0e7402017fbe")]
    [InlineData("DELETE", "/api/accounts/testuser")]
    [InlineData("POST", "/api/accounts/changepassword")]
    public async Task ProtectedEndpointsRejectAnonymousRequests(string method, string url)
    {
        // No Authorization header: the ApiUser policy must reject the request before it reaches the controller,
        // so the shared testuser is never locked, deleted or modified by this test.
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
            request.Content = new StringContent("{}", Encoding.UTF8, Application.Json);
        var httpResponse = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, httpResponse.StatusCode);
    }
    [Theory]
    [InlineData("GET", "/api/accounts/id/" + TestAuth.AdminId)]
    [InlineData("GET", "/api/accounts/username/adminuser")]
    [InlineData("GET", "/api/accounts/email/admin@email.com")]
    [InlineData("GET", "/api/accounts/id/00000000-0000-0000-0000-000000000001")] // unknown account: same 403, no enumeration
    [InlineData("DELETE", "/api/accounts/adminuser")]
    [InlineData("GET", "/api/accounts/lock/" + TestAuth.AdminId)]
    [InlineData("GET", "/api/accounts/unlock/" + TestAuth.AdminId)]
    public async Task NonAdminCantAccessOtherAccounts(string method, string url)
    {
        await _client.AuthorizeAsync(); // testuser: signed in, not an admin, not the owner
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        var httpResponse = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, httpResponse.StatusCode);
    }
    [Fact]
    public async Task CantChangeAnotherUsersPassword()
    {
        await _client.AuthorizeAsync(TestAuth.AdminUser); // even an admin: change password is own account only
        var httpResponse = await PostJsonAsync("/api/accounts/changepassword", new Models.Request.ChangePasswordRequest(TestAuth.TestUserId, TestAuth.SeededPassword, "Should-Not-Change1"));
        Assert.Equal(HttpStatusCode.Forbidden, httpResponse.StatusCode);
    }
    [Fact]
    public async Task ResetPasswordByIdRequiresAdmin()
    {
        var body = new Models.Request.ResetPasswordRequest(TestAuth.TestUserId, null, "Should-Not-Change1", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostJsonAsync("/api/accounts/resetpassword", body)).StatusCode); // anonymous
        await _client.AuthorizeAsync(); // testuser, resetting its own account by id: still not an admin
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync("/api/accounts/resetpassword", body)).StatusCode);
    }
    [Fact]
    public async Task AdminCanFindAnyUser()
    {
        await _client.AuthorizeAsync(TestAuth.AdminUser);
        var httpResponse = await _client.GetAsync("/api/accounts/username/testuser", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        Assert.Equal(TestAuth.TestUserId, (string)JsonNode.Parse(await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["id"]);
    }
    [Fact]
    public async Task AdminCanLockAndUnlockUser()
    {
        string id = await RegisterAsync("lockuser", "lockuser@email.com", "Pa$$word1");
        await _client.AuthorizeAsync(TestAuth.AdminUser);
        var lockResponse = await _client.GetAsync($"/api/accounts/lock/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, lockResponse.StatusCode);
        var unlockResponse = await _client.GetAsync($"/api/accounts/unlock/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, unlockResponse.StatusCode);
    }
    [Fact]
    public async Task EmailConfirmationAndForgotPasswordFlowIsAnonymousAndNeverReturnsCodes()
    {
        const string email = "emailflowuser@email.com";
        string id = await RegisterAsync("emailflowuser", email, "Pa$$word1");

        // 1. Request the confirmation email (anonymous). The response must not contain the code.
        var confirmationResponse = await PostJsonAsync("/api/accounts/registrationconfirmation", new Models.Request.EmailRequest(email));
        Assert.Equal(HttpStatusCode.OK, confirmationResponse.StatusCode);
        string confirmationBody = await confirmationResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        MockEmail.Message confirmationEmail = _factory.Emails.Latest(email, Core.Helpers.AccountEmails.ConfirmEmailSubject);
        Assert.NotNull(confirmationEmail);
        string confirmationCode = MockEmail.Field(confirmationEmail, "Code");
        Assert.False(string.IsNullOrEmpty(confirmationCode));
        Assert.Equal(id, MockEmail.Field(confirmationEmail, "Id"), ignoreCase: true);
        Assert.DoesNotContain(confirmationCode, confirmationBody);

        // 2. Confirm with the emailed code (anonymous).
        var confirmResponse = await PostJsonAsync("/api/accounts/confirmemail", new Models.Request.ConfirmEmailRequest(id, confirmationCode));
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        Assert.True((bool)JsonNode.Parse(await confirmResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["success"]);

        // 3. Forgot password (anonymous): the reset code is emailed, not returned.
        var forgotResponse = await PostJsonAsync("/api/accounts/forgotpassword", new Models.Request.EmailRequest(email));
        Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);
        string forgotBody = await forgotResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string resetCode = MockEmail.Field(_factory.Emails.Latest(email, Core.Helpers.AccountEmails.ResetPasswordSubject), "Code");
        Assert.False(string.IsNullOrEmpty(resetCode));
        Assert.DoesNotContain(resetCode, forgotBody);

        // 4. Reset with email + code (anonymous), then log in with the new password.
        var resetResponse = await PostJsonAsync("/api/accounts/resetpassword", new Models.Request.ResetPasswordRequest(null, email, "Pa$$word2", resetCode));
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);
        var loginResponse = await PostJsonAsync("/api/auth/login", new Models.Request.LogInRequest("emailflowuser", "Pa$$word2"));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }
    [Fact]
    public async Task ForgotPasswordForUnknownEmailGivesTheSameAnswerAndSendsNothing()
    {
        const string email = "nobody-registered@email.com";
        var httpResponse = await PostJsonAsync("/api/accounts/forgotpassword", new Models.Request.EmailRequest(email));
        Assert.Equal(HttpStatusCode.OK, httpResponse.StatusCode);
        Assert.True((bool)JsonNode.Parse(await httpResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["success"]);
        Assert.Null(_factory.Emails.Latest(email, Core.Helpers.AccountEmails.ResetPasswordSubject));
    }
    [Fact]
    public async Task ResetPasswordWithWrongCodeFailsWithoutRevealingTheAccount()
    {
        var known = await PostJsonAsync("/api/accounts/resetpassword", new Models.Request.ResetPasswordRequest(null, "testuser@email.com", "Should-Not-Change1", "d3JvbmctY29kZQ"));
        var unknown = await PostJsonAsync("/api/accounts/resetpassword", new Models.Request.ResetPasswordRequest(null, "nobody-registered@email.com", "Should-Not-Change1", "d3JvbmctY29kZQ"));
        Assert.Equal(HttpStatusCode.BadRequest, known.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(await known.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), await unknown.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}