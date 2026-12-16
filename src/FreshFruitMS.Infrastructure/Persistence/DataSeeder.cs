using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FreshFruitMS.Infrastructure.Persistence;

public sealed class DataSeeder
{
    private static readonly string[] DefaultCategories =
    [
        "Trái cây Nội địa",
        "Trái cây Nhập khẩu",
        "Trái cây Hữu cơ",
        "Giỏ quà tặng",
        "Trái cây cắt sẵn"
    ];

    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly AdminSeedOptions _adminSeedOptions;

    public DataSeeder(
        AppDbContext dbContext,
        IPasswordHasher passwordHasher,
        IOptions<AdminSeedOptions> adminSeedOptions)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _adminSeedOptions = adminSeedOptions.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var existingNames = await _dbContext.Categories
            .Select(category => category.Name)
            .ToListAsync(cancellationToken);

        var existingCategoryNames = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingCategories = DefaultCategories
            .Where(name => !existingCategoryNames.Contains(name))
            .Select(name => new Category { Name = name })
            .ToArray();

        var adminUsername = _adminSeedOptions.Username.Trim();
        var adminExists = await _dbContext.Users
            .AnyAsync(user => user.Username.ToLower() == adminUsername.ToLower(), cancellationToken);

        if (!adminExists)
        {
            if (string.IsNullOrWhiteSpace(_adminSeedOptions.Password))
            {
                throw new InvalidOperationException(
                    "AdminSeed:Password must be set using User Secrets or an environment variable before development seeding.");
            }

            _dbContext.Users.Add(new User
            {
                Username = adminUsername,
                PasswordHash = _passwordHasher.Hash(_adminSeedOptions.Password),
                FullName = _adminSeedOptions.FullName,
                Role = UserRole.Admin,
                IsActive = true
            });
        }

        if (missingCategories.Length > 0)
        {
            await _dbContext.Categories.AddRangeAsync(missingCategories, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
