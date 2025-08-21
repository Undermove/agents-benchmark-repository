using FluentValidation;

namespace LibraryLending.Application.UseCases.Reservations.ReserveBook;

public class ReserveBookValidator : AbstractValidator<ReserveBookCommand>
{
    public ReserveBookValidator()
    {
        RuleFor(x => x.BookId)
            .NotEmpty()
            .WithMessage("Book ID is required.");

        RuleFor(x => x.PatronId)
            .NotEmpty()
            .WithMessage("Patron ID is required.");
    }
}