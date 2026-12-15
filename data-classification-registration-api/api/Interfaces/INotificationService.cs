using api.Models;

namespace api.Interfaces
{
    public interface INotificationService
    {
        void SendNotification(string recipient, string type, string title, string message, string? assetId = null);
        List<Notification> GetNotifications(string recipient, bool unreadOnly = false);
        
        bool MarkAsRead(string notificationId);
        long GetUnreadCount(string recipient);
    }
}