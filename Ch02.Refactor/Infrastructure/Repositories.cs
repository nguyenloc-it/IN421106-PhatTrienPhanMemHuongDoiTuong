using EduHub.Ch02.Abstractions;
using EduHub.Ch02.Domain;

namespace EduHub.Ch02.Infrastructure;

public class InMemoryClubRepository : IClubRepository
{
    private readonly List<Club> _clubs = new();

    public void Add(Club club) => _clubs.Add(club);

    public Club? GetById(Guid id) => _clubs.FirstOrDefault(c => c.Id == id);

    public IReadOnlyList<Club> GetAll() => _clubs.AsReadOnly();
}

public class InMemoryMemberRepository : IMemberRepository
{
    private readonly List<Member> _members = new();

    public void Add(Member member) => _members.Add(member);

    public IReadOnlyList<Member> GetByClubId(Guid clubId) =>
        _members.Where(m => m.ClubId == clubId).ToList();

    public int CountByClubId(Guid clubId) =>
        _members.Count(m => m.ClubId == clubId);
}

/// <summary>Decorator Pattern: bọc IClubRepository để tự động ghi log mỗi lần truy cập.</summary>
public class LoggingClubRepository(IClubRepository inner, IAppLogger logger) : IClubRepository
{
    public void Add(Club club)
    {
        inner.Add(club);
        logger.Log($"Club created: {club.Name} ({club.Id})");
    }

    public Club? GetById(Guid id)
    {
        logger.Log($"Fetching club by id: {id}");
        return inner.GetById(id);
    }

    public IReadOnlyList<Club> GetAll()
    {
        var clubs = inner.GetAll();
        logger.Log($"Fetched {clubs.Count} club(s)");
        return clubs;
    }
}