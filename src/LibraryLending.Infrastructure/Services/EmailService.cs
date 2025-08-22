using LibraryLending.Domain.Services;

namespace LibraryLending.Infrastructure.Services;

public class EmailService : IEmailService
{
    public async Task<bool> SendEmailAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        try
        {
            // Simulate email sending with potential failures
            await Task.Delay(100, cancellationToken);
            
            // Simulate 10% failure rate for testing purposes
            var random = new Random();
            if (random.Next(1, 11) == 1)
            {
                throw new InvalidOperationException("Simulated email service failure");
            }

            // In a real implementation, this would integrate with an actual email service
            // like SendGrid, AWS SES, or SMTP
            Console.WriteLine($"Email sent to {to}: {subject}");
            
            return true;
        }
        catch
        {
            return false;
        }
    }
}