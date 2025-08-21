using LibraryLending.Application.DTOs;
using MediatR;

namespace LibraryLending.Application.UseCases.Holds.ClaimHold;

public record ClaimHoldCommand(
    Guid BookId,
    Guid PatronId) : IRequest<LoanDto>;