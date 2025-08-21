using LibraryLending.Domain.Events;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using MediatR;

namespace LibraryLending.Application.UseCases.Loans.ReturnBook;

public class ReturnBookHandler : IRequestHandler<ReturnBookCommand>
{
    private readonly ILoanRepository _loanRepository;
    private readonly IBookRepository _bookRepository;
    private readonly IReservationService _reservationService;
    private readonly IMediator _mediator;

    public ReturnBookHandler(
        ILoanRepository loanRepository, 
        IBookRepository bookRepository,
        IReservationService reservationService,
        IMediator mediator)
    {
        _loanRepository = loanRepository;
        _bookRepository = bookRepository;
        _reservationService = reservationService;
        _mediator = mediator;
    }

    public async Task<Unit> Handle(ReturnBookCommand request, CancellationToken cancellationToken)
    {
        var loan = await _loanRepository.GetByIdAsync(request.LoanId, cancellationToken)
            ?? throw new ArgumentException($"Loan with ID {request.LoanId} not found.");

        var book = await _bookRepository.GetByIdAsync(loan.BookId, cancellationToken)
            ?? throw new InvalidOperationException($"Book with ID {loan.BookId} not found.");

        // This will throw LoanAlreadyReturnedException if already returned
        loan.Return(DateTime.UtcNow);
        book.ReturnCopy();

        await _loanRepository.UpdateAsync(loan, cancellationToken);
        await _bookRepository.UpdateAsync(book, cancellationToken);

        // Публикуем событие возврата книги
        var bookReturnedEvent = new BookReturnedDomainEvent(loan.BookId, loan.PatronId, loan.Id);
        await _mediator.Publish(bookReturnedEvent, cancellationToken);

        // Обрабатываем автопредоставление через резервирование
        var hold = await _reservationService.ProcessBookReturnAsync(loan.BookId, cancellationToken);
        
        // Если создан hold, публикуем соответствующие события
        if (hold != null)
        {
            var events = await _reservationService.GetPendingEventsAsync(cancellationToken);
            foreach (var domainEvent in events)
            {
                await _mediator.Publish(domainEvent, cancellationToken);
            }
            await _reservationService.ClearPendingEventsAsync(cancellationToken);
        }
        
        return Unit.Value;
    }
}