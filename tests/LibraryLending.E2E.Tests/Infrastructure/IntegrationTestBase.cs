using LibraryLending.Domain.Entities;
using LibraryLending.Domain.ValueObjects;
using LibraryLending.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LibraryLending.E2E.Tests.Infrastructure;

public abstract class IntegrationTestBase : IClassFixture<LibraryWebApplicationFactory>
{
    protected readonly LibraryWebApplicationFactory Factory;
    protected readonly HttpClient HttpClient;

    protected IntegrationTestBase(LibraryWebApplicationFactory factory)
    {
        Factory = factory;
        HttpClient = factory.CreateClient();
    }

    protected LibraryDbContext GetDbContext()
    {
        var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        return context;
    }

    protected async Task<(Book book, Patron patron, Loan loan)> CreateOverdueLoanAsync()
    {
        using var context = GetDbContext();

        // Create a book
        var book = new Book(
            Isbn.Create("978-0-123456-78-9"),
            "Test Book",
            "Test Author",
            totalCopies: 5);

        // Create a patron
        var patron = new Patron(
            "John Doe",
            Email.Create("john.doe@example.com"));

        // Create an overdue loan (loaned 20 days ago, due 6 days ago)
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        context.Books.Add(book);
        context.Patrons.Add(patron);
        context.Loans.Add(loan);

        await context.SaveChangesAsync();

        return (book, patron, loan);
    }

    protected async Task<(Book book, Patron patron, Loan loan)> CreateOverdueLoanWithFailingEmailAsync()
    {
        using var context = GetDbContext();

        // Create a book
        var book = new Book(
            Isbn.Create("978-0-123456-78-8"),
            "Test Book 2",
            "Test Author 2",
            totalCopies: 3);

        // Create a patron with email that will cause notification failure
        var patron = new Patron(
            "Jane Fail",
            Email.Create("jane.fail@example.com"));

        // Create an overdue loan (loaned 25 days ago, due 11 days ago)
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-25));

        context.Books.Add(book);
        context.Patrons.Add(patron);
        context.Loans.Add(loan);

        await context.SaveChangesAsync();

        return (book, patron, loan);
    }

    protected async Task<(Book book, Patron patron, Loan loan)> CreateOverdueLoanWithExceptionEmailAsync()
    {
        using var context = GetDbContext();

        // Create a book
        var book = new Book(
            Isbn.Create("978-0-123456-78-7"),
            "Test Book 3",
            "Test Author 3",
            totalCopies: 2);

        // Create a patron with email that will cause notification exception
        var patron = new Patron(
            "Bob Exception",
            Email.Create("bob.exception@example.com"));

        // Create an overdue loan (loaned 30 days ago, due 16 days ago)
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-30));

        context.Books.Add(book);
        context.Patrons.Add(patron);
        context.Loans.Add(loan);

        await context.SaveChangesAsync();

        return (book, patron, loan);
    }

    protected async Task CleanupDatabaseAsync()
    {
        using var context = GetDbContext();
        
        context.OverdueNotifications.RemoveRange(context.OverdueNotifications);
        context.Loans.RemoveRange(context.Loans);
        context.Books.RemoveRange(context.Books);
        context.Patrons.RemoveRange(context.Patrons);
        
        await context.SaveChangesAsync();
    }
}