using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AdminPanelRepoSharp.Services;

public class EmailService
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(SenderName, Username));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = body };

        using var smtp = new SmtpClient();
        // Use SecureSocketOptions.SslOnConnect instead if you switch to port 465
        await smtp.ConnectAsync(Host, Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(Username, Password);

        var req = new SmtpSendRequest(message);

        var result = await smtp.SendAsync(req);
        await smtp.DisconnectAsync(true);
    }
}
