using BackEnd.Configurations;
using BackEnd.Services;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;

    public EmailService(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var message = new MailMessage();

        message.From = new MailAddress(
            _settings.SenderEmail,
            _settings.SenderName);

        message.To.Add(to);

        message.Subject = subject;

        message.Body = body;

        message.IsBodyHtml = true;

        using var smtp = new SmtpClient(_settings.Host, _settings.Port);

        smtp.Credentials = new NetworkCredential(
            _settings.Username,
            _settings.Password);

        smtp.EnableSsl = _settings.EnableSsl;

        await smtp.SendMailAsync(message);
    }
}