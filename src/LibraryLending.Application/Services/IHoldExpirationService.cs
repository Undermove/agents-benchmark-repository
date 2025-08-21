namespace LibraryLending.Application.Services;

public interface IHoldExpirationService
{
    Task ProcessExpiredHoldsAsync(CancellationToken cancellationToken = default);
}