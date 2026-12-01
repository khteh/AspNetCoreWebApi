using System.Linq;
using System.Net;
namespace Web.Api.Core.Helpers;

/// <summary>
/// Emails that carry one-time account codes. The codes prove ownership of the mailbox, so they are only ever sent to
/// the account's email address: never returned in an API response and never written to logs.
/// </summary>
public static class AccountEmails
{
    public const string ConfirmEmailSubject = "Confirm your email address";
    public const string ResetPasswordSubject = "Reset your password";
    /// <summary>Generic answer for anonymous endpoints, so callers cannot tell whether an email address is registered.</summary>
    public const string ConfirmationRequested = "If the email address is registered and not yet confirmed, a confirmation email has been sent.";
    public const string PasswordResetRequested = "If the email address is registered and confirmed, a password reset email has been sent.";

    public static (string Text, string Html) ConfirmEmail(string userId, string code) => Build(
        "Use the following to confirm your email address (ConfirmEmail: id and code).",
        ("Id", userId), ("Code", code));
    public static (string Text, string Html) ResetPassword(string email, string code) => Build(
        "Use the following to set a new password (ResetPassword: email, code and your new password). If you did not ask for this, ignore this email.",
        ("Email", email), ("Code", code));

    private static (string Text, string Html) Build(string intro, params (string Name, string Value)[] fields)
    {
        string text = intro + "\n\n" + string.Join("\n", fields.Select(f => $"{f.Name}: {f.Value}"));
        string html = $"<p>{WebUtility.HtmlEncode(intro)}</p><ul>" +
            string.Concat(fields.Select(f => $"<li>{WebUtility.HtmlEncode(f.Name)}: <code>{WebUtility.HtmlEncode(f.Value)}</code></li>")) + "</ul>";
        return (text, html);
    }
}
