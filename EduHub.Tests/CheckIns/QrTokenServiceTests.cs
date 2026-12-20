using EduHub.Application.CheckIns;
using EduHub.Infrastructure.Auth;
using EduHub.Tests.Support;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EduHub.Tests.CheckIns;

public class QrTokenServiceTests
{
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));

    private QrTokenService CreateService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["QrSettings:Secret"] = "super-secret-qr-signing-key-at-least-32-bytes-long!"
            })
            .Build();
        return new QrTokenService(config, _clock);
    }

    [Fact]
    public void Validate_FreshToken_IsValidAndReturnsEventId()
    {
        // TODO 6.7: Generate(eventId) rồi Validate => QrValidation.Valid và eventId khớp
        var service = CreateService();
        var expectedEventId = Guid.NewGuid();
        var qr = service.Generate(expectedEventId);

        var result = service.Validate(qr.Payload, out var actualEventId);

        Assert.Equal(QrValidation.Valid, result);
        Assert.Equal(expectedEventId, actualEventId);
    }

    [Fact]
    public void Validate_After15Minutes_IsExpired()
    {
        // TODO 6.8: _clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1)) => QrValidation.Expired
        var service = CreateService();
        var qr = service.Generate(Guid.NewGuid());

        _clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));

        var result = service.Validate(qr.Payload, out _);

        Assert.Equal(QrValidation.Expired, result);
    }

    [Fact]
    public void Validate_TamperedBody_IsInvalid()
    {
        // TODO 6.9: ghép phần nội dung của QR này với chữ ký của QR khác => QrValidation.Invalid
        var service = CreateService();
        var qr1 = service.Generate(Guid.NewGuid());
        var qr2 = service.Generate(Guid.NewGuid());

        var body1 = qr1.Payload.Split('.')[0];
        var sig2 = qr2.Payload.Split('.')[1];
        var tampered = $"{body1}.{sig2}";

        var result = service.Validate(tampered, out _);

        Assert.Equal(QrValidation.Invalid, result);
    }
}