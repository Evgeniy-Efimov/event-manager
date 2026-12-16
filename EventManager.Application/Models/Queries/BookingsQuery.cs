using EventManager.Application.Constants;
using EventManager.Domain.Enums;

namespace EventManager.Application.Models.Queries;

public record BookingsQuery(
    int Page = PaginationConstants.DefaultPage,
    int PageSize = PaginationConstants.DefaultPageSize,
    Guid? UserId = null,
    BookingStatus[]? Statuses = null,
    DateTime? EventStartAtAfter = null
);
