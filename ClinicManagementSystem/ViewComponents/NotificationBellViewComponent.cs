using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagementSystem.ViewComponents
{
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly NotificationService _notificationService;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationBellViewComponent(NotificationService notificationService, UserManager<ApplicationUser> userManager)
        {
            _notificationService = notificationService;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = _userManager.GetUserId(UserClaimsPrincipal);
            if (string.IsNullOrEmpty(userId))
                return View(new NotificationBellViewModel());

            var model = new NotificationBellViewModel
            {
                UnreadCount = await _notificationService.GetUnreadCountAsync(userId),
                Recent = await _notificationService.GetRecentAsync(userId)
            };

            return View(model);
        }
    }

    public class NotificationBellViewModel
    {
        public int UnreadCount { get; set; }
        public List<Notification> Recent { get; set; } = new();
    }
}
