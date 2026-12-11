namespace EduHub.Ch01.Domain;

public class CheckIn
{
    public Guid Id { get; private set; }
    public Guid RegistrationId { get; private set; }
    public DateTime CheckedInAt { get; private set; }
    public string? Note { get; private set; }

    private CheckIn() { }

    public static CheckIn Create(Registration registration, string? note = null)
    {
        ArgumentNullException.ThrowIfNull(registration);

        if (registration.Status != RegistrationStatus.Confirmed)
            throw new InvalidOperationException("Chỉ đơn đăng ký đã xác nhận (Confirmed) mới được check-in.");

        return new CheckIn
        {
            Id = Guid.NewGuid(),
            RegistrationId = registration.Id,
            CheckedInAt = DateTime.Now,
            Note = note?.Trim()
        };
    }
}