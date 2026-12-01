using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using Web.Api.Infrastructure.Identity;
using Xunit;

namespace Web.Api.IntegrationTests;
//[Collection(EmailChangeConfirmationTestsCollection.Name)]
public class EmailChangeConfirmationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;
    public EmailChangeConfirmationTests(CustomWebApplicationFactory<Program> factory) => _factory = factory;
    [Fact]
    public async Task ChangeEmailShouldSucceedTest()
    {
        using (var scope = _factory.Services.CreateScope())
            try
            {
                var scopedServices = scope.ServiceProvider;
                UserManager<AppUser> um = scopedServices.GetRequiredService<UserManager<AppUser>>();
                // ChangeEmailAsync updates the user, so use this class's own user (deleteme is deleted by another test class).
                AppUser user = await um.FindByNameAsync("changeemailuser");
                Assert.NotNull(user);
                string code = await um.GenerateChangeEmailTokenAsync(user, "changeemail_new@email.com");
                IdentityResult identityResult = await um.ChangeEmailAsync(user, "changeemail_new@email.com", code);
                Assert.True(identityResult.Succeeded);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{nameof(ChangeEmailShouldSucceedTest)} exception! {ex}");
                throw;
            }
    }
    [Fact]
    public async Task ChangeEmailShouldFailTest()
    {
        using (var scope = _factory.Services.CreateScope())
            try
            {
                var scopedServices = scope.ServiceProvider;
                UserManager<AppUser> um = scopedServices.GetRequiredService<UserManager<AppUser>>();
                // Expected to fail, but if it ever succeeded it would modify the user: use this class's own user, never the shared testuser.
                AppUser user = await um.FindByNameAsync("changeemailuser");
                Assert.NotNull(user);
                string code = await um.GenerateChangeEmailTokenAsync(user, "changeemail_other@email.com");
                IdentityResult identityResult = await um.ChangeEmailAsync(user, "changeemail_should_fail@email.com", code);
                Assert.False(identityResult.Succeeded);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{nameof(ChangeEmailShouldFailTest)} exception! {ex}");
                throw;
            }
    }
}