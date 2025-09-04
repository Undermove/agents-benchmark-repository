using MediatR;

namespace LibraryLending.Application.UseCases.Overdues.ScanOverdues;

public record ScanOverduesCommand(DateTime? AsOfUtc = null) : IRequest<int>;
