namespace batch.Models;

public sealed record NotificationSendResult(bool Success, string? Error = null)
{
    public static NotificationSendResult Ok() => new(true);
    public static NotificationSendResult Fail(string? error = null) => new(false, error);
}
