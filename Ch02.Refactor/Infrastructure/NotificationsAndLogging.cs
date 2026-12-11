using EduHub.Ch02.Abstractions;

namespace EduHub.Ch02.Infrastructure;

public class ConsoleAppLogger : IAppLogger
{
    public void Log(string message) =>
        Console.WriteLine($"[LOG {DateTime.Now:HH:mm:ss}] {message}");
}

public class FileAppLogger(string filePath = "club-log.txt") : IAppLogger
{
    public void Log(string message) =>
        File.AppendAllText(filePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
}

public class GmailNotificationService : INotificationService
{
    public void Send(string recipient, string message) =>
        Console.WriteLine($"[Gmail] To {recipient}: {message}");
}

public class YahooNotificationService : INotificationService
{
    public void Send(string recipient, string message) =>
        Console.WriteLine($"[Yahoo] To {recipient}: {message}");
}

public class GenericEmailNotificationService : INotificationService
{
    public void Send(string recipient, string message) =>
        Console.WriteLine($"[Email] To {recipient}: {message}");
}

public class SmsNotificationService : INotificationService
{
    public void Send(string recipient, string message) =>
        Console.WriteLine($"[SMS] To {recipient}: {message}");
}

public class SlackNotificationService : INotificationService
{
    public void Send(string recipient, string message) =>
        Console.WriteLine($"[Slack] To {recipient}: {message}");
}

/// <summary>Factory Pattern: tạo INotificationService theo NotificationChannel.</summary>
public class NotificationServiceFactory : INotificationServiceFactory
{
    public INotificationService Create(NotificationChannel channel) => channel switch
    {
        NotificationChannel.Gmail => new GmailNotificationService(),
        NotificationChannel.Yahoo => new YahooNotificationService(),
        NotificationChannel.Sms => new SmsNotificationService(),
        NotificationChannel.Slack => new SlackNotificationService(),
        _ => new GenericEmailNotificationService()
    };
}