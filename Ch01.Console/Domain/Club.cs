namespace EduHub.Ch01.Domain;

public class Club
{
    public const int DefaultMaxMembers = 50;

    private readonly List<Member> _members = new();

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int MaxMembers { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public IReadOnlyList<Member> Members => _members.AsReadOnly();

    private Club() { }

    public static Club Create(string name, string description, int maxMembers = DefaultMaxMembers)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tên CLB không được để trống.", nameof(name));
        if (name.Trim().Length > 100)
            throw new ArgumentException("Tên CLB không được vượt quá 100 ký tự.", nameof(name));
        if (maxMembers <= 0)
            throw new ArgumentException("Sức chứa tối đa phải lớn hơn 0.", nameof(maxMembers));

        return new Club
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            MaxMembers = maxMembers,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
    }

    public void AddMember(Member member)
    {
        ArgumentNullException.ThrowIfNull(member);

        if (!IsActive)
            throw new InvalidOperationException("CLB đã ngừng hoạt động.");
        if (_members.Count >= MaxMembers)
            throw new InvalidOperationException($"CLB đã đạt sức chứa tối đa ({MaxMembers} thành viên).");
        if (_members.Any(m => m.Id == member.Id))
            throw new InvalidOperationException("Thành viên này đã có trong CLB.");

        _members.Add(member);
    }

    public void Deactivate() => IsActive = false;
}