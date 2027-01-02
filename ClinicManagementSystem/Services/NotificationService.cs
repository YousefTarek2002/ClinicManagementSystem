using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Services
{
    // Mirrors AuditService's convention: every write is wrapped so a
    // notification failure never blocks the calling action.
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(ApplicationDbContext context, ILogger<NotificationService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task NotifyUserAsync(string userId, string title, string message, string? url = null,
            NotificationType type = NotificationType.Info)
        {
            try
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    Url = url,
                    Type = type,
                    IsRead = false,
                    CreatedOn = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create notification for user {UserId}", userId);
            }
        }

        public async Task NotifyRoleAsync(UserManager<ApplicationUser> userManager, string role, string title,
            string message, string? url = null, NotificationType type = NotificationType.Info)
        {
            try
            {
                var users = await userManager.GetUsersInRoleAsync(role);
                var now = DateTime.Now;

                foreach (var user in users.Where(u => u.IsActive))
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = user.Id,
                        Title = title,
                        Message = message,
                        Url = url,
                        Type = type,
                        IsRead = false,
                        CreatedOn = now
                    });
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create role notifications for role {Role}", role);
            }
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            try
            {
                return await _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to count unread notifications for user {UserId}", userId);
                return 0;
            }
        }

        public async Task<List<Notification>> GetRecentAsync(string userId, int count = 8)
        {
            try
            {
                return await _context.Notifications
                    .Where(n => n.UserId == userId)
                    .OrderByDescending(n => n.CreatedOn)
                    .Take(count)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load recent notifications for user {UserId}", userId);
                return new List<Notification>();
            }
        }

        public async Task<List<Notification>> GetAllAsync(string userId)
        {
            try
            {
                return await _context.Notifications
                    .Where(n => n.UserId == userId)
                    .OrderByDescending(n => n.CreatedOn)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load notifications for user {UserId}", userId);
                return new List<Notification>();
            }
        }

        public async Task MarkAsReadAsync(int id, string userId)
        {
            try
            {
                var notification = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
                if (notification == null || notification.IsRead) return;

                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark notification {Id} as read", id);
            }
        }

        public async Task MarkAllAsReadAsync(string userId)
        {
            try
            {
                var unread = await _context.Notifications
                    .Where(n => n.UserId == userId && !n.IsRead)
                    .ToListAsync();

                foreach (var n in unread) n.IsRead = true;

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark all notifications as read for user {UserId}", userId);
            }
        }
    }
}
