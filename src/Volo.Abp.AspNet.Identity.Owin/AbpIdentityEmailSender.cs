using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Web.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Volo.Abp.Identity.Owin;

public class AbpIdentityEmailSender : IIdentityEmailSender
{
    protected AbpIdentityEmailOptions Options { get; }
    protected ILogger<AbpIdentityEmailSender> Logger { get; }

    public AbpIdentityEmailSender(
        IOptions<AbpIdentityEmailOptions> options,
        ILogger<AbpIdentityEmailSender>? logger = null
    )
    {
        Options = Check.NotNull(options, nameof(options)).Value;
        Logger = logger ?? NullLogger<AbpIdentityEmailSender>.Instance;
    }

    public virtual Task SendEmailConfirmationLinkAsync(IdentityUser user, string link)
    {
        var body =
            $"Hello {user.UserName},\n\n" +
            "Please confirm your email address by opening the following link:\n\n" +
            link + "\n\n" +
            "If you did not create this account, you can ignore this email.";
        return SendAsync(user.Email, "Confirm your email address", body);
    }

    public virtual Task SendPasswordResetLinkAsync(IdentityUser user, string link)
    {
        var body =
            $"Hello {user.UserName},\n\n" +
            "Use the following link to reset your password:\n\n" +
            link + "\n\n" +
            "If you did not request a password reset, you can ignore this email.";
        return SendAsync(user.Email, "Reset your password", body);
    }

    public virtual Task SendTwoFactorCodeAsync(IdentityUser user, string code)
    {
        var body =
            $"Hello {user.UserName},\n\n" +
            "Your two-factor verification code is:\n\n" +
            code + "\n\n" +
            "If you did not request this code, change your password immediately.";
        return SendAsync(user.Email, "Your verification code", body);
    }

    protected virtual async Task SendAsync(string to, string subject, string body)
    {
        if (Options.UseFileDelivery || string.IsNullOrWhiteSpace(Options.SmtpHost))
        {
            await WriteToFileAsync(to, subject, body);
            return;
        }

        try
        {
            await SendSmtpAsync(to, subject, body);
        }
        catch (Exception ex)
        {
            Logger.LogError(
                ex,
                "Failed to send email to {To} over SMTP. Falling back to file delivery.",
                to
            );
            await WriteToFileAsync(to, subject, body);
        }
    }

    protected virtual Task SendSmtpAsync(string to, string subject, string body)
    {
        using (var message = new MailMessage())
        {
            message.From = new MailAddress(Options.FromAddress, Options.FromDisplayName);
            message.To.Add(to);
            message.Subject = subject;
            message.Body = body;
            message.IsBodyHtml = false;

            using (var client = new SmtpClient(Options.SmtpHost, Options.SmtpPort))
            {
                client.EnableSsl = Options.EnableSsl;
                client.UseDefaultCredentials = Options.UseDefaultCredentials;
                if (!Options.UseDefaultCredentials && !string.IsNullOrEmpty(Options.SmtpUserName))
                {
                    client.Credentials = new NetworkCredential(
                        Options.SmtpUserName,
                        Options.SmtpPassword
                    );
                }

                client.Send(message);
            }
        }

        Logger.LogInformation("Sent email '{Subject}' to {To} via SMTP.", subject, to);
        return Task.CompletedTask;
    }

    protected virtual async Task WriteToFileAsync(string to, string subject, string body)
    {
        var directory = ResolveFileDirectory();
        Directory.CreateDirectory(directory);

        var fileName =
            DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "-" +
            Guid.NewGuid().ToString("N").Substring(0, 8) + ".eml";
        var path = Path.Combine(directory, fileName);

        var content = new StringBuilder();
        content.AppendLine("To: " + to);
        content.AppendLine(
            "From: " + new MailAddress(Options.FromAddress, Options.FromDisplayName)
        );
        content.AppendLine("Subject: " + subject);
        content.AppendLine("Date: " + DateTimeOffset.UtcNow.ToString("R"));
        content.AppendLine("Content-Type: text/plain; charset=utf-8");
        content.AppendLine();
        content.Append(body);

        File.WriteAllText(path, content.ToString(), Encoding.UTF8);
        Logger.LogInformation(
            "Email '{Subject}' to {To} written to {Path}.",
            subject,
            to,
            path
        );
        await Task.CompletedTask;
    }

    protected virtual string ResolveFileDirectory()
    {
        if (!string.IsNullOrWhiteSpace(Options.FileDirectory))
        {
            return Options.FileDirectory!;
        }

        if (HostingEnvironment.IsHosted)
        {
            var mapped = HostingEnvironment.MapPath("~/App_Data/Emails");
            if (!string.IsNullOrWhiteSpace(mapped))
            {
                return mapped!;
            }
        }

        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "Emails");
    }
}
