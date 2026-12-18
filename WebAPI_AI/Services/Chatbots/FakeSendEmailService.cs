using System.ComponentModel;

namespace WebAPI_AI.Services.Chatbots;

/// <summary>
/// Provides a fake implementation of an email sending service that simulates sending emails by writing them to the
/// console.
/// </summary>
/// <remarks>Validates that the email subject starts with an uppercase letter and throws an exception otherwise,
/// which allows AI agents to detect and correct invalid arguments when detailed function invocation errors are
/// enabled.</remarks>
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
        if (!string.IsNullOrWhiteSpace(subject) && subject.Length > 0)
        {
            var firstLetter = subject[0].ToString();
            if (firstLetter != firstLetter.ToUpper())
            {
                // in combination with:
                // .UseFunctionInvocation(null, c =>
                // {
                //     c.IncludeDetailedErrors = true;
                // })
                // it will provide exact error to AI thus it has a chance to make a correction

                throw new Exception("Subject must start with an uppercase letter.");
            }
        }
        Console.WriteLine("Sending email...");
        Console.WriteLine($"""
                           To: {recipient}

                           Subject: {subject}

                           Body:
                            
                           {body}
                           """);
        Console.WriteLine("Email sent...");
        return Task.CompletedTask;
    }
}