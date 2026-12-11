using EduHub.Ch02.Abstractions;
using EduHub.Ch02.Domain;

namespace EduHub.Ch02.Services;

public class ClubService(
    IClubRepository clubRepo,
    IMemberRepository memberRepo,
    INotificationServiceFactory notificationFactory,
    IAppLogger logger)
{
    public Club CreateClub(string name, string description, string presidentEmail)
    {
        var club = Club.Create(name, description);
        clubRepo.Add(club);

        var channel = ResolveChannel(presidentEmail);
        notificationFactory.Create(channel)
            .Send(presidentEmail, $"Club '{club.Name}' has been created.");

        return club;
    }

    public Member AddMemberToClub(Guid clubId, string memberName, string email)
    {
        var club = clubRepo.GetById(clubId)
            ?? throw new InvalidOperationException("Club not found.");

        var currentCount = memberRepo.CountByClubId(clubId);
        if (!club.HasRoom(currentCount))
            throw new InvalidOperationException($"Club is full (max {Club.MaxMembers} members).");

        var member = new Member
        {
            Id = Guid.NewGuid(),
            Name = memberName,
            Email = email,
            ClubId = clubId
        };

        memberRepo.Add(member);
        logger.Log($"Member {memberName} joined {club.Name}");

        notificationFactory.Create(NotificationChannel.Email)
            .Send(email, $"Welcome {memberName} to {club.Name}!");
        notificationFactory.Create(NotificationChannel.Slack)
            .Send("#general", $"{memberName} joined {club.Name}");

        return member;
    }

    public IReadOnlyList<Club> GetAllClubs() => clubRepo.GetAll();

    private static NotificationChannel ResolveChannel(string email)
    {
        if (email.Contains("@gmail.com", StringComparison.OrdinalIgnoreCase))
            return NotificationChannel.Gmail;
        if (email.Contains("@yahoo.com", StringComparison.OrdinalIgnoreCase))
            return NotificationChannel.Yahoo;
        return NotificationChannel.Email;
    }
}

public class EventService(
    IClubRepository clubRepo,
    IMemberRepository memberRepo,
    IEnumerable<IEventObserver> observers)
{
    private readonly List<IEventObserver> _observers = observers.ToList();

    public void Subscribe(IEventObserver observer) => _observers.Add(observer);

    public Event CreateEvent(Guid clubId, string title, DateTime date)
    {
        var club = clubRepo.GetById(clubId)
            ?? throw new InvalidOperationException("Club not found.");

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            ClubId = clubId,
            Title = title,
            Date = date
        };

        var members = memberRepo.GetByClubId(clubId);
        foreach (var observer in _observers)
        {
            observer.OnEventCreated(ev, club, members);
        }

        return ev;
    }
}

public class ReportService(
    IClubRepository clubRepo,
    IMemberRepository memberRepo,
    IAppLogger logger)
{
    public string Generate(IReportStrategy strategy)
    {
        var clubs = clubRepo.GetAll();
        var output = strategy.Generate(clubs, clubId => memberRepo.CountByClubId(clubId));
        logger.Log($"Generated {strategy.FormatName} report for {clubs.Count} club(s).");
        return output;
    }
}