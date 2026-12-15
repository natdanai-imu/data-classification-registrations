using System;
using System.Collections.Generic;
using api.Interfaces;
using api.Models;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using MongoDB.Bson;

namespace api.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IMongoCollection<api.Models.Notification> _notifications;

        public NotificationService(IMongoDatabase database)
        {
            _notifications = database.GetCollection<api.Models.Notification>("notifications");
        }

        public void SendNotification(string recipient, string type, string title, string message, string? assetId = null)
        {
            var notification = new api.Models.Notification
            {
                Recipient = recipient,
                Type = type,
                Title = title,
                Message = message,
                AssetId = assetId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            _notifications.InsertOne(notification);
        }
        public List<api.Models.Notification> GetNotifications(string recipient, bool unreadOnly = false)
        {
            var filter = Builders<api.Models.Notification>.Filter.Eq(n => n.Recipient, recipient);
            if (unreadOnly)
                filter = filter & Builders<api.Models.Notification>.Filter.Eq(n => n.IsRead, false);

            return _notifications.Find(filter)
                .SortByDescending(n => n.CreatedAt)
                .Limit(50)
                .ToList();
        }

        public bool MarkAsRead(string notificationId)
        {
            if (string.IsNullOrWhiteSpace(notificationId) || !ObjectId.TryParse(notificationId, out _)) return false;
            var filter = Builders<api.Models.Notification>.Filter.Eq(n => n.Id, notificationId);
            var update = Builders<api.Models.Notification>.Update.Set(n => n.IsRead, true);
            var result = _notifications.UpdateOne(filter, update);
            return result.ModifiedCount > 0;
        }

        public long GetUnreadCount(string recipient)
        {
            var filter = Builders<api.Models.Notification>.Filter.Eq(n => n.Recipient, recipient)
                & Builders<api.Models.Notification>.Filter.Eq(n => n.IsRead, false);
            return _notifications.CountDocuments(filter);
        }
    }
}