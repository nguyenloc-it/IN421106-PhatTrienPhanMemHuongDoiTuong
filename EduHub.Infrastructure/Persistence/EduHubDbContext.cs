using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Infrastructure.Persistence;

public class EduHubDbContext(DbContextOptions<EduHubDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // TODO [Nhiệm vụ 1] Cấu hình bằng Fluent API:
        //  - Member: bảng "members"; StudentId (tối đa 20, bắt buộc, unique); FullName (150, bắt buộc);
        //            Email (200, bắt buộc, UNIQUE INDEX)
        //  - Club:   bảng "clubs"; Name (150, bắt buộc); Description (1000)
        //  - Event:  bảng "events"; Name (200, bắt buộc); Capacity có giá trị mặc định 100;
        //            khóa ngoại ClubId -> clubs.Id (xóa Club thì xóa Event)
        //  - Registration: bảng "registrations"; Status (20, bắt buộc); khóa ngoại MemberId, EventId;
        //            UNIQUE INDEX tổ hợp (MemberId, EventId) để một thành viên chỉ đăng ký một lần
        // Gợi ý: modelBuilder.Entity<Member>(b => { b.ToTable("members"); ... });

        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Member>(b =>
        {
            b.ToTable("members");
            b.HasKey(x => x.Id);

            b.Property(x => x.StudentId)
                .HasMaxLength(20)
                .IsRequired();
            b.HasIndex(x => x.StudentId)
                .IsUnique();

            b.Property(x => x.FullName)
                .HasMaxLength(150)
                .IsRequired();

            b.Property(x => x.Email)
                .HasMaxLength(200)
                .IsRequired();
            b.HasIndex(x => x.Email)
                .IsUnique();
        });

        modelBuilder.Entity<Club>(b =>
        {
            b.ToTable("clubs");
            b.HasKey(x => x.Id);

            b.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();

            b.Property(x => x.Description)
                .HasMaxLength(1000);
        });

        modelBuilder.Entity<Event>(b =>
        {
            b.ToTable("events");
            b.HasKey(x => x.Id);

            b.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            b.Property(x => x.Capacity)
                .HasDefaultValue(100);

            b.HasOne<Club>()
                .WithMany()
                .HasForeignKey(x => x.ClubId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Registration>(b =>
        {
            b.ToTable("registrations");
            b.HasKey(x => x.Id);

            b.Property(x => x.Status)
                .HasMaxLength(20)
                .IsRequired();

            b.HasOne<Member>()
                .WithMany()
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<Event>()
                .WithMany()
                .HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => new { x.MemberId, x.EventId })
                .IsUnique();
        });
    }

    // TODO [Nhiệm vụ 1] Seed: 3 câu lạc bộ, 2 sự kiện (một sự kiện sức chứa 2 để demo "đầy"), 3 thành viên.
    // Chỉ seed khi bảng Clubs còn trống (chạy lại nhiều lần không bị nhân đôi).
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await Clubs.AnyAsync(ct))
            return;

        var clubs = new List<Club>
        {
            Club.Create("CLB Lập trình & Phần mềm", "Chia sẻ kiến thức phát triển phần mềm và thuật toán."),
            Club.Create("CLB Tiếng Anh Giao tiếp", "Luyện kỹ năng thuyết trình và giao tiếp tiếng Anh."),
            Club.Create("CLB Tình nguyện Sinh viên", "Tổ chức các hoạt động cộng đồng và thiện nguyện.")
        };

        await Clubs.AddRangeAsync(clubs, ct);
        await SaveChangesAsync(ct);

        var events = new List<Event>
        {
            Event.Create(
                "Workshop Clean Architecture & EF Core",
                clubs[0].Id,
                DateTime.UtcNow.AddDays(7),
                2,
                "Thực hành EF Core và PostgreSQL",
                "Phòng B1.201"),
            Event.Create(
                "English Speaking Night",
                clubs[1].Id,
                DateTime.UtcNow.AddDays(14),
                50,
                "Giao lưu tiếng Anh chủ đề công nghệ",
                "Hội trường A")
        };

        var members = new List<Member>
        {
            Member.Create("0024410001", "Nguyễn Văn An", "an.nv@student.edu.vn"),
            Member.Create("0024410002", "Trần Thị Bình", "binh.tt@student.edu.vn"),
            Member.Create("0024410003", "Lê Hoàng Cường", "cuong.lh@student.edu.vn")
        };

        await Events.AddRangeAsync(events, ct);
        await Members.AddRangeAsync(members, ct);
        await SaveChangesAsync(ct);
    }
}