using Microsoft.Extensions.Logging;
using Pixel.Identity.Core;

namespace Pixel.Identity.Messenger.Console;

/// <summary>
/// <see cref="IEmailSender"/> implementation that prints the message as information
/// on console and log and doesn't actually send the mail.
/// </summary>
public class EmailSender : IEmailSender
{
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(ILogger<EmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var message = $"""
                       ----------------------------------------------------
                       {email}:{subject}
                       message:[redacted]
                       ----------------------------------------------------
                       """;

        _logger.LogInformation("{Message}", message);
        System.Console.WriteLine(message);
        
        return Task.CompletedTask;
    }
}
