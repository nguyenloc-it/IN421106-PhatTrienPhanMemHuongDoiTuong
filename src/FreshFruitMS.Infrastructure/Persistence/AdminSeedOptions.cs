namespace FreshFruitMS.Infrastructure.Persistence;

public sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";

    public string Username { get; set; } = "admin";
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = "FreshFruit Administrator";
}
