using System.Threading.Tasks;

namespace LibraryLending.Domain.Interfaces
{
    public interface IMailService
    {
        Task SendEmailAsync(string recipientEmail, string subject, string body);
    }
}
