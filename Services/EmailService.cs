using MailKit.Net.Smtp;
using MimeKit;
using MimeKit.Text;
using Microsoft.Extensions.Configuration;

namespace Child_Registration_and_Vaccination_Management_System.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        // Constructor එක හරහා appsettings.json එකේ දත්ත ලබා ගැනීම
        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            // appsettings.json එකෙන් දත්ත කියවීම
            var senderEmail = _config["EmailSettings:SenderEmail"];
            var senderName = _config["EmailSettings:SenderName"];
            var password = _config["EmailSettings:Password"];
            var host = _config["EmailSettings:SmtpServer"];
            var port = int.Parse(_config["EmailSettings:Port"]);

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(senderName, senderEmail));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = subject;
            email.Body = new TextPart(TextFormat.Html) { Text = message };

            using var smtp = new SmtpClient();

            // ඊමේල් සර්වර් එකට සම්බන්ධ වීම
            await smtp.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls);

            // නිවැරදි ඊමේල් එකෙන් සහ App Password එකෙන් ලොග් වීම
            await smtp.AuthenticateAsync(senderEmail, password);

            // ඊමේල් එක යැවීම
            await smtp.SendAsync(email);

            // සම්බන්ධතාවය විසන්ධි කිරීම
            await smtp.DisconnectAsync(true);
        }
    }
}