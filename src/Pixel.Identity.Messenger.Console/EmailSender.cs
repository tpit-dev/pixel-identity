using Microsoft.Extensions.Logging;
using Pixel.Identity.Core;

namespace Pixel.Identity.Messenger.Console;

/// <summary>
/// <see cref="IEmailSender"/> implementation that prints the message as information
/// on console and log and doesn't actually send the mail.
/// </summary>
public partial class EmailSender(ILogger<EmailSender> logger) : IEmailSender
{
    [LoggerMessage(Level = LogLevel.Information, Message = "{Email}:{Subject}")]
    private partial void LogEmail(string email, string subject);

    public Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var message = $"""
                       ----------------------------------------------------
                       {email}:{subject}
                       message:[redacted]
                       ----------------------------------------------------
                       """;
        System.Console.WriteLine(message);
        LogEmail(email, subject);
        return Task.CompletedTask;
    }
}
