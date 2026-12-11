using EduHub.Ch02.Abstractions;
using EduHub.Ch02.Infrastructure;
using EduHub.Ch02.Patterns;
using EduHub.Ch02.Services;

// 1. Khởi tạo các phụ thuộc qua interface (DIP)
IAppLogger logger = new ConsoleAppLogger();
INotificationServiceFactory notificationFactory = new NotificationServiceFactory();

// Decorator: bọc InMemoryClubRepository bằng LoggingClubRepository
IClubRepository clubRepo = new LoggingClubRepository(new InMemoryClubRepository(), logger);
IMemberRepository memberRepo = new InMemoryMemberRepository();

// Observer: đăng ký EmailNotifier và LogNotifier cho EventService
var observers = new IEventObserver[]
{
    new EmailNotifier(notificationFactory.Create(NotificationChannel.Email)),
    new LogNotifier(logger)
};

// 2. Khởi tạo các Service (SRP)
var clubService = new ClubService(clubRepo, memberRepo, notificationFactory, logger);
var eventService = new EventService(clubRepo, memberRepo, observers);
var reportService = new ReportService(clubRepo, memberRepo, logger);

// 3. Demo chạy toàn bộ luồng
Console.WriteLine("=== 1. Tạo CLB & Thêm thành viên ===");
var club = clubService.CreateClub("Tech Club", "Câu lạc bộ công nghệ", "president@gmail.com");
var member = clubService.AddMemberToClub(club.Id, "Nguyễn Văn A", "a@student.dthu.edu.vn");

Console.WriteLine("\n=== 2. Tạo Sự kiện (Observer) ===");
var ev = eventService.CreateEvent(club.Id, "Workshop SOLID", new DateTime(2026, 11, 20));
ev.Register(member.Id);
ev.CheckIn(member.Id);

Console.WriteLine("\n=== 3. Xuất báo cáo Console (Strategy) ===");
Console.WriteLine(reportService.Generate(new ConsoleReportStrategy()));

Console.WriteLine("=== 4. Xuất báo cáo CSV (Strategy) ===");
Console.WriteLine(reportService.Generate(new CsvReportStrategy()));