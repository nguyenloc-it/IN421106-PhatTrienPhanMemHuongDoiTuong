using EduHub.Ch02.Domain;

namespace EduHub.Ch02.Abstractions;

public enum NotificationChannel
{
    Email,
    Gmail,
    Yahoo,
    Sms,
    Slack
}

public interface IAppLogger
{
    void Log(string message);
}

public interface INotificationService
{
    void Send(string recipient, string message);
}

public interface INotificationServiceFactory
{
    INotificationService Create(NotificationChannel channel);
}

public interface IClubRepository
{
    void Add(Club club);
    Club? GetById(Guid id);
    IReadOnlyList<Club> GetAll();
}

public interface IMemberRepository
{
    void Add(Member member);
    IReadOnlyList<Member> GetByClubId(Guid clubId);
    int CountByClubId(Guid clubId);
}

public interface IReportStrategy
{
    string FormatName { get; }
    string Generate(IReadOnlyList<Club> clubs, Func<Guid, int> getMemberCount);
}

public interface IEventObserver
{
    void OnEventCreated(Event ev, Club club, IReadOnlyList<Member> clubMembers);
}