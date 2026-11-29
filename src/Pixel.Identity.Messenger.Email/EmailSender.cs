using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using MimeKit;
using MimeKit.Text;
using Pixel.Identity.Core;

namespace Pixel.Identity.Messenger.Email
{
    public class EmailSender : IEmailSender
    {
        private readonly ILogger<EmailSender> _logger;
        private readonly SmtpOptions _smtpOptions;
     
        public EmailSender(SmtpOptions smtpOptions, ILogger<EmailSender> logger)
        {
            _smtpOptions = smtpOptions;
            _logger = logger;
        }

        public async Task SendEmailAsync(string sendTo, string subject, string htmlMessage)
        {
            try
            {
                await using var smtp = new SmtpClient();

                var email = new MimeMessage
                {
                    Subject = subject,
                    Body = new TextPart(TextFormat.Html) { Text = htmlMessage }
                };
                email.From.Add(MailboxAddress.Parse(_smtpOptions.From));
                email.To.Add(MailboxAddress.Parse(sendTo));

                var port = int.TryParse(_smtpOptions.Port, out var p) ? p : 25;

                await smtp.ConnectAsync(_smtpOptions.Host, port);
                if (!string.IsNullOrEmpty(_smtpOptions.UserName))
                {
                    await smtp.AuthenticateAsync(_smtpOptions.UserName, _smtpOptions.Password);
                }

                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"There was an error sending email to {sendTo} with subject {subject}");
                _logger.LogError(ex, ex.Message);
            }
        }
    }
}
