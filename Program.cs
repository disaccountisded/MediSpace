using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MultiMediaRoomReservationSystem.Data;
using MultiMediaRoomReservationSystem.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (builder.Environment.IsDevelopment() ||
    string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
{
    databaseProvider = "Sqlite";
    connectionString = "Data Source=reservation.db";

    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("The SQLite connection string is not configured.");

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(connectionString));
}
else
{
    if (string.IsNullOrWhiteSpace(connectionString) ||
        connectionString.Contains("YOUR_", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "SQL Server connection string is not configured. Set the environment variable " +
            "ConnectionStrings__DefaultConnection (hosting) or use 'dotnet user-secrets set " +
            "\"ConnectionStrings:DefaultConnection\" \"...\"' (local).");
    }

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
            // EF Core 9 refuses to migrate when it thinks the model differs from the snapshot
            // (even by formatting). The migrations are hand-checked, so do not block startup.
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
}

// Keep the sign-in/anti-forgery keys on disk so users are not signed out (and forms do not
// fail) every time IIS recycles the app on shared hosting such as MonsterASP.NET.
builder.Services.AddDataProtection()
    .SetApplicationName("MediSpace")
    .PersistKeysToFileSystem(new DirectoryInfo(
        Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));

builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IUserService, UserService>();

// Sign-in with a cookie. The role (Admin / User) is stored in the cookie.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });
builder.Services.AddAuthorization();

// Railway assigns PORT dynamically. Bind Kestrel to all interfaces.
var railwayPort = builder.Configuration["PORT"];
if (!string.IsNullOrWhiteSpace(railwayPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{railwayPort}");
}

// Railway (and most hosts) terminate HTTPS at a proxy; honour X-Forwarded-* headers.
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

// Apply EF Core migrations for SQL Server. SQLite development uses EnsureCreated.
// Disable startup initialization with AUTO_MIGRATE=false.
if (!string.Equals(builder.Configuration["AUTO_MIGRATE"], "false", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            SqliteLegacyUpgrade.BackUpOldDatabaseIfNeeded("reservation.db", logger);
            db.Database.EnsureCreated();
        }
        else
            db.Database.Migrate();

        // Create the administrator account (see "Admin" in appsettings.json).
        var adminEmail = builder.Configuration["Admin:Email"];
        var adminPassword = builder.Configuration["Admin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword) &&
            adminPassword != "CHANGE_THIS_PASSWORD")
        {
            var users = scope.ServiceProvider.GetRequiredService<IUserService>();
            await users.EnsureAdminAsync(
                builder.Configuration["Admin:Name"] ?? "Administrator", adminEmail, adminPassword);

            if (adminPassword == "Admin@123")
                logger.LogWarning("The administrator is using the DEFAULT password. " +
                    "Set Admin__Password before putting this site online.");
        }
        else
        {
            logger.LogWarning("Admin:Email / Admin:Password are not set (or still CHANGE_THIS_PASSWORD), so no administrator account was created.");
        }

        logger.LogInformation("Database initialization completed.");
    }
    catch (Exception ex)
    {
        // Keep the site up so /health and logs stay reachable.
        logger.LogError(ex, "Database initialization failed.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Simple diagnostics: /health confirms the web process; /health/database checks the configured database.
app.MapGet("/Error", () => Results.Problem("An unexpected server error occurred."));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/health/database", async (ApplicationDbContext db, ILogger<Program> log) =>
{
    try
    {
        var connected = await db.Database.CanConnectAsync();
        return connected
            ? Results.Ok(new { status = "connected", database = databaseProvider })
            : Results.Problem("The application could not connect to the configured database.");
    }
    catch (Exception ex)
    {
        // The reason is written to the server log (Railway > Deployments > Logs), not shown to visitors.
        log.LogError(ex, "Database health check failed.");
        return Results.Problem("The application could not connect to the configured database.");
    }
});

app.Run();
