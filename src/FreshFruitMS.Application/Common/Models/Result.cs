namespace FreshFruitMS.Application.Common.Models;

public sealed record Result<T>(bool IsSuccess, T? Value, string? Error = null)
{
    public static Result<T> Success(T value) => new(true, value);

    public static Result<T> Failure(string error) => new(false, default, error);
}
