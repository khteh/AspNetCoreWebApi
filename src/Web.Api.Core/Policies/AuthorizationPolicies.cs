namespace Web.Api.Core.Policies;

public static class AuthorizationPolicies
{
    /// <summary>Any signed-in user (JWT with rol = api_access).</summary>
    public const string ApiUser = "ApiUser";
    /// <summary>ApiUser who is also in the ASP.NET Core Identity role <see cref="AdminRole"/>.</summary>
    public const string Admin = "Admin";
    public const string AdminRole = "Admin";
}
