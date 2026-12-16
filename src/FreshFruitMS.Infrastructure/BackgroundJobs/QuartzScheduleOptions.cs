namespace FreshFruitMS.Infrastructure.BackgroundJobs;

public sealed class QuartzScheduleOptions
{
    public const string SectionName = "Quartz";

    public string DailyBatchExpiryCron { get; set; } = "0 0 0 * * ?";
    public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";
    public bool ProvisionSchema { get; set; }
    public bool Enabled { get; set; } = true;
}
