using System.Security.Claims;
using LeadManagementSystem.Data;
using LeadManagementSystem.Helpers;
using LeadManagementSystem.Models;
using LeadManagementSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<AgentService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // A deactivated counsellor is signed out on their next request.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var id = ctx.Principal?.GetUserId() ?? 0;
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            if (id == 0 || !await db.Users.AnyAsync(u => u.Id == id && u.IsActive))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddControllersWithViews();

var app = builder.Build();

// ---- database bootstrap + default admin ----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Configuration.GetValue<bool>("Database:AutoCreate"))
        db.Database.EnsureCreated();

    if (!db.Users.Any(u => u.Role == Roles.Admin))
    {
        var cfg = app.Configuration.GetSection("SeedAdmin");
        var admin = new AppUser
        {
            FullName = cfg["FullName"] ?? "System Admin",
            Email = (cfg["Email"] ?? "admin@lms.com").ToLowerInvariant(),
            Mobile = cfg["Mobile"] ?? "9999999999",
            Role = Roles.Admin,
            IsActive = true
        };
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();
        admin.PasswordHash = hasher.HashPassword(admin, cfg["Password"] ?? "Admin@123");
        db.Users.Add(admin);
        db.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
