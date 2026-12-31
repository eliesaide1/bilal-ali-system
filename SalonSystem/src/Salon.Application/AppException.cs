namespace Salon.Application;

/// <summary>
/// A problem the user can understand and fix (wrong input, no permission, a conflict...).
/// The API turns it into an HTTP error with the message in the user's language.
/// </summary>
public class AppException(int status, string key, params object[] args) : Exception(Messages.Format(key, "en", args))
{
    public int Status { get; } = status;
    public string Key { get; } = key;
    public object[] Args { get; } = args;

    public string Localize(string language) => Messages.Format(Key, language, Args);

    public static AppException BadRequest(string key, params object[] args) => new(400, key, args);
    public static AppException Unauthorized(string key, params object[] args) => new(401, key, args);
    public static AppException Forbidden(string key, params object[] args) => new(403, key, args);
    public static AppException NotFound(string key, params object[] args) => new(404, key, args);
    public static AppException Conflict(string key, params object[] args) => new(409, key, args);
    public static AppException TooManyRequests(string key, params object[] args) => new(429, key, args);
}

/// <summary>Input checks shared by the use cases.</summary>
public static class Check
{
    public static string Text(string? value, string field, int max, bool required = false)
    {
        string text = (value ?? "").Trim();
        if (required && text.Length == 0) throw AppException.BadRequest("Required", new FieldName(field));
        if (text.Length > max) throw AppException.BadRequest("TooLong", new FieldName(field));
        return text;
    }

    public static int Range(int value, string field, int min, int max)
    {
        if (value < min || value > max) throw AppException.BadRequest("OutOfRange", new FieldName(field), min, max);
        return value;
    }

    public static decimal Money(decimal value, string field, decimal max = 1_000_000_000m)
    {
        if (value < 0 || value > max) throw AppException.BadRequest("OutOfRange", new FieldName(field), 0, max);
        return Math.Round(value, 2);
    }
}

/// <summary>A field name inside an error message; it is translated together with the message.</summary>
public record FieldName(string Key);
