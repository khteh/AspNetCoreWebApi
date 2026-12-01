namespace Web.Api.Models.Request;
/// <summary>Id is used by an admin reset (no code needed). Email + Code are used by the anonymous forgot-password flow.</summary>
public record ResetPasswordRequest(string? Id, string? Email, string NewPassword, string? Code, bool IsFirstLogin = false);
