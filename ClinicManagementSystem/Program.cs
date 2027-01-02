using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// --- Services ---------------------------------------------------------

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Reasonable defaults for a small clinic deployment; tighten as needed.
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireDigit = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.AddHttpContextAccessor();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddSingleton<InvoicePdfService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddHostedService<AppointmentReminderBackgroundService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// --- Seed roles & default admin user -----------------------------------

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}

// --- HTTP pipeline -------------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

// Enforce first-login password change and reject disabled accounts on every request.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userManager = context.RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();
        var signInManager = context.RequestServices
            .GetRequiredService<SignInManager<ApplicationUser>>();

        var currentUser = await userManager.GetUserAsync(context.User);
        if (currentUser == null || !currentUser.IsActive)
        {
            await signInManager.SignOutAsync();
            context.Response.Redirect("/Account/Login");
            return;
        }

        var endpoint = context.GetEndpoint();
        var action = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();
        var controllerName = action?.ControllerName;
        var actionName = action?.ActionName;

        var isAllowedDuringPasswordChange =
            string.Equals(controllerName, "Account", StringComparison.OrdinalIgnoreCase) &&
            (string.Equals(actionName, "ChangePassword", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(actionName, "Logout", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(actionName, "AccessDenied", StringComparison.OrdinalIgnoreCase));

        if (currentUser.MustChangePassword && !isAllowedDuringPasswordChange)
        {
            context.Response.Redirect("/Account/ChangePassword");
            return;
        }
    }

    await next();
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
