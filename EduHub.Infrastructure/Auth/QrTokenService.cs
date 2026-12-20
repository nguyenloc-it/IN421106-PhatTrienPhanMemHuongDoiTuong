using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduHub.Application.CheckIns;
using Microsoft.Extensions.Configuration;

namespace EduHub.Infrastructure.Auth;

/// <summary>
/// Payload QR = base64url(json{eventId, issuedAt}) + "." + base64url(HMAC-SHA256).
/// Sống 15 phút. Ký bằng QrSettings:Secret (nếu không có thì dùng JwtSettings:Secret).
/// </summary>
public class QrTokenService(IConfiguration config, TimeProvider clock) : IQrTokenService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public QrPayload Generate(Guid eventId)
    {
        // TODO 4.1: issued = clock.GetUtcNow(); tạo JSON { eventId, issuedAt (giây Unix) }
        var issued = clock.GetUtcNow();
        var json = JsonSerializer.SerializeToUtf8Bytes(new QrBody(eventId, issued.ToUnixTimeSeconds()));

        // TODO 4.2: body = base64url(JSON); chữ ký = HMACSHA256(secret, body); payload = body + "." + chữ ký
        var body = Base64UrlEncode(json);
        var signature = Base64UrlEncode(ComputeSignature(body));
        var payload = $"{body}.{signature}";

        // TODO 4.3: trả QrPayload(payload, issued + Lifetime)
        return new QrPayload(payload, (issued + Lifetime).UtcDateTime);
    }

    public QrValidation Validate(string payload, out Guid eventId)
    {
        eventId = Guid.Empty;

        try
        {
            // TODO 4.4: tách payload thành 2 phần; sai định dạng => QrValidation.Invalid
            if (string.IsNullOrWhiteSpace(payload))
                return QrValidation.Invalid;

            var parts = payload.Split('.');
            if (parts.Length != 2 || string.IsNullOrEmpty(parts[0]) || string.IsNullOrEmpty(parts[1]))
                return QrValidation.Invalid;

            var body = parts[0];
            var providedSignature = Base64UrlDecode(parts[1]);

            // TODO 4.5: kiểm tra CHỮ KÝ trước (CryptographicOperations.FixedTimeEquals); sai => Invalid
            var expectedSignature = ComputeSignature(body);
            if (!CryptographicOperations.FixedTimeEquals(providedSignature, expectedSignature))
                return QrValidation.Invalid;

            // TODO 4.6: đọc eventId + issuedAt; quá 15 phút => QrValidation.Expired; còn hạn => Valid
            // Gợi ý: bắt FormatException / JsonException và trả Invalid (payload rác không được làm sập API)
            var jsonBytes = Base64UrlDecode(body);
            var data = JsonSerializer.Deserialize<QrBody>(jsonBytes);
            if (data is null || data.EventId == Guid.Empty)
                return QrValidation.Invalid;

            var issuedAt = DateTimeOffset.FromUnixTimeSeconds(data.IssuedAt);
            if (clock.GetUtcNow() - issuedAt > Lifetime)
                return QrValidation.Expired;

            eventId = data.EventId;
            return QrValidation.Valid;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentOutOfRangeException)
        {
            return QrValidation.Invalid;
        }
    }

    private byte[] ComputeSignature(string body)
    {
        var secret = config["QrSettings:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
            secret = config["JwtSettings:Secret"];

        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("Chưa cấu hình QrSettings:Secret hoặc JwtSettings:Secret.");

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var base64 = input.Replace('-', '+').Replace('_', '/');
        base64 = (base64.Length % 4) switch
        {
            2 => base64 + "==",
            3 => base64 + "=",
            0 => base64,
            _ => throw new FormatException("Chuỗi base64url không hợp lệ.")
        };
        return Convert.FromBase64String(base64);
    }

    private sealed record QrBody(
        [property: JsonPropertyName("eventId")] Guid EventId,
        [property: JsonPropertyName("issuedAt")] long IssuedAt);
}