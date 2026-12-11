using System.Text;
using EduHub.Ch01.Domain;

Console.OutputEncoding = Encoding.UTF8;

const string Separator = "--------------------------------------------------";

Console.WriteLine("=== EduHub — Club & Event Management ===");
Console.WriteLine(Separator);

// 1. Tạo CLB "Tech Club"
var club = Club.Create("Tech Club", "Câu lạc bộ Công nghệ Thông tin — ĐH Đồng Tháp");
Console.WriteLine($"[CLB] {club.Name} | Mô tả: {club.Description} | Tối đa: {club.MaxMembers} TV");

// 2. Tạo 3 Member và thêm vào CLB
var m1 = Member.Create("Nguyễn Văn Lộc", "loc@student.dthu.edu.vn", "0024418946");
var m2 = Member.Create("Nguyễn Văn Khôi", "khoi@student.dthu.edu.vn", "0024418947");
var m3 = Member.Create("Lê Minh Anh", "anh@student.dthu.edu.vn", "0024418948");

club.AddMember(m1);
club.AddMember(m2);
club.AddMember(m3);

Console.WriteLine(Separator);
Console.WriteLine($"Danh sách thành viên ({club.Members.Count}/{club.MaxMembers}):");
foreach (var member in club.Members)
{
    Console.WriteLine($"  - {member.FullName} ({member.StudentId}) | {member.Email}");
}

// 3. Tạo sự kiện "Workshop AI", capacity = 50
var ev = Event.Create(club.Id, "Workshop AI", new DateTime(2026, 12, 20, 8, 30, 0), capacity: 50);
Console.WriteLine(Separator);
Console.WriteLine($"[Sự kiện] {ev.Title} | Thời gian: {ev.Date:dd/MM/yyyy HH:mm} | Sức chứa: {ev.Capacity}");

// 4. 2 Member đăng ký (kiểm tra HasCapacity) -> Pending -> Confirm()
var registrations = new List<Registration>();
foreach (var member in new[] { m1, m2 })
{
    if (!ev.HasCapacity(registrations.Count))
        throw new InvalidOperationException("Sự kiện đã hết chỗ.");

    var reg = Registration.Create(ev.Id, member.Id);
    reg.Confirm();
    registrations.Add(reg);
}

Console.WriteLine($"Đã đăng ký & xác nhận: {registrations.Count}/{ev.Capacity}");

// 5. 1 Member check-in
var checkIns = new List<CheckIn>();
var checkIn1 = CheckIn.Create(registrations[0], "Đến đúng giờ");
checkIns.Add(checkIn1);

Console.WriteLine(Separator);
Console.WriteLine($"[Check-in] {m1.FullName} lúc {checkIn1.CheckedInAt:HH:mm:ss} ({checkIn1.Note})");

// 6. In báo cáo tham dự
var attendanceRate = registrations.Count == 0 ? 0 : (double)checkIns.Count / registrations.Count * 100;
Console.WriteLine(Separator);
Console.WriteLine("=== BÁO CÁO THAM DỰ ===");
Console.WriteLine($"Sự kiện         : {ev.Title}");
Console.WriteLine($"Số đăng ký      : {registrations.Count}/{ev.Capacity}");
Console.WriteLine($"Số check-in     : {checkIns.Count}/{registrations.Count} ({attendanceRate:F0}%)");
Console.WriteLine("Chi tiết:");

var memberLookup = club.Members.ToDictionary(m => m.Id);
foreach (var reg in registrations)
{
    var member = memberLookup[reg.MemberId];
    var ci = checkIns.FirstOrDefault(c => c.RegistrationId == reg.Id);
    var status = ci is not null ? $"Đã check-in ({ci.CheckedInAt:HH:mm:ss})" : "Chưa check-in";
    Console.WriteLine($"  - {member.FullName} [{reg.Status}] -> {status}");
}

Console.WriteLine("\n✅ Demo complete!");