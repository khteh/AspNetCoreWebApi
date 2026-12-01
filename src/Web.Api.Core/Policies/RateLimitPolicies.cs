namespace Web.Api.Core.Policies;

public static class RateLimitPolicies
{
    /// <summary>
    /// Per client IP (SlidingWindowRateLimit.IPAddressLimit). For endpoints that are always anonymous, where there is no user to
    /// partition by: login and refresh token exchange (AuthController / AuthService), to slow down brute force and token guessing.
    /// </summary>
    public const string IPAddress = "IPAddress";
    /// <summary>
    /// Per signed-in user (SlidingWindowRateLimit.UserIdentityLimit); anonymous callers fall back to per client IP.
    /// For endpoints used mostly by signed-in users (AccountsController / AccountsService), so that users sharing one IP
    /// (corporate proxy, NAT, mobile carrier) do not exhaust each other's limit.
    /// </summary>
    public const string UserIdentity = "UserIdentity";
}
