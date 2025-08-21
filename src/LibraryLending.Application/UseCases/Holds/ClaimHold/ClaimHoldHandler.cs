using LibraryLending.Application.DTOs;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Exceptions;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Holds.ClaimHold;

public class ClaimHoldHandler : IRequestHandler<ClaimHoldCommand, LoanDto>
{
    private readonly IHoldRepository _holdRepository;
    private readonly IBookRepository _bookRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IReservationHistoryRepository _historyRepository;

    public ClaimHoldHandler(
        IHoldRepository holdRepository,
        IBookRepository bookRepository,
        ILoanRepository loanRepository,
        IReservationHistoryRepository historyRepository)
    {
        _holdRepository = holdRepository;
        _bookRepository = bookRepository;
        _loanRepository = loanRepository;
        _historyRepository = historyRepository;
    }

    public async Task<LoanDto> Handle(ClaimHoldCommand request, CancellationToken cancellationToken)
    {
        // Находим активный hold для этого читателя и книги
        var hold = await _holdRepository.GetActiveHoldAsync(request.PatronId, request.BookId, cancellationToken);
        if (hold == null)
            throw new NoActiveHoldException(request.PatronId, request.BookId);

        // Получаем книгу
        var book = await _bookRepository.GetByIdAsync(request.BookId, cancellationToken);
        if (book == null)
            throw new ArgumentException($"Book with ID {request.BookId} not found.");

        // Помечаем hold как использованный
        hold.Claim();
        await _holdRepository.UpdateAsync(hold, cancellationToken);

        // Уменьшаем количество доступных копий
        book.LoanCopy();
        await _bookRepository.UpdateAsync(book, cancellationToken);

        // Создаем выдачу
        var loan = new Loan(request.BookId, request.PatronId, DateTime.UtcNow);
        await _loanRepository.AddAsync(loan, cancellationToken);

        // Записываем в историю
        var history = new ReservationHistory(
            request.BookId, 
            request.PatronId, 
            ReservationEventType.HoldClaimed, 
            hold.ReservationId, 
            hold.Id);
        await _historyRepository.AddAsync(history, cancellationToken);

        return new LoanDto(
            loan.Id,
            loan.BookId,
            loan.PatronId,
            loan.LoanedAt,
            loan.DueAt,
            loan.ReturnedAt,
            loan.IsReturned,
            loan.IsOverdue);
    }
}