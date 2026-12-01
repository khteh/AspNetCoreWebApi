using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Web.Api.Core.Interfaces.Services;
namespace Web.Api.Infrastructure.Email;

/// <summary>
/// IEmail used outside Staging and Production: nothing is sent. Only the recipient and subject are logged, never the body,
/// because bodies carry one-time account codes (email confirmation, password reset).
/// </summary>
public sealed class SuppressedEmail : IEmail
{
    private readonly ILogger<SuppressedEmail> _logger;
    public SuppressedEmail(ILogger<SuppressedEmail> logger) => _logger = logger;
    public Task<bool> SendEmailAsync(string recipientEmail, string subject, string textBody, string htmlBody)
    {
        _logger.LogInformation($"{nameof(SuppressedEmail)} Email sending is disabled in this environment. Not sent to {recipientEmail}: {subject}");
        return Task.FromResult(true);
    }
    public Task<bool> SendEmailAsync(Core.Domain.Email email) => SendEmailAsync(email.Recipient, email.Subject ?? string.Empty, string.Empty, string.Empty);
    public async Task<bool> SendEmailsAsync(List<Core.Domain.Email> emails)
    {
        foreach (Core.Domain.Email email in emails)
            await SendEmailAsync(email);
        return emails.Any();
    }
}
