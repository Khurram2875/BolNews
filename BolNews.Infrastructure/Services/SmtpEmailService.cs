using BolNews.Application.Interfaces;
using Microsoft.Extensions.Options;
using System;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using BolNews.Domain.Entities;

namespace BolNews.Infrastructure.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly EmailOptions _options;

        public SmtpEmailService(
            IOptions<EmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(
            string toEmail,
            string subject,
            string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(_options.SmtpHost))
            {
                throw new InvalidOperationException(
                    "SMTP host is not configured.");
            }

            if (string.IsNullOrWhiteSpace(_options.FromEmail))
            {
                throw new InvalidOperationException(
                    "Email sender address is not configured.");
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_options.FromName ?? string.Empty, _options.FromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = System.Text.RegularExpressions.Regex.Replace(htmlBody, "<[^>]*>", " ")
            }.ToMessageBody();

            var security = _options.SecurityMode ?? (_options.EnableSsl ? SmtpSecurityMode.StartTls : SmtpSecurityMode.None);
            var socketOptions = security switch
            {
                SmtpSecurityMode.None => SecureSocketOptions.None,
                SmtpSecurityMode.StartTls => SecureSocketOptions.StartTls,
                SmtpSecurityMode.StartTlsWhenAvailable => SecureSocketOptions.StartTlsWhenAvailable,
                SmtpSecurityMode.SslOnConnect => SecureSocketOptions.SslOnConnect,
                _ => throw new InvalidOperationException("Unsupported SMTP security mode.")
            };

            using var client = new SmtpClient();
            await client.ConnectAsync(_options.SmtpHost, _options.SmtpPort, socketOptions);
            if (!string.IsNullOrWhiteSpace(_options.SmtpUsername))
                await client.AuthenticateAsync(_options.SmtpUsername, _options.SmtpPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
