using System.ComponentModel;

namespace FirstChatbot.Services;

public class FakeSendEmailService
{
    [Description("Sends an email to a recipient.")]
    public Task SendEmail(
        [Description("Email body")]
        string body,
        [Description("Email subject")]
        string subject,
        [Description("Recipient email address")]
        string recipient)
    {
        Console.WriteLine("Sending email...");
        Console.WriteLine($"""
                           To: {recipient})

                           Subject: {subject}

                           Body:
                            
                           {body}
                           """);
        Console.WriteLine("Email sent...");
        return Task.CompletedTask;
    }
}