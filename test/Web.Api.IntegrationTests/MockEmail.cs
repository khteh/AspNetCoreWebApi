using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Web.Api.Core.Interfaces.Services;
namespace Web.Api.IntegrationTests;

/// <summary>
/// Replaces the application's IEmail in the test hosts: nothing is sent, every email is recorded so tests can read
/// the one-time codes that the API only ever delivers by email.
/// </summary>
public sealed class MockEmail : IEmail
{
    public sealed record Message(string Recipient, string Subject, string TextBody, string HtmlBody);
    private readonly ConcurrentQueue<Message> _messages = new();
    public IReadOnlyCollection<Message> Messages => _messages.ToArray();

    public Task<bool> SendEmailAsync(string recipientEmail, string subject, string textBody, string htmlBody)
    {
        _messages.Enqueue(new Message(recipientEmail, subject, textBody ?? string.Empty, htmlBody ?? string.Empty));
        return Task.FromResult(true);
    }
    public Task<bool> SendEmailAsync(Core.Domain.Email email) => SendEmailAsync(email.Recipient, email.Subject ?? string.Empty, email.TextBody ?? string.Empty, email.HtmlBody ?? string.Empty);
    public async Task<bool> SendEmailsAsync(List<Core.Domain.Email> emails)
    {
        foreach (Core.Domain.Email email in emails)
            await SendEmailAsync(email);
        return true;
    }

    /// <summary>The latest email with this subject sent to this recipient (each test uses its own email address).</summary>
    public Message? Latest(string recipient, string subject) =>
        _messages.LastOrDefault(m => string.Equals(m.Recipient, recipient, StringComparison.OrdinalIgnoreCase) && m.Subject == subject);
    /// <summary>Reads a "Name: value" line from the text body, e.g. Field(message, "Code").</summary>
    public static string? Field(Message? message, string name) =>
        message?.TextBody.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith($"{name}: ", StringComparison.Ordinal))?[(name.Length + 2)..];
}
