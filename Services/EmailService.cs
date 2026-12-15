using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Voting_app.Services
{
    public class EmailSettings
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public string User { get; set; } = ""; // empty = no login (development)
        public string Password { get; set; } = "";
        public string FromName { get; set; } = "VotingApp";
        public string FromAddress { get; set; } = "no-reply@votingapp.local"; // used when User is empty
        public bool UseSsl { get; set; } = false; // true = StartTLS (real providers)
    }

    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string html);
    }

    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task SendAsync(string to, string subject, string html)
        {
            var from = string.IsNullOrWhiteSpace(_settings.User)
                ? _settings.FromAddress
                : _settings.User;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, from));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(
                _settings.Host,
                _settings.Port,
                _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None
            );

            if (!string.IsNullOrWhiteSpace(_settings.User))
                await client.AuthenticateAsync(_settings.User, _settings.Password);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
