using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Web.Api.Infrastructure.Helpers;
using Web.Api.Infrastructure.Identity;
namespace Web.Api.Authorization;

public static class AuthorizationPolicies
{
    /// <summary>Any signed-in user (JWT with rol = api_access).</summary>
    public const string ApiUser = "ApiUser";
    /// <summary>ApiUser who is also in the ASP.NET Core Identity role <see cref="AdminRole"/>.</summary>
    public const string Admin = "Admin";
    public const string AdminRole = "Admin";
}

/// <summary>
/// Admin is checked against the Identity role store on every request (not a JWT claim), so adding or removing
/// the role takes effect immediately, without waiting for issued access tokens to expire.
/// </summary>
public sealed class AdminRequirement : IAuthorizationRequirement { }

public sealed class AdminRequirementHandler : AuthorizationHandler<AdminRequirement>
{
    private readonly AccountAccess _access;
    public AdminRequirementHandler(AccountAccess access) => _access = access;
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminRequirement requirement)
    {
        if (await _access.IsAdminAsync(context.User))
            context.Succeed(requirement);
    }
}

/// <summary>
/// Resource-level checks for account endpoints (shared by the MVC controllers and the gRPC services):
/// a signed-in user may act on their own account; an admin may act on any account.
/// The caller is identified by the JWT "id" claim (AppUser.Id) and looked up in the Identity store once per request.
/// </summary>
public sealed class AccountAccess
{
    private readonly UserManager<AppUser> _userManager;
    private AppUser? _caller;
    private bool _callerLoaded;
    public AccountAccess(UserManager<AppUser> userManager) => _userManager = userManager;

    public static string? CallerId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.FindFirstValue(Constants.Strings.JwtClaimIdentifiers.Id) : null;

    private async Task<AppUser?> CallerAsync(ClaimsPrincipal user)
    {
        if (!_callerLoaded)
        {
            string? id = CallerId(user);
            _caller = string.IsNullOrEmpty(id) ? null : await _userManager.FindByIdAsync(id);
            _callerLoaded = true;
        }
        return _caller;
    }
    public async Task<bool> IsAdminAsync(ClaimsPrincipal user)
    {
        AppUser? caller = await CallerAsync(user);
        return caller != null && await _userManager.IsInRoleAsync(caller, AuthorizationPolicies.AdminRole);
    }
    /// <summary>True when the caller owns the account identified by <paramref name="id"/>.</summary>
    public async Task<bool> IsSelfAsync(ClaimsPrincipal user, string? id)
    {
        AppUser? caller = await CallerAsync(user);
        return caller != null && !string.IsNullOrEmpty(id) && string.Equals(caller.Id, id, StringComparison.OrdinalIgnoreCase);
    }
    /// <summary>
    /// True when the caller owns the target account (matched by id, username or email) or is an admin.
    /// Non-admins are checked against their own account only, so the answer never depends on whether another account exists.
    /// </summary>
    public async Task<bool> IsSelfOrAdminAsync(ClaimsPrincipal user, string? id = null, string? userName = null, string? email = null)
    {
        AppUser? caller = await CallerAsync(user);
        if (caller == null)
            return false;
        bool self = (!string.IsNullOrEmpty(id) && string.Equals(caller.Id, id, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrEmpty(userName) && string.Equals(caller.NormalizedUserName, _userManager.NormalizeName(userName), StringComparison.Ordinal))
            || (!string.IsNullOrEmpty(email) && string.Equals(caller.NormalizedEmail, _userManager.NormalizeEmail(email), StringComparison.Ordinal));
        return self || await _userManager.IsInRoleAsync(caller, AuthorizationPolicies.AdminRole);
    }
}
