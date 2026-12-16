using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Infrastructure.Authentication;
using FreshFruitMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;

namespace FreshFruitMS.IntegrationTests;

public sealed class FreshFruitApiIntegrationTests : IAsyncLifetime
{
    private const string IntegrationJwtKey =
        "integration-only-test-signing-key-abcdefghijklmnopqrstuvwxyz-0123456789";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17")
        .WithDatabase("freshfruitms_tests")
        .WithUsername("freshfruit_test")
        .WithPassword("integration-test-password")
        .Build();

    private FreshFruitWebApplicationFactory? _factory;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = new FreshFruitWebApplicationFactory(_postgres.GetConnectionString());
        using var client = _factory.CreateClient();
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwtOptions = scope.ServiceProvider.GetRequiredService<IOptions<JwtOptions>>().Value;
        Assert.Equal(IntegrationJwtKey, jwtOptions.SigningKey);
        await db.Database.MigrateAsync();

        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        db.Users.AddRange(
            CreateUser("test-admin", "Admin", UserRole.Admin, passwordHasher),
            CreateUser("test-cashier", "Cashier", UserRole.Cashier, passwordHasher));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task Authentication_inventory_order_cancellation_and_exports_work_end_to_end()
    {
        var factory = _factory ?? throw new InvalidOperationException("The test host was not initialized.");
        using var anonymousClient = factory.CreateClient();
        var unauthorized = await anonymousClient.GetAsync("/api/v1/categories");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        using var cashierClient = factory.CreateClient();
        await SignInAsync(cashierClient, "test-cashier");
        using var cashierIdentity = await cashierClient.GetAsync("/api/v1/auth/me");
        Assert.True(
            cashierIdentity.IsSuccessStatusCode,
            $"A signed-in Cashier could not access /me: {(int)cashierIdentity.StatusCode} " +
            await cashierIdentity.Content.ReadAsStringAsync());
        var forbidden = await cashierClient.PostAsJsonAsync(
            "/api/v1/categories",
            new { name = "Forbidden category", description = "Role policy check" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        using var adminClient = factory.CreateClient();
        await SignInAsync(adminClient, "test-admin");

        var category = await PostDataAsync(adminClient, "/api/v1/categories", new
        {
            name = $"Integration fruit {Guid.NewGuid():N}",
            description = "Created by integration test"
        });
        var categoryId = category.GetProperty("id").GetGuid();

        var supplier = await PostDataAsync(adminClient, "/api/v1/suppliers", new
        {
            name = $"Integration supplier {Guid.NewGuid():N}",
            contactName = "Test contact",
            phone = "0900000000",
            email = "supplier@example.test",
            address = "Test address"
        });
        var supplierId = supplier.GetProperty("id").GetGuid();

        var product = await PostDataAsync(adminClient, "/api/v1/products", new
        {
            skuCode = $"FR-IM-{Random.Shared.Next(100, 999)}",
            productName = "Integration Mango",
            categoryId,
            unitOfMeasure = "Kg",
            retailPrice = 120,
            wholesalePrice = (decimal?)null,
            promoPrice = (decimal?)null,
            minStock = 1
        });
        var productId = product.GetProperty("id").GetGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await PostDataAsync(adminClient, "/api/v1/inventory/import", new
        {
            supplierId,
            items = new[]
            {
                new
                {
                    productId,
                    quantity = 5,
                    unitCost = 30,
                    mfgDate = today.AddDays(-20),
                    expDate = today.AddDays(20)
                },
                new
                {
                    productId,
                    quantity = 3,
                    unitCost = 40,
                    mfgDate = today.AddDays(-10),
                    expDate = today.AddDays(10)
                }
            }
        });

        var order = await PostDataAsync(adminClient, "/api/v1/orders", new
        {
            channel = (int)OrderChannel.Online,
            items = new[] { new { productId, quantity = 6 } },
            paymentMethod = (int)PaymentMethod.Cash,
            customerName = "Integration customer",
            customerPhone = "0911111111",
            deliveryAddress = "Test delivery address"
        });
        var orderId = order.GetProperty("id").GetGuid();

        var confirmed = await PutDataAsync(adminClient, $"/api/v1/orders/{orderId}/confirm");
        var allocations = confirmed
            .GetProperty("items")[0]
            .GetProperty("allocations")
            .EnumerateArray()
            .ToArray();
        Assert.Equal(2, allocations.Length);
        Assert.Equal(today.AddDays(10), DateOnly.Parse(allocations[0].GetProperty("expDate").GetString()!));
        Assert.Equal(3, allocations[0].GetProperty("quantity").GetDecimal());
        Assert.Equal(today.AddDays(20), DateOnly.Parse(allocations[1].GetProperty("expDate").GetString()!));
        Assert.Equal(3, allocations[1].GetProperty("quantity").GetDecimal());

        await PutDataAsync(adminClient, $"/api/v1/orders/{orderId}/cancel", new
        {
            reason = "Customer requested cancellation"
        });
        var batches = await GetDataAsync(
            adminClient,
            $"/api/v1/inventory/batches?pageSize=100&productId={productId}");
        var batchRows = batches.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(2, batchRows.Length);
        Assert.Equal(8, batchRows.Sum(batch => batch.GetProperty("availableQty").GetDecimal()));
        Assert.Equal(0, batchRows.Sum(batch => batch.GetProperty("reservedQty").GetDecimal()));

        await AssertExportAsync(
            adminClient,
            "/api/v1/reports/stock-flow/export.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        await AssertExportAsync(
            adminClient,
            "/api/v1/reports/stock-flow/export.pdf",
            "application/pdf");
        await AssertExportAsync(
            adminClient,
            $"/api/v1/orders/{orderId}/invoice.pdf",
            "application/pdf");
    }

    private static User CreateUser(
        string username,
        string role,
        UserRole userRole,
        IPasswordHasher passwordHasher) =>
        new()
        {
            Username = username,
            PasswordHash = passwordHasher.Hash("Integration-test-password!"),
            FullName = $"Integration {role}",
            Role = userRole,
            IsActive = true
        };

    private static async Task SignInAsync(HttpClient client, string username)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { username, password = "Integration-test-password!" });
        var data = await ReadDataAsync(response);
        var token = data.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("The login response contained no access token.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<JsonElement> GetDataAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await ReadDataAsync(response);
    }

    private static async Task<JsonElement> PostDataAsync(HttpClient client, string path, object payload)
    {
        using var response = await client.PostAsJsonAsync(path, payload);
        return await ReadDataAsync(response);
    }

    private static async Task<JsonElement> PutDataAsync(
        HttpClient client,
        string path,
        object? payload = null)
    {
        using var response = payload is null
            ? await client.PutAsync(path, content: null)
            : await client.PutAsJsonAsync(path, payload);
        return await ReadDataAsync(response);
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Expected success but received {(int)response.StatusCode}: {body}");
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }

    private static async Task AssertExportAsync(
        HttpClient client,
        string path,
        string expectedContentType)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedContentType, response.Content.Headers.ContentType?.MediaType);
        var content = await response.Content.ReadAsByteArrayAsync();
        Assert.NotEmpty(content);
    }

    private sealed class FreshFruitWebApplicationFactory(string connectionString)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connectionString,
                ["Jwt:SigningKey"] = IntegrationJwtKey,
                ["Quartz:Enabled"] = "false"
            };
            builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
            builder.UseSetting("Jwt:SigningKey", IntegrationJwtKey);
            builder.UseSetting("Quartz:Enabled", "false");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(settings));
        }
    }
}
