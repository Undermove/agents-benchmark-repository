using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Events;
using LibraryLending.Domain.Exceptions;
using LibraryLending.Domain.Repositories;

namespace LibraryLending.Domain.Services;

public class ReservationService : IReservationService
{
    private readonly IBookRepository _bookRepository;
    private readonly IBookReservationRepository _reservationRepository;
    private readonly IHoldRepository _holdRepository;
    private readonly IReservationHistoryRepository _historyRepository;
    private readonly List<IDomainEvent> _pendingEvents = new();

    public ReservationService(
        IBookRepository bookRepository,
        IBookReservationRepository reservationRepository,
        IHoldRepository holdRepository,
        IReservationHistoryRepository historyRepository)
    {
        _bookRepository = bookRepository;
        _reservationRepository = reservationRepository;
        _holdRepository = holdRepository;
        _historyRepository = historyRepository;
    }

    public async Task<BookReservation> CreateReservationAsync(Guid bookId, Guid patronId, CancellationToken cancellationToken = default)
    {
        var book = await _bookRepository.GetByIdAsync(bookId, cancellationToken);
        if (book == null)
            throw new ArgumentException($"Book with ID {bookId} not found.");

        // Проверяем, доступна ли книга
        if (book.IsAvailable)
            throw new BookAlreadyAvailableException(bookId);

        // Проверяем, нет ли уже активного резерва у этого читателя на эту книгу
        var existingReservation = await _reservationRepository.GetActiveReservationAsync(patronId, bookId, cancellationToken);
        if (existingReservation != null)
            throw new PatronAlreadyHasReservationException(patronId, bookId);

        // Получаем следующую позицию в очереди
        var queuePosition = await _reservationRepository.GetQueuePositionAsync(bookId, cancellationToken);

        var reservation = new BookReservation(bookId, patronId, queuePosition + 1);
        await _reservationRepository.AddAsync(reservation, cancellationToken);

        // Записываем в историю
        var history = new ReservationHistory(bookId, patronId, ReservationEventType.ReservationCreated, reservation.Id);
        await _historyRepository.AddAsync(history, cancellationToken);

        return reservation;
    }

    public async Task<Hold?> ProcessBookReturnAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        // Получаем первого в очереди
        var reservations = await _reservationRepository.GetActiveReservationsForBookAsync(bookId, cancellationToken);
        var nextReservation = reservations.OrderBy(r => r.QueuePosition).FirstOrDefault();

        if (nextReservation == null)
        {
            // Очередь пуста, книга становится доступной
            return null;
        }

        // Создаем hold для первого в очереди
        var hold = new Hold(bookId, nextReservation.PatronId, nextReservation.Id);
        await _holdRepository.AddAsync(hold, cancellationToken);

        // Помечаем резервирование как выполненное
        nextReservation.Fulfill();
        await _reservationRepository.UpdateAsync(nextReservation, cancellationToken);

        // Обновляем позиции в очереди
        await _reservationRepository.UpdateQueuePositionsAsync(bookId, cancellationToken);

        // Записываем в историю
        var history = new ReservationHistory(bookId, nextReservation.PatronId, ReservationEventType.HoldGranted, nextReservation.Id, hold.Id);
        await _historyRepository.AddAsync(history, cancellationToken);

        // Добавляем событие
        _pendingEvents.Add(new HoldGrantedDomainEvent(hold.Id, bookId, nextReservation.PatronId, nextReservation.Id));

        return hold;
    }

    public async Task<Hold?> ProcessExpiredHoldAsync(Guid holdId, CancellationToken cancellationToken = default)
    {
        var hold = await _holdRepository.GetByIdAsync(holdId, cancellationToken);
        if (hold == null || !hold.IsActive)
            return null;

        // Помечаем hold как истекший
        hold.Expire();
        await _holdRepository.UpdateAsync(hold, cancellationToken);

        // Записываем в историю
        var history = new ReservationHistory(hold.BookId, hold.PatronId, ReservationEventType.HoldExpired, hold.ReservationId, hold.Id);
        await _historyRepository.AddAsync(history, cancellationToken);

        // Добавляем событие
        _pendingEvents.Add(new HoldExpiredDomainEvent(hold.Id, hold.BookId, hold.PatronId));

        // Пытаемся передать право следующему в очереди
        return await ProcessBookReturnAsync(hold.BookId, cancellationToken);
    }

    public async Task<IEnumerable<IDomainEvent>> GetPendingEventsAsync(CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(_pendingEvents.ToList());
    }

    public async Task ClearPendingEventsAsync(CancellationToken cancellationToken = default)
    {
        _pendingEvents.Clear();
        await Task.CompletedTask;
    }
}