using System;
using Elastic.CommonSchema;
using System.Linq;
using System.Net;
using System.Threading.Channels;
using System.Threading.Tasks;
using Web.Api.Identity.Accounts;
using Web.Api.Identity.Auth;
using Xunit;
using static Web.Api.Identity.Accounts.Accounts;
using static Web.Api.Identity.Auth.Auth;
namespace Web.Api.IntegrationTests.Services;

public class AccountsServiceIntegrationTests
{
    private readonly ITestOutputHelper _output;
    private readonly AccountsClient _accountsClient;
    private readonly AuthClient _authClient;
    private readonly GRPCApplicationFactory<Program> _factory;
    public AccountsServiceIntegrationTests(ITestOutputHelper output, GRPCApplicationFactory<Program> factory)
    {
        _output = output;
        _factory = factory;
        _accountsClient = new AccountsClient(factory.GrpcChannel);
        _authClient = new AuthClient(factory.GrpcChannel);
    }
    [Fact]
    public async Task RegisterUserWithValidAccountDetails_ShouldSucceed()
    {
        // Arrange
        Assert.NotNull(_accountsClient);
        // Act
        UserResponse response = await _accountsClient.RegisterAsync(new RegisterUserRequest()
        {
            FirstName = "John Grpc",
            LastName = "Doe",
            Email = "jdoegrpc@gmail.com",
            UserName = "johndoegrpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);//.ResponseAsync.DefaultTimeout();

        // Assert
        //Assert.AreEqual(deadline, options.Deadline);
        //Assert.AreEqual(cancellationToken, options.CancellationToken);
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));
    }
    [Fact]
    public async Task DeleteUserWithValidAccountDetails_ShouldSucceed()
    {
        Assert.NotNull(_accountsClient);
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient, "deletemegrpc"); // own account (owner or admin)
        UserResponse response = await _accountsClient.DeleteAsync(new StringInputParameter() { Value = "deletemegrpc" }, headers, null, TestContext.Current.CancellationToken);
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));
    }
    [Fact]
    public async Task RegisterUserWithInvalidAccountDetails_ShouldFail()
    {
        Assert.NotNull(_accountsClient);
        // Act
        UserResponse response = await _accountsClient.RegisterAsync(new RegisterUserRequest()
        {
            FirstName = "John Grpc",
            LastName = "Doe",
            Email = string.Empty,
            UserName = string.Empty,
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);//.ResponseAsync.DefaultTimeout();

        // Assert
        //Assert.AreEqual(deadline, options.Deadline);
        //Assert.AreEqual(cancellationToken, options.CancellationToken);
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.False(response.Response.Success);
        Assert.Single(response.Response.Errors);
        Assert.True(string.IsNullOrEmpty(response.Id));
        // RegisterUserUseCase rejects empty/invalid input before Identity runs, same as the REST CantRegisterUserWithInvalidAccountDetails.
        Assert.Equal(HttpStatusCode.BadRequest.ToString(), response.Response.Errors.First().Code);
        Assert.Equal("Invalid request input!", response.Response.Errors.First().Description);
    }
    [Fact]
    public async Task DeleteUserWithInvalidAccountDetails_ShouldFail()
    {
        Assert.NotNull(_accountsClient);
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient, TestAuth.AdminUser); // only an admin gets past the owner check to "Invalid user!"
        UserResponse response = await _accountsClient.DeleteAsync(new StringInputParameter() { Value = "DeleteMeNot" }, headers, null, TestContext.Current.CancellationToken);
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.False(response.Response.Success);
        Assert.Single(response.Response.Errors);
        Assert.True(string.IsNullOrEmpty(response.Id));
        Assert.Equal(HttpStatusCode.BadRequest.ToString(), response.Response.Errors.First().Code);
        Assert.Equal("Invalid user!", response.Response.Errors.First().Description);
    }
    [Theory]
    [InlineData("CE73A87D-0AA6-4191-B65B-6B49F333E316")]
    // Not deletemegrpc (3ABE9D63-...): CanDeleteUserWithValidAccountDetails deletes it, and test order is not guaranteed.
    public async Task FindById_ShouldSucceed(string id)
    {
        Assert.NotNull(_accountsClient);
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient); // ApiUser policy
        FindUserResponse response = await _accountsClient.FindByIdAsync(new StringInputParameter() { Value = id }, headers, null, TestContext.Current.CancellationToken);
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));
        Assert.Equal(Guid.Parse(id), Guid.Parse(response.Id)); // the server returns the canonical lower-case form
    }
    [Fact]
    public async Task FindByUsername_ShouldSucceed()
    {
        Assert.NotNull(_accountsClient);
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient); // ApiUser policy
        FindUserResponse response = await _accountsClient.FindByUserNameAsync(new StringInputParameter() { Value = "testusergrpc" }, headers, null, TestContext.Current.CancellationToken); // UserManager is NOT case sensitive!
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));
        Assert.Equal(Guid.Parse("CE73A87D-0AA6-4191-B65B-6B49F333E316"), Guid.Parse(response.Id));
    }
    [Fact]
    public async Task FindByEmail_ShouldSucceed()
    {
        Assert.NotNull(_accountsClient);
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient); // ApiUser policy
        FindUserResponse response = await _accountsClient.FindByEmailAsync(new StringInputParameter() { Value = "testusergrpc@email.com" }, headers, null, TestContext.Current.CancellationToken); // UserManager is NOT case sensitive!
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));
        Assert.Equal(Guid.Parse("CE73A87D-0AA6-4191-B65B-6B49F333E316"), Guid.Parse(response.Id));
    }
    [Fact]
    public async Task ChangePasswordWithValidAccountDetails_ShouldSucceed()
    {
        Assert.NotNull(_accountsClient);
        Assert.NotNull(_authClient);
        // Create User
        UserResponse response = await _accountsClient.RegisterAsync(new RegisterUserRequest()
        {
            FirstName = "FirstName",
            LastName = "LastName",
            Email = "user1grpc@gmail.com",
            UserName = "user1grpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);//.ResponseAsync.DefaultTimeout();
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));

        // Login
        LogInResponse loginResponse = await _authClient.LogInAsync(new LogInRequest()
        {
            UserName = "user1grpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);
        Assert.NotNull(loginResponse);
        Assert.NotNull(loginResponse.Response);
        Assert.True(loginResponse.Response.Success);
        Assert.Empty(loginResponse.Response.Errors);
        Assert.NotNull(loginResponse.AccessToken);
        Assert.NotNull(loginResponse.AccessToken.Token);
        Assert.False(string.IsNullOrEmpty(loginResponse.RefreshToken));
        Assert.Equal(600, loginResponse.AccessToken.ExpiresIn);

        // Change Password: ApiUser policy, as the user whose password is changed
        Identity.Response pwdResponse = await _accountsClient.ChangePasswordAsync(new ChangePasswordRequest()
        {
            Id = response.Id,
            Password = "P@$$w0rd",
            NewPassword = "P@$$w0rd1",
        }, TestAuth.BearerMetadata(loginResponse.AccessToken.Token), null, TestContext.Current.CancellationToken);
        Assert.NotNull(pwdResponse);
        Assert.NotNull(pwdResponse);
        Assert.True(pwdResponse.Success);
        Assert.Empty(pwdResponse.Errors);

        // Should fail login with previous password
        LogInResponse loginResponse1 = await _authClient.LogInAsync(new LogInRequest()
        {
            UserName = "user1grpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);
        Assert.NotNull(loginResponse1);
        Assert.NotNull(loginResponse1.Response);
        Assert.False(loginResponse1.Response.Success);
        Assert.Single(loginResponse1.Response.Errors);
        Assert.Null(loginResponse1.AccessToken);
        Assert.True(string.IsNullOrEmpty(loginResponse1.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized.ToString(), loginResponse1.Response.Errors.First().Code);
        Assert.Equal("Invalid username or password!", loginResponse1.Response.Errors.First().Description);

        // Login
        LogInResponse loginResponse2 = await _authClient.LogInAsync(new LogInRequest()
        {
            UserName = "user1grpc",
            Password = "P@$$w0rd1"
        }, null, null, TestContext.Current.CancellationToken);
        Assert.NotNull(loginResponse2);
        Assert.NotNull(loginResponse2.Response);
        Assert.True(loginResponse2.Response.Success);
        Assert.Empty(loginResponse2.Response.Errors);
        Assert.NotNull(loginResponse2.AccessToken);
        Assert.NotNull(loginResponse2.AccessToken.Token);
        Assert.False(string.IsNullOrEmpty(loginResponse2.RefreshToken));
        Assert.Equal(600, loginResponse2.AccessToken.ExpiresIn);
    }
    [Fact]
    public async Task ResetPasswordWithValidAccountDetails_ShouldSucceed()
    {
        Assert.NotNull(_accountsClient);
        Assert.NotNull(_authClient);
        // Create User
        UserResponse response = await _accountsClient.RegisterAsync(new RegisterUserRequest()
        {
            FirstName = "FirstName",
            LastName = "LastName",
            Email = "user2grpc@gmail.com",
            UserName = "user2grpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);//.ResponseAsync.DefaultTimeout();
        Assert.NotNull(response);
        Assert.NotNull(response.Response);
        Assert.True(response.Response.Success);
        Assert.Empty(response.Response.Errors);
        Assert.False(string.IsNullOrEmpty(response.Id));

        // Login
        LogInResponse loginResponse = await _authClient.LogInAsync(new LogInRequest()
        {
            UserName = "user2grpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);
        Assert.NotNull(loginResponse);
        Assert.NotNull(loginResponse.Response);
        Assert.True(loginResponse.Response.Success);
        Assert.Empty(loginResponse.Response.Errors);
        Assert.NotNull(loginResponse.AccessToken);
        Assert.NotNull(loginResponse.AccessToken.Token);
        Assert.False(string.IsNullOrEmpty(loginResponse.RefreshToken));
        Assert.Equal(600, loginResponse.AccessToken.ExpiresIn);

        // Reset Password by id: admins only (no old password, no code)
        Identity.Response pwdResponse = await _accountsClient.ResetPasswordAsync(new ResetPasswordRequest()
        {
            Id = response.Id,
            NewPassword = "P@$$w0rd1",
        }, await TestAuth.GrpcAuthHeadersAsync(_authClient, TestAuth.AdminUser), null, TestContext.Current.CancellationToken);
        Assert.NotNull(pwdResponse);
        Assert.NotNull(pwdResponse);
        Assert.True(pwdResponse.Success);
        Assert.Empty(pwdResponse.Errors);

        // Should fail login with previous password
        LogInResponse loginResponse1 = await _authClient.LogInAsync(new LogInRequest()
        {
            UserName = "user2grpc",
            Password = "P@$$w0rd"
        }, null, null, TestContext.Current.CancellationToken);
        Assert.NotNull(loginResponse1);
        Assert.NotNull(loginResponse1.Response);
        Assert.False(loginResponse1.Response.Success);
        Assert.Single(loginResponse1.Response.Errors);
        Assert.Null(loginResponse1.AccessToken);
        Assert.True(string.IsNullOrEmpty(loginResponse1.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized.ToString(), loginResponse1.Response.Errors.First().Code);
        Assert.Equal("Invalid username or password!", loginResponse1.Response.Errors.First().Description);

        // Login
        LogInResponse loginResponse2 = await _authClient.LogInAsync(new LogInRequest()
        {
            UserName = "user2grpc",
            Password = "P@$$w0rd1"
        }, null, null, TestContext.Current.CancellationToken);
        Assert.NotNull(loginResponse2);
        Assert.NotNull(loginResponse2.Response);
        Assert.True(loginResponse2.Response.Success);
        Assert.Empty(loginResponse2.Response.Errors);
        Assert.NotNull(loginResponse2.AccessToken);
        Assert.NotNull(loginResponse2.AccessToken.Token);
        Assert.False(string.IsNullOrEmpty(loginResponse2.RefreshToken));
        Assert.Equal(600, loginResponse2.AccessToken.ExpiresIn);
    }
    [Fact]
    public async Task ProtectedMethodsRejectAnonymousCalls()
    {
        // No Authorization metadata: the ApiUser policy must reject every call before it reaches the service,
        // so the shared testusergrpc is never locked, deleted or modified by this test.
        const string id = "CE73A87D-0AA6-4191-B65B-6B49F333E316"; // testusergrpc
        var calls = new System.Func<Task>[]
        {
            async () => await _accountsClient.FindByIdAsync(new StringInputParameter() { Value = id }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.FindByUserNameAsync(new StringInputParameter() { Value = "testusergrpc" }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.FindByEmailAsync(new StringInputParameter() { Value = "testusergrpc@email.com" }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.DeleteAsync(new StringInputParameter() { Value = "testusergrpc" }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.LockAsync(new StringInputParameter() { Value = id }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.UnLockAsync(new StringInputParameter() { Value = id }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.ChangePasswordAsync(new ChangePasswordRequest() { Id = id, Password = "P@$$w0rd", NewPassword = "Should-Not-Change1" }, null, null, TestContext.Current.CancellationToken),
            async () => await _accountsClient.ResetPasswordAsync(new ResetPasswordRequest() { Id = id, NewPassword = "Should-Not-Change1" }, null, null, TestContext.Current.CancellationToken),
        };
        foreach (System.Func<Task> call in calls)
        {
            Grpc.Core.RpcException ex = await Assert.ThrowsAsync<Grpc.Core.RpcException>(call);
            Assert.Equal(Grpc.Core.StatusCode.Unauthenticated, ex.StatusCode);
        }
    }
    private static async Task AssertStatus(Grpc.Core.StatusCode expected, System.Func<Task> call) =>
        Assert.Equal(expected, (await Assert.ThrowsAsync<Grpc.Core.RpcException>(call)).StatusCode);
    private async Task<string> RegisterAsync(string userName, string email, string password)
    {
        UserResponse response = await _accountsClient.RegisterAsync(new RegisterUserRequest() { FirstName = "First", LastName = "Last", Email = email, UserName = userName, Password = password },
            null, null, TestContext.Current.CancellationToken);
        Assert.True(response.Response.Success);
        Assert.False(string.IsNullOrEmpty(response.Id));
        return response.Id;
    }
    [Fact]
    public async Task NonAdminCantAccessOtherAccounts()
    {
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient); // testusergrpc: signed in, not an admin, not the owner
        var ct = TestContext.Current.CancellationToken;
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.FindByIdAsync(new StringInputParameter() { Value = TestAuth.AdminId }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.FindByIdAsync(new StringInputParameter() { Value = "00000000-0000-0000-0000-000000000001" }, headers, null, ct)); // unknown: same answer
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.FindByUserNameAsync(new StringInputParameter() { Value = "adminuser" }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.FindByEmailAsync(new StringInputParameter() { Value = "admin@email.com" }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.DeleteAsync(new StringInputParameter() { Value = "adminuser" }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.LockAsync(new StringInputParameter() { Value = TestAuth.AdminId }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.UnLockAsync(new StringInputParameter() { Value = TestAuth.AdminId }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.ResetPasswordAsync(new ResetPasswordRequest() { Id = "CE73A87D-0AA6-4191-B65B-6B49F333E316", NewPassword = "Should-Not-Change1" }, headers, null, ct));
        await AssertStatus(Grpc.Core.StatusCode.PermissionDenied, async () => await _accountsClient.ChangePasswordAsync(new ChangePasswordRequest() { Id = TestAuth.AdminId, Password = "P@$$w0rd", NewPassword = "Should-Not-Change1" }, headers, null, ct));
    }
    [Fact]
    public async Task AdminCanFindAnyUser()
    {
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient, TestAuth.AdminUser);
        FindUserResponse response = await _accountsClient.FindByUserNameAsync(new StringInputParameter() { Value = "testusergrpc" }, headers, null, TestContext.Current.CancellationToken);
        Assert.True(response.Response.Success);
        Assert.Equal(Guid.Parse("CE73A87D-0AA6-4191-B65B-6B49F333E316"), Guid.Parse(response.Id));
    }
    [Fact]
    public async Task AdminCanLockAndUnlockUser()
    {
        string id = await RegisterAsync("lockusergrpc", "lockusergrpc@email.com", "P@$$w0rd");
        Grpc.Core.Metadata headers = await TestAuth.GrpcAuthHeadersAsync(_authClient, TestAuth.AdminUser);
        Identity.Response locked = await _accountsClient.LockAsync(new StringInputParameter() { Value = id }, headers, null, TestContext.Current.CancellationToken);
        Assert.True(locked.Success);
        Identity.Response unlocked = await _accountsClient.UnLockAsync(new StringInputParameter() { Value = id }, headers, null, TestContext.Current.CancellationToken);
        Assert.True(unlocked.Success);
    }
    [Fact]
    public async Task EmailConfirmationAndForgotPasswordFlowIsAnonymousAndNeverReturnsCodes()
    {
        const string email = "emailflowusergrpc@email.com";
        var ct = TestContext.Current.CancellationToken;
        string id = await RegisterAsync("emailflowusergrpc", email, "P@$$w0rd");

        // 1. Request the confirmation email (anonymous). The response carries only success / errors.
        Identity.Response confirmation = await _accountsClient.RegistrationConfirmationAsync(new StringInputParameter() { Value = email }, null, null, ct);
        Assert.True(confirmation.Success);
        MockEmail.Message confirmationEmail = _factory.Emails.Latest(email, Core.Helpers.AccountEmails.ConfirmEmailSubject);
        string confirmationCode = MockEmail.Field(confirmationEmail, "Code");
        Assert.False(string.IsNullOrEmpty(confirmationCode));
        Assert.Equal(Guid.Parse(id), Guid.Parse(MockEmail.Field(confirmationEmail, "Id")));

        // 2. Confirm with the emailed code (anonymous).
        Identity.Response confirmed = await _accountsClient.ConfirmEmailAsync(new ConfirmEmailRequest() { Id = id, Code = confirmationCode }, null, null, ct);
        Assert.True(confirmed.Success);

        // 3. Forgot password (anonymous): the reset code is emailed, not returned.
        Identity.Response forgot = await _accountsClient.ForgotPasswordAsync(new StringInputParameter() { Value = email }, null, null, ct);
        Assert.True(forgot.Success);
        string resetCode = MockEmail.Field(_factory.Emails.Latest(email, Core.Helpers.AccountEmails.ResetPasswordSubject), "Code");
        Assert.False(string.IsNullOrEmpty(resetCode));

        // 4. Reset with email + code (anonymous), then log in with the new password.
        Identity.Response reset = await _accountsClient.ResetPasswordAsync(new ResetPasswordRequest() { Email = email, Code = resetCode, NewPassword = "P@$$w0rd2" }, null, null, ct);
        Assert.True(reset.Success);
        LogInResponse login = await _authClient.LogInAsync(new LogInRequest() { UserName = "emailflowusergrpc", Password = "P@$$w0rd2" }, null, null, ct);
        Assert.True(login.Response.Success);
    }
}