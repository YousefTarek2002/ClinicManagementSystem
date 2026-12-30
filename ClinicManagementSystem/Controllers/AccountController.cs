using System.Text;
using System.Text.Encodings.Web;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.WebUtilities;

namespace ClinicManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly AuditService _auditService;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IEmailSender emailSender,
            AuditService auditService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _context = context;
            _emailSender = emailSender;
            _auditService = auditService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "بيانات الدخول غير صحيحة أو الحساب غير مفعل");
                return View(model);
            }

            if (!user.EmailConfirmed)
            {
                ModelState.AddModelError(string.Empty,
                    "يجب تفعيل البريد الإلكتروني أولاً. تحقق من بريدك أو اطلب من المدير إعادة إرسال رابط التفعيل.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                await _auditService.LogAsync("Login", "User", user.Id, $"تسجيل دخول: {user.Email}");

                if (user.MustChangePassword)
                    return RedirectToAction(nameof(ChangePassword));

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                await _auditService.LogAsync("LoginLockedOut", "User", user.Id, $"قفل الحساب بعد محاولات خاطئة: {user.Email}");
                ModelState.AddModelError(string.Empty, "تم قفل الحساب مؤقتاً بسبب محاولات دخول خاطئة متكررة");
            }
            else
            {
                await _auditService.LogAsync("LoginFailed", "User", user.Id, $"محاولة دخول فاشلة: {user.Email}");
                ModelState.AddModelError(string.Empty, "بيانات الدخول غير صحيحة");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userId = _userManager.GetUserId(User);
            await _signInManager.SignOutAsync();
            if (userId != null)
            {
                await _auditService.LogAsync("Logout", "User", userId, "تسجيل خروج");
            }
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied() => View();

        // --- Forgot / reset password ---------------------------------------

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);

            // Always show the same confirmation page, whether or not the email
            // exists, so the form can't be used to discover registered accounts.
            if (user != null && user.IsActive)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var resetUrl = Url.Action(nameof(ResetPassword), "Account",
                    new { email = user.Email, token = encodedToken }, Request.Scheme);

                var body = $@"
                    <div dir='rtl' style='font-family:Tahoma,Arial,sans-serif'>
                        <h3>إعادة تعيين كلمة المرور</h3>
                        <p>مرحباً {HtmlEncoder.Default.Encode(user.FullName)}،</p>
                        <p>لإعادة تعيين كلمة المرور الخاصة بحسابك في نظام إدارة العيادات، اضغط على الرابط التالي:</p>
                        <p><a href='{resetUrl}'>إعادة تعيين كلمة المرور</a></p>
                        <p>إذا لم تطلب ذلك يمكنك تجاهل هذه الرسالة.</p>
                    </div>";

                await _emailSender.SendEmailAsync(user.Email!, "إعادة تعيين كلمة المرور", body);
            }

            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPasswordConfirmation() => View();

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (email == null || token == null)
            {
                TempData["Error"] = "رابط إعادة التعيين غير صالح";
                return RedirectToAction(nameof(Login));
            }

            var model = new ResetPasswordViewModel { Email = email, Token = token };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Don't reveal whether the account exists.
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty, "رابط إعادة التعيين غير صالح أو منتهي الصلاحية");
                return View(model);
            }

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.Password);
            if (result.Succeeded)
            {
                user.MustChangePassword = false;
                var userUpdate = await _userManager.UpdateAsync(user);
                if (!userUpdate.Succeeded)
                {
                    foreach (var error in userUpdate.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);
                    return View(model);
                }

                await _auditService.LogAsync("PasswordReset", "User", user.Id, $"إعادة تعيين كلمة المرور: {user.Email}");
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPasswordConfirmation() => View();

        // --- Email confirmation ---------------------------------------------

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
        {
            if (userId == null || token == null) return RedirectToAction(nameof(Login));

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction(nameof(Login));

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                TempData["Error"] = "رابط التفعيل غير صالح";
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? "تم تفعيل البريد الإلكتروني بنجاح"
                : "تعذر تفعيل البريد الإلكتروني، الرابط غير صالح أو منتهي الصلاحية";

            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            await SendConfirmationEmailAsync(user);
            TempData["Success"] = "تم إرسال رابط تفعيل جديد";
            return RedirectToAction(nameof(Users));
        }

        // --- Change password -----------------------------------------------

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null || !user.IsActive)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }

            var changeResult = await _userManager.ChangePasswordAsync(
                user, model.CurrentPassword, model.NewPassword);

            if (!changeResult.Succeeded)
            {
                foreach (var error in changeResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            user.MustChangePassword = false;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                ModelState.AddModelError(string.Empty,
                    "تم تغيير كلمة المرور، لكن تعذر تحديث حالة الحساب. سجّل الخروج وتواصل مع مدير النظام.");
                await _signInManager.SignOutAsync();
                return View(model);
            }

            await _userManager.UpdateSecurityStampAsync(user);
            await _signInManager.RefreshSignInAsync(user);
            await _auditService.LogAsync("PasswordChanged", "User", user.Id,
                $"تم تغيير كلمة المرور للحساب: {user.Email}");

            TempData["Success"] = "تم تغيير كلمة المرور بنجاح.";
            return RedirectToAction("Index", "Home");
        }

        // --- User management (Admin only) ---------------------------------

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.Include(u => u.Employee).ToListAsync();
            var model = new List<(ApplicationUser User, IList<string> Roles)>();
            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                model.Add((u, roles));
            }
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser()
        {
            await PopulateEmployeeList();
            return View(new CreateUserViewModel());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(CreateUserViewModel model)
        {
            // Never accept arbitrary role names from a posted form.
            var allowedRoles = new[] { "Admin", "Doctor", "Receptionist", "Nurse" };
            if (string.IsNullOrWhiteSpace(model.Role) ||
                !allowedRoles.Contains(model.Role, StringComparer.Ordinal))
            {
                ModelState.AddModelError(nameof(model.Role), "الدور المحدد غير صالح.");
            }

            // Validate the linked employee before creating the Identity account.
            Employee? linkedEmployee = null;
            if (model.EmployeeId.HasValue)
            {
                linkedEmployee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.Id == model.EmployeeId.Value);

                if (linkedEmployee == null || !linkedEmployee.IsActive || linkedEmployee.HasUserAccount)
                {
                    ModelState.AddModelError(nameof(model.EmployeeId),
                        "الموظف المحدد غير موجود أو غير نشط أو لديه حساب بالفعل.");
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateEmployeeList();
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                EmployeeId = model.EmployeeId,
                EmailConfirmed = false,
                IsActive = true,
                MustChangePassword = true
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                await PopulateEmployeeList();
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
            if (!roleResult.Succeeded)
            {
                // Roll back the newly created account so it cannot remain without its intended role.
                var deleteResult = await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                if (!deleteResult.Succeeded)
                {
                    ModelState.AddModelError(string.Empty,
                        "تعذرت إضافة الدور وحذف الحساب الذي تم إنشاؤه. راجع المستخدمين قبل إعادة المحاولة.");
                }

                await PopulateEmployeeList();
                return View(model);
            }

            if (linkedEmployee != null)
            {
                linkedEmployee.HasUserAccount = true;
                await _context.SaveChangesAsync();
            }

            await SendConfirmationEmailAsync(user);
            await _auditService.LogAsync("Create", "User", user.Id,
                $"إنشاء مستخدم جديد: {user.Email} بدور {model.Role}");

            TempData["Success"] = "تم إنشاء المستخدم بنجاح، وتم إرسال رابط تفعيل إلى بريده الإلكتروني";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserActive(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "لا يمكنك تعطيل حسابك الخاص";
                return RedirectToAction(nameof(Users));
            }

            // Do not allow the system to end up without any active administrator.
            if (user.IsActive && await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var activeAdminExists = await _userManager.GetUsersInRoleAsync("Admin");
                var otherActiveAdmins = activeAdminExists.Count(u => u.IsActive && u.Id != user.Id);
                if (otherActiveAdmins == 0)
                {
                    TempData["Error"] = "لا يمكن تعطيل آخر حساب مدير نشط في النظام.";
                    return RedirectToAction(nameof(Users));
                }
            }

            user.IsActive = !user.IsActive;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["Error"] = string.Join(" | ", updateResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Users));
            }

            if (!user.IsActive)
            {
                var stampResult = await _userManager.UpdateSecurityStampAsync(user);
                if (!stampResult.Succeeded)
                {
                    TempData["Error"] = "تم تعطيل الحساب، لكن تعذر تحديث رمز الأمان. راجع سجلات النظام.";
                    return RedirectToAction(nameof(Users));
                }
            }

            await _auditService.LogAsync(user.IsActive ? "Activate" : "Deactivate", "User", user.Id,
                $"{(user.IsActive ? "تفعيل" : "تعطيل")} المستخدم: {user.Email}");

            TempData["Success"] = user.IsActive ? "تم تفعيل المستخدم بنجاح." : "تم تعطيل المستخدم بنجاح.";
            return RedirectToAction(nameof(Users));
        }

        private async Task PopulateEmployeeList()
        {
            ViewBag.Employees = await _context.Employees
                .Where(e => e.IsActive && !e.HasUserAccount)
                .OrderBy(e => e.FullName)
                .ToListAsync();
        }

        private async Task SendConfirmationEmailAsync(ApplicationUser user)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var confirmUrl = Url.Action(nameof(ConfirmEmail), "Account",
                new { userId = user.Id, token = encodedToken }, Request.Scheme);

            var body = $@"
                <div dir='rtl' style='font-family:Tahoma,Arial,sans-serif'>
                    <h3>تفعيل الحساب</h3>
                    <p>مرحباً {HtmlEncoder.Default.Encode(user.FullName)}،</p>
                    <p>تم إنشاء حساب لك في نظام إدارة العيادات. لتفعيل حسابك اضغط على الرابط التالي:</p>
                    <p><a href='{confirmUrl}'>تفعيل الحساب</a></p>
                </div>";

            await _emailSender.SendEmailAsync(user.Email!, "تفعيل حسابك في نظام إدارة العيادات", body);
        }
    }
}
