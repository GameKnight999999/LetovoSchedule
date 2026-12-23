namespace LetovoSchedule.Services;

/// <summary>
/// Результат операции сервиса без исключений для ожидаемых ошибок
/// (валидация, нарушение ограничений БД, конфликт версий).
/// </summary>
public sealed record ServiceResult(bool Succeeded, string? Error = null)
{
    public static ServiceResult Ok() => new(true);
    public static ServiceResult Fail(string error) => new(false, error);
}

public sealed record ServiceResult<T>(bool Succeeded, T? Value = default, string? Error = null)
{
    public static ServiceResult<T> Ok(T value) => new(true, value);
    public static ServiceResult<T> Fail(string error) => new(false, default, error);
}
