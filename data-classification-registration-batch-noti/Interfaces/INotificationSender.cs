using batch.Models;

namespace batch.Interfaces;

public interface INotificationSender
{

    string Channel { get; }
    Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken ct);    async Task<IReadOnlyList<NotificationSendResult>> SendBatchAsync(
        IReadOnlyList<NotificationMessage> messages,
        CancellationToken ct)
    {
        var results = new List<NotificationSendResult>(messages.Count);
        foreach (var message in messages)
        {
            results.Add(await SendAsync(message, ct));
        }

        return results;
    }
}
