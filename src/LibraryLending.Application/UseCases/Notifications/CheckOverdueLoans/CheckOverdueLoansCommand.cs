using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

public record CheckOverdueLoansCommand() : IRequest<CheckOverdueLoansResult>;