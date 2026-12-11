using System.Text;
using EduHub.Ch02.Abstractions;
using EduHub.Ch02.Domain;

namespace EduHub.Ch02.Patterns;

// ── Strategy Pattern ────────────────────────────────────────────────────────

public class ConsoleReportStrategy : IReportStrategy
{
    public string FormatName => "Console";

    public string Generate(IReadOnlyList<Club> clubs, Func<Guid, int> getMemberCount)
    {
        var sb = new StringBuilder();
        foreach (var club in clubs)
        {
            sb.AppendLine($"Club: {club.Name} | Members: {getMemberCount(club.Id)}");
        }
        return sb.ToString();
    }
}

public class CsvReportStrategy : IReportStrategy
{
    public string FormatName => "CSV";

    public string Generate(IReadOnlyList<Club> clubs, Func<Guid, int> getMemberCount)
    {
        var sb = new StringBuilder();
        sb.AppendLine("ClubId,ClubName,MemberCount");
        foreach (var club in clubs)
        {
            sb.AppendLine($"{club.Id},\"{club.Name}\",{getMemberCount(club.Id)}");
        }
        return sb.ToString();
    }
}

// ── Observer Pattern ────────────────────────────────────────────────────────

public class EmailNotifier(INotificationService notificationService) : IEventObserver
{
    public void OnEventCreated(Event ev, Club club, IReadOnlyList<Member> clubMembers)
    {
        foreach (var member in clubMembers)
        {
            notificationService.Send(member.Email, $"New event '{ev.Title}' at {club.Name} on {ev.Date:yyyy-MM-dd}");
        }
    }
}

public class LogNotifier(IAppLogger logger) : IEventObserver
{
    public void OnEventCreated(Event ev, Club club, IReadOnlyList<Member> clubMembers)
    {
        logger.Log($"Event created: '{ev.Title}' for club '{club.Name}' (notified {clubMembers.Count} member(s))");
    }
}