using FluentValidation;

namespace LibraryLending.Application.UseCases.Holds.ClaimHold;

public class ClaimHoldValidator : AbstractValidator<ClaimHoldCommand>
{
    public ClaimHoldValidator()
    {
        RuleFor(x => x.BookId)
            .NotEmpty()
            .WithMessage("Book ID is required.");

        RuleFor(x => x.PatronId)
            .NotEmpty()
            .WithMessage("Patron ID is required.");
    }
}