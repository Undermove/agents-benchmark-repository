using System.Net.Http.Json;
using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities;

namespace LibraryLending.Infrastructure.Email;

public class HttpEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;

    public HttpEmailSender(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task SendOverdueNoticeAsync(Patron patron, Book book, Loan loan, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            to = patron.Email.Value,
            subject = $"Просроченная книга: {book.Title}",
            body = $"Здравствуйте, {patron.FullName}!\n\n" +
                   $"Книга \"{book.Title}\" (автор {book.Author}) должна была быть возвращена {loan.DueAt:yyyy-MM-dd}.\n" +
                   $"Пожалуйста, верните книгу в библиотеку.\n\n" +
                   $"Номер выдачи: {loan.Id}"
        };

        var response = await _httpClient.PostAsJsonAsync("/email/send", payload, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
