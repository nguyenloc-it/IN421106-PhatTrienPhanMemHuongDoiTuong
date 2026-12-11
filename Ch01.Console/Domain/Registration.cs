namespace EduHub.Ch01.Domain;

public enum RegistrationStatus
{
    Pending,
    Confirmed,
    Cancelled
}

public class Registration
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid MemberId { get; private set; }
    public RegistrationStatus Status { get; private set; }
    public DateTime RegisteredAt { get; private set; }

    private Registration() { }

    public static Registration Create(Guid eventId, Guid memberId)
    {
        if (eventId == Guid.Empty)
            throw new ArgumentException("EventId không hợp lệ.", nameof(eventId));
        if (memberId == Guid.Empty)
            throw new ArgumentException("MemberId không hợp lệ.", nameof(memberId));

        return new Registration
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            MemberId = memberId,
            Status = RegistrationStatus.Pending,
            RegisteredAt = DateTime.Now
        };
    }

    public void Confirm()
    {
        if (Status == RegistrationStatus.Cancelled)
            throw new InvalidOperationException("Không thể xác nhận đơn đăng ký đã hủy.");

        Status = RegistrationStatus.Confirmed;
    }

    public void Cancel()
    {
        Status = RegistrationStatus.Cancelled;
    }
}