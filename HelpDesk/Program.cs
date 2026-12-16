using System.Threading.RateLimiting;
using HelpDesk.Data;
using Microsoft.AspNetCore.RateLimiting;
using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// E2E runs use a separate disposable connection string. The regular application
// connection remains untouched when the E2E launch profile is selected.
var e2eMode = builder.Configuration.GetValue<bool>("HelpDeskE2E");
var connectionStringName = e2eMode ? "E2EConnection" : "DefaultConnection";
var connectionString = builder.Configuration.GetConnectionString(connectionStringName)
    ?? throw new InvalidOperationException(
        $"Connection string '{connectionStringName}' was not found. Check Manage User Secrets.");

// E2E runs must target a disposable database, never the ordinary working database.
if (e2eMode)
{
    var parsed = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = connectionString };
    if (!parsed.TryGetValue("Database", out var database) ||
        !string.Equals(database?.ToString(), "helpdesk_e2e", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("E2E mode requires E2EConnection with Database=helpdesk_e2e.");
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("E2E mode requires Development environment.");
}

// Register the database context using the MySQL provider
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 46))));

// ASP.NET Core Identity with our own user and role classes (integer keys)
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.User.RequireUniqueEmail = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

    options.SignIn.RequireConfirmedAccount = false;

    // MySQL cannot index unbounded text, so cap Identity's composite-key columns
    options.Stores.MaxLengthForKeys = 128;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;

    options.Cookie.Name = "HelpDesk.Auth";
    options.Cookie.HttpOnly = true;                           // JavaScript cannot read it
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;                           // HTTPS-only outside development
    options.Cookie.SameSite = SameSiteMode.Lax;               // not sent on cross-site form posts
});

// Check the login cookie against the database on every request, so deactivation and
// role changes apply immediately.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("ai-assistant", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.User.Identity?.Name ??
                          context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
// Application services
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.Configure<AiAssistantOptions>(builder.Configuration.GetSection("AiAssistant"));
builder.Services.AddHttpClient<IAiAssistantService, AiAssistantService>();

builder.Services.AddScoped<IStaffTicketService, StaffTicketService>();

builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IContactService, ContactService>();

builder.Services.AddScoped<IPriorityService, PriorityService>();
builder.Services.AddScoped<ITechnicianAdminService, TechnicianAdminService>();
builder.Services.AddScoped<IAdminReportService, AdminReportService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios.
    app.UseHsts();
}

if (e2eMode)
{
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-HelpDesk-E2E"] = "isolated";
        await next();
    });
}
app.UseHttpsRedirection();

// Serve wwwroot files directly so newly added or changed CSS/JS files
// are available without depending only on the build-time static asset manifest.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Development only: create demo users (skipped automatically until the database is migrated)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedDemoUsersAsync(scope.ServiceProvider);
}

app.Run();
