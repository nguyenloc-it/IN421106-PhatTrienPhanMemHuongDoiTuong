namespace EduHub.Ch01.Domain;

public class Member
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string StudentId { get; private set; } = string.Empty;
    public DateTime JoinedAt { get; private set; }

    private Member() { }

    public static Member Create(string fullName, string email, string studentId)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Họ tên thành viên không được để trống.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Email không hợp lệ.", nameof(email));
        if (string.IsNullOrWhiteSpace(studentId))
            throw new ArgumentException("MSSV không được để trống.", nameof(studentId));

        return new Member
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            StudentId = studentId.Trim(),
            JoinedAt = DateTime.Now
        };
    }

    public void UpdateEmail(string newEmail)
    {
        if (string.IsNullOrWhiteSpace(newEmail) || !newEmail.Contains('@'))
            throw new ArgumentException("Email mới không hợp lệ.", nameof(newEmail));

        Email = newEmail.Trim();
    }
}