using LibraryLending.Domain.Entities;
using LibraryLending.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Data;

public class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options) { }

    public DbSet<Book> Books { get; set; } = null!;
    public DbSet<Patron> Patrons { get; set; } = null!;
    public DbSet<Loan> Loans { get; set; } = null!;
    public DbSet<BookReservation> BookReservations { get; set; } = null!;
    public DbSet<Hold> Holds { get; set; } = null!;
    public DbSet<ReservationHistory> ReservationHistory { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure table names to snake_case
        modelBuilder.Entity<Book>().ToTable("books");
        modelBuilder.Entity<Patron>().ToTable("patrons");
        modelBuilder.Entity<Loan>().ToTable("loans");
        modelBuilder.Entity<BookReservation>().ToTable("book_reservations");
        modelBuilder.Entity<Hold>().ToTable("holds");
        modelBuilder.Entity<ReservationHistory>().ToTable("reservation_history");

        // Configure Book entity
        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.Isbn)
                .HasColumnName("isbn")
                .HasMaxLength(17)
                .IsRequired()
                .HasConversion(
                    isbn => isbn.Value,
                    value => Isbn.Create(value));

            entity.Property(e => e.Title)
                .HasColumnName("title")
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(e => e.Author)
                .HasColumnName("author")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.TotalCopies)
                .HasColumnName("total_copies")
                .IsRequired();

            entity.Property(e => e.AvailableCopies)
                .HasColumnName("available_copies")
                .IsRequired();

            entity.Property(e => e.RowVersion)
                .HasColumnName("row_version")
                .IsConcurrencyToken()
                .ValueGeneratedOnAddOrUpdate();

            entity.HasIndex(e => e.Isbn).IsUnique();
        });

        // Configure Patron entity
        modelBuilder.Entity<Patron>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");

            entity.Property(e => e.FullName)
                .HasColumnName("full_name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Email)
                .HasColumnName("email")
                .HasMaxLength(320)
                .IsRequired()
                .HasConversion(
                    email => email.Value,
                    value => Email.Create(value));

            entity.Property(e => e.Active)
                .HasColumnName("active")
                .IsRequired();

            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Configure Loan entity
        modelBuilder.Entity<Loan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");

            entity.Property(e => e.BookId)
                .HasColumnName("book_id")
                .IsRequired();

            entity.Property(e => e.PatronId)
                .HasColumnName("patron_id")
                .IsRequired();

            entity.Property(e => e.LoanedAt)
                .HasColumnName("loaned_at")
                .IsRequired();

            entity.Property(e => e.DueAt)
                .HasColumnName("due_at")
                .IsRequired();

            entity.Property(e => e.ReturnedAt)
                .HasColumnName("returned_at");

            // Configure relationships
            entity.HasOne(e => e.Book)
                .WithMany()
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Patron)
                .WithMany()
                .HasForeignKey(e => e.PatronId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.BookId);
            entity.HasIndex(e => e.PatronId);
            entity.HasIndex(e => new { e.PatronId, e.ReturnedAt });
        });

        // Configure BookReservation entity
        modelBuilder.Entity<BookReservation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");

            entity.Property(e => e.BookId)
                .HasColumnName("book_id")
                .IsRequired();

            entity.Property(e => e.PatronId)
                .HasColumnName("patron_id")
                .IsRequired();

            entity.Property(e => e.ReservedAt)
                .HasColumnName("reserved_at")
                .IsRequired();

            entity.Property(e => e.QueuePosition)
                .HasColumnName("queue_position")
                .IsRequired();

            entity.Property(e => e.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .IsRequired();

            entity.Property(e => e.CancelledAt)
                .HasColumnName("cancelled_at");

            entity.Property(e => e.FulfilledAt)
                .HasColumnName("fulfilled_at");

            // Configure relationships
            entity.HasOne(e => e.Book)
                .WithMany()
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Patron)
                .WithMany()
                .HasForeignKey(e => e.PatronId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.BookId);
            entity.HasIndex(e => e.PatronId);
            entity.HasIndex(e => new { e.BookId, e.Status, e.QueuePosition });
            entity.HasIndex(e => new { e.PatronId, e.BookId, e.Status });
        });

        // Configure Hold entity
        modelBuilder.Entity<Hold>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");

            entity.Property(e => e.BookId)
                .HasColumnName("book_id")
                .IsRequired();

            entity.Property(e => e.PatronId)
                .HasColumnName("patron_id")
                .IsRequired();

            entity.Property(e => e.ReservationId)
                .HasColumnName("reservation_id");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();

            entity.Property(e => e.ExpiresAt)
                .HasColumnName("expires_at")
                .IsRequired();

            entity.Property(e => e.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .IsRequired();

            entity.Property(e => e.ClaimedAt)
                .HasColumnName("claimed_at");

            entity.Property(e => e.ExpiredAt)
                .HasColumnName("expired_at");

            // Configure relationships
            entity.HasOne(e => e.Book)
                .WithMany()
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Patron)
                .WithMany()
                .HasForeignKey(e => e.PatronId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Reservation)
                .WithMany()
                .HasForeignKey(e => e.ReservationId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => e.BookId);
            entity.HasIndex(e => e.PatronId);
            entity.HasIndex(e => new { e.PatronId, e.BookId, e.Status });
            entity.HasIndex(e => new { e.Status, e.ExpiresAt });
        });

        // Configure ReservationHistory entity
        modelBuilder.Entity<ReservationHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");

            entity.Property(e => e.BookId)
                .HasColumnName("book_id")
                .IsRequired();

            entity.Property(e => e.PatronId)
                .HasColumnName("patron_id")
                .IsRequired();

            entity.Property(e => e.ReservationId)
                .HasColumnName("reservation_id");

            entity.Property(e => e.HoldId)
                .HasColumnName("hold_id");

            entity.Property(e => e.EventType)
                .HasColumnName("event_type")
                .HasConversion<string>()
                .IsRequired();

            entity.Property(e => e.OccurredAt)
                .HasColumnName("occurred_at")
                .IsRequired();

            entity.Property(e => e.Details)
                .HasColumnName("details")
                .HasMaxLength(1000);

            // Configure relationships
            entity.HasOne(e => e.Book)
                .WithMany()
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Patron)
                .WithMany()
                .HasForeignKey(e => e.PatronId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Reservation)
                .WithMany()
                .HasForeignKey(e => e.ReservationId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Hold)
                .WithMany()
                .HasForeignKey(e => e.HoldId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => e.BookId);
            entity.HasIndex(e => e.PatronId);
            entity.HasIndex(e => e.OccurredAt);
            entity.HasIndex(e => new { e.BookId, e.EventType, e.OccurredAt });
        });
    }
}