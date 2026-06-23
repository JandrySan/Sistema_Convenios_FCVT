using System.Net;
using System.Net.Mail;

namespace SistemaConvenios.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailSender> _logger;
        private readonly IWebHostEnvironment _env;

        public EmailSender(IConfiguration config, ILogger<EmailSender> logger, IWebHostEnvironment env)
        {
            _config = config;
            _logger = logger;
            _env = env;
        }

        public async Task SendEmailAsync(string to, string subject, string htmlBody)
        {
            var host = _config["Smtp:Host"];

            if (string.IsNullOrWhiteSpace(host))
            {
                _logger.LogWarning(
                    "SMTP no configurado. Correo simulado para {To}. Asunto: {Subject}. Contenido: {Body}",
                    to, subject, htmlBody);

                if (_env.IsDevelopment())
                    _logger.LogWarning("Enlace de recuperación (solo desarrollo): {Body}", htmlBody);

                return;
            }

            var port = _config.GetValue("Smtp:Port", 587);
            var user = _config["Smtp:User"];
            var password = _config["Smtp:Password"];
            var from = _config["Smtp:From"] ?? user;
            var fromName = _config["Smtp:FromName"] ?? "Sistema Convenios FCVT";
            var enableSsl = _config.GetValue("Smtp:EnableSsl", true);

            using var message = new MailMessage
            {
                From = new MailAddress(from!, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(to);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Credentials = string.IsNullOrEmpty(user)
                    ? CredentialCache.DefaultNetworkCredentials
                    : new NetworkCredential(user, password)
            };

            await client.SendMailAsync(message);
        }
    }
}
