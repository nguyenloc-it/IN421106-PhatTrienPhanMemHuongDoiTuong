using System.Security.Claims;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Infrastructure.BackgroundJobs;
using FreshFruitMS.Infrastructure.Authentication;
using FreshFruitMS.Infrastructure.Services;
using FreshFruitMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Quartz;

namespace FreshFruitMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<DataSeeder>();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));
        var quartzOptions = configuration.GetSection(QuartzScheduleOptions.SectionName)
            .Get<QuartzScheduleOptions>() ?? new QuartzScheduleOptions();
        if (quartzOptions.Enabled)
        {
            if (string.IsNullOrWhiteSpace(quartzOptions.DailyBatchExpiryCron))
            {
                throw new InvalidOperationException("Quartz:DailyBatchExpiryCron must be configured.");
            }

            var localTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() && quartzOptions.TimeZoneId == "Asia/Ho_Chi_Minh"
                    ? "SE Asia Standard Time"
                    : quartzOptions.TimeZoneId);
            services.AddQuartz(options =>
            {
                var jobKey = new JobKey("daily-batch-expiry");
                options.UsePersistentStore(store =>
                {
                    store.UsePostgres(connectionString);
                    store.UseSystemTextJsonSerializer();
                    if (quartzOptions.ProvisionSchema)
                    {
                        store.ProvisionSchema();
                    }
                });
                options.AddJob<DailyBatchExpiryJob>(job => job.WithIdentity(jobKey));
                options.AddTrigger(trigger => trigger
                    .ForJob(jobKey)
                    .WithIdentity("daily-batch-expiry-trigger")
                    .WithCronSchedule(quartzOptions.DailyBatchExpiryCron, schedule => schedule.InTimeZone(localTimeZone)));
            });
            services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        }

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IReportExportService, ReportExportService>();

        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT settings are not configured.");
        if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) ||
            System.Text.Encoding.UTF8.GetByteCount(jwtOptions.SigningKey) < 32)
        {
            throw new InvalidOperationException("JWT signing key must contain at least 256 bits.");
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime = true,
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.Name,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
            options.AddPolicy("ManageInventory", policy => policy.RequireRole("Admin", "Warehouse"));
            options.AddPolicy("OperatePosAndOrders", policy => policy.RequireRole("Admin", "Cashier"));
            options.AddPolicy("PackOrders", policy => policy.RequireRole("Admin", "Warehouse"));
            options.AddPolicy("ViewInventoryReports", policy => policy.RequireRole("Admin", "Warehouse"));
            options.AddPolicy("ViewExpiringBatches", policy =>
                policy.RequireRole("Admin", "Cashier", "Warehouse"));
        });

        return services;
    }
}
