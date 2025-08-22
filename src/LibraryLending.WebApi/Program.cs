using FluentValidation;
using LibraryLending.Application.Services;
using LibraryLending.Application.UseCases.Books.AddBook;
using LibraryLending.Application.UseCases.Books.GetBooks;
using LibraryLending.Application.UseCases.Loans.LoanBook;
using LibraryLending.Application.UseCases.Loans.ReturnBook;
using LibraryLending.Application.UseCases.Patrons.GetPatron;
using LibraryLending.Application.UseCases.Patrons.RegisterPatron;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.BackgroundServices;
using LibraryLending.Infrastructure.Data;
using LibraryLending.Infrastructure.Repositories;
using LibraryLending.Infrastructure.Services;
using LibraryLending.WebApi.Middleware;
using MediatR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add MediatR
builder.Services.AddMediatR(typeof(RegisterPatronCommand).Assembly);

// Add FluentValidation
builder.Services.AddValidatorsFromAssembly(typeof(RegisterPatronValidator).Assembly);

// Add Entity Framework
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrEmpty(connectionString))
{
    builder.Services.AddDbContext<LibraryDbContext>(options =>
        options.UseInMemoryDatabase("LibraryLendingDb"));
}
else
{
    builder.Services.AddDbContext<LibraryDbContext>(options =>
        options.UseNpgsql(connectionString));
}

// Add repositories
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IPatronRepository, PatronRepository>();
builder.Services.AddScoped<ILoanRepository, LoanRepository>();
builder.Services.AddScoped<IOverdueNotificationRepository, OverdueNotificationRepository>();

// Add notification services
builder.Services.AddScoped<IOverdueNotificationService, OverdueNotificationService>();
builder.Services.AddHttpClient<IEmailService, EmailService>();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

// Add background service
builder.Services.AddHostedService<OverdueNotificationBackgroundService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    
    // Seed data
    await SeedDataAsync(app);
}

if (app.Environment.IsEnvironment("Testing"))
{
    // Ensure database is created for tests but don't seed
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    await context.Database.EnsureCreatedAsync();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.MapControllers();

app.Run();

static async Task SeedDataAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    
    if (!context.Books.Any())
    {
        var book1 = new LibraryLending.Domain.Entities.Book(
            LibraryLending.Domain.ValueObjects.Isbn.Create("9780134685991"),
            "Effective Java",
            "Joshua Bloch",
            3);
            
        var book2 = new LibraryLending.Domain.Entities.Book(
            LibraryLending.Domain.ValueObjects.Isbn.Create("9780135166307"),
            "Clean Code",
            "Robert C. Martin",
            2);
            
        context.Books.AddRange(book1, book2);
    }
    
    if (!context.Patrons.Any())
    {
        var patron = new LibraryLending.Domain.Entities.Patron(
            "John Doe",
            LibraryLending.Domain.ValueObjects.Email.Create("john.doe@example.com"));
            
        context.Patrons.Add(patron);
    }
    
    await context.SaveChangesAsync();
}

public partial class Program { }
