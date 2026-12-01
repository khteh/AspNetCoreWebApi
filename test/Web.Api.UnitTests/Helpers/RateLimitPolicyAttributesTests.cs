using System;
using System.Reflection;
using Microsoft.AspNetCore.RateLimiting;
using Web.Api.Controllers;
using Web.Api.Core.Policies;
using Web.Api.Services;
using Xunit;
namespace Web.Api.UnitTests.Helpers;

/// <summary>
/// Guards which rate limit partition each REST controller / gRPC service uses, so the two stay aligned:
/// anonymous-only credential endpoints per client IP; account endpoints per signed-in user (falling back to per IP when anonymous).
/// </summary>
public class RateLimitPolicyAttributesTests
{
    [Theory]
    [InlineData(typeof(AuthController), RateLimitPolicies.IPAddress)]
    [InlineData(typeof(AuthService), RateLimitPolicies.IPAddress)]
    [InlineData(typeof(AccountsController), RateLimitPolicies.UserIdentity)]
    [InlineData(typeof(AccountsService), RateLimitPolicies.UserIdentity)]
    public void EndpointsUseTheExpectedRateLimitPolicy(Type type, string expectedPolicy)
    {
        EnableRateLimitingAttribute attribute = type.GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.NotNull(attribute);
        Assert.Equal(expectedPolicy, attribute.PolicyName);
    }
}
