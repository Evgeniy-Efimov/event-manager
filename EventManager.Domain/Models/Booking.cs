using EventManager.Domain.Enums;
using EventManager.Domain.Models.Exceptions;

namespace EventManager.Domain.Models;

public class Booking : BaseEntity
{
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;
    public BookingStatus Status { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    private Booking() { }

    public Booking(
        Guid eventId,
        BookingStatus status,
        Guid userId,
        DateTime? processedAt = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        Guid? id = null) : base(id, createdAt, updatedAt)
    {
        EventId = eventId;
        Status = status;
        UserId = userId;
        ProcessedAt = processedAt;
    }

    public void Confirm(DateTime updatedAt) => ChangeStatus(updatedAt, BookingStatus.Confirmed);

    public void Reject(DateTime updatedAt) => ChangeStatus(updatedAt, BookingStatus.Rejected);

    public void Cancel(DateTime updatedAt) => ChangeStatus(updatedAt, BookingStatus.Cancelled);

    private void ChangeStatus(DateTime updatedAt, BookingStatus status)
    {
        if (Status == status)
            throw new ValidationException(nameof(Status), $"Booking already in status '{status}'");

        Status = status;
        UpdatedAt = updatedAt;

        if (status == BookingStatus.Confirmed || status == BookingStatus.Rejected)
        {
            ProcessedAt = updatedAt;
        }
    }
}
