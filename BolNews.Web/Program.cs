using BolNews.Application.Interfaces;
using BolNews.Application.Services;
using BolNews.Domain.Entities;
using BolNews.Infrastructure.Services;
using BolNews.Infrastructure.Services.Video;
using BolNews.Infrastructure.Services.WordPressMigration;
using BolNews.Persistence;
using BolNews.Persistence.Identity;
using BolNews.Web;
using BolNews.Web.BackgroundServices;
using BolNews.Web.Configuration;
using BolNews.Web.Extensions;
using BolNews.Web.Hubs;
using BolNews.Web.Interfaces;
using BolNews.Web.Middleware;
using BolNews.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Azure.SignalR;

var builder = WebApplication.CreateBuilder(args);

// Optional: keep the encryption keys (login cookies, saved API keys) in a fixed folder so they survive restarts.
// The installer sets DataProtection__KeyPath; when it is not set the framework default applies, as before.
var dataProtectionKeyPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeyPath))
{
    var dataProtection = builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyPath));
    var dataProtectionApp = builder.Configuration["DataProtection:ApplicationName"];
    if (!string.IsNullOrWhiteSpace(dataProtectionApp)) dataProtection.SetApplicationName(dataProtectionApp);
}

builder.Services.AddApplicationServices(builder.Configuration);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.AddService<BolNews.Web.Filters.AdminTwoFactorEnrollmentFilter>();
    // Publisher Settings groups are validated explicitly (and normalised) in SiteSettingsController. Automatic validation
    // would reject blank optional rows/fields (e.g. empty video links, SMTP host) with silent or blank errors.
    foreach (var type in new[]
    {
        typeof(BolNews.Domain.Entities.StyleSettings), typeof(BolNews.Domain.Entities.CustomBlocks),
        typeof(BolNews.Domain.Entities.HomeLayoutSettings), typeof(BolNews.Domain.Entities.TtsSettings),
        typeof(BolNews.Domain.Entities.EmailSettings), typeof(BolNews.Domain.Entities.VideoCarouselSettings)
    })
        options.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.SuppressChildValidationMetadataProvider(type));
});
builder.Services.AddScoped<BolNews.Web.Filters.AdminTwoFactorEnrollmentFilter>();
builder.Services.AddScoped<UiText>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<UrlRedirectCache>();
builder.Services.AddSingleton<BolNews.Web.Services.ShowCarouselService>();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});


builder.Services.AddPersistence(builder.Configuration);

builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddScoped<INotificationRealtimeService, NotificationRealtimeService>();
builder.Services.AddHostedService<SlaMonitoringWorker>();
builder.Services.AddHostedService<ScheduledPublishingService>();
builder.Services.AddScoped<IGeminiService, GeminiService>();
builder.Services.AddScoped<IGrammarService, GeminiGrammarService>();
builder.Services.Configure<LatestNewsOptions>(
    builder.Configuration.GetSection(LatestNewsOptions.SectionName));
// REST settings are publisher-editable in SiteSettings; appsettings values remain optional fallbacks.
builder.Services.Configure<WordPressRestOptions>(builder.Configuration.GetSection(WordPressRestOptions.SectionName));
builder.Services.AddHttpClient(WordPressRestArticleReader.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("BolNews-CMS-WordPress-Migration/1.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});
builder.Services.AddScoped<IWordPressRestSettingsProvider, BolNews.Web.Services.WordPressRestSettingsProvider>();
builder.Services.AddScoped<IWordPressArticleReader, WordPressRestArticleReader>();
builder.Services.AddScoped<IWordPressAuthorResolver, WordPressAuthorResolver>();
builder.Services.AddScoped<IWordPressCategoryResolver, WordPressCategoryResolver>();

builder.Services.Configure<WordPressMediaOptions>(
    builder.Configuration.GetSection(
        WordPressMediaOptions.SectionName));

builder.Services.AddScoped<WordPressMediaSource>();

builder.Services.AddSingleton<WordPressMigrationState>();

builder.Services.AddScoped<WordPressMigrationRepairService>();
builder.Services.AddSingleton<IWordPressMigrationQueue,
    WordPressMigrationQueue>();

builder.Services.AddHostedService<
    WordPressMigrationBackgroundService>();
builder.Services.AddSingleton<
    IVideoThumbnailService,
    FfmpegVideoThumbnailService>();
builder.Services.AddHttpClient(
    "WordPressMedia",
    client =>
    {
        client.Timeout = TimeSpan.FromSeconds(60);

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "BolNews-CMS-WordPress-Migration/1.0");
    });
builder.Services.AddScoped<IWordPressArticleImportService, WordPressArticleImportService>();


builder.Services.AddScoped<IFuelPriceService, FuelPriceService>();

// Run an administrative password reset without starting the web server:
// dotnet BolNews.Web.dll --reset-password user@example.com
if (args.Length > 0 && string.Equals(args[0], "--reset-password", StringComparison.Ordinal))
{
    if (args.Length != 2 || string.IsNullOrWhiteSpace(args[1]))
    {
        Console.Error.WriteLine("Usage: dotnet BolNews.Web.dll --reset-password <email>");
        Environment.ExitCode = 2;
        return;
    }

    var email = args[1].Trim();
    using var cliProvider = builder.Services.BuildServiceProvider();
    await using var cliScope = cliProvider.CreateAsyncScope();
    var userManager = cliScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var user = await userManager.FindByEmailAsync(email);

    if (user is null)
    {
        Console.Error.WriteLine($"No user found for email: {email}");
        Environment.ExitCode = 1;
        return;
    }

    Console.WriteLine($"Reset password for {user.Email}? Type YES to continue:");
    if (!string.Equals(Console.ReadLine(), "YES", StringComparison.Ordinal))
    {
        Console.WriteLine("Cancelled.");
        return;
    }

    var newPassword = ReadPassword("New password: ");
    var confirmation = ReadPassword("Confirm new password: ");
    if (!string.Equals(newPassword, confirmation, StringComparison.Ordinal))
    {
        Console.Error.WriteLine("Passwords do not match.");
        Environment.ExitCode = 2;
        return;
    }

    var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
    var result = await userManager.ResetPasswordAsync(user, resetToken, newPassword);
    if (!result.Succeeded)
    {
        Console.Error.WriteLine("Password reset failed:");
        foreach (var error in result.Errors)
            Console.Error.WriteLine($"- {error.Description}");

        Environment.ExitCode = 1;
        return;
    }

    Console.WriteLine("Password reset successfully.");
    return;
}

builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection("Email"));

builder.Services.AddScoped<PublisherEmailService>();
builder.Services.AddScoped<IEmailService>(sp => sp.GetRequiredService<PublisherEmailService>());
builder.Services.AddScoped<IEmailAvailability>(sp => sp.GetRequiredService<PublisherEmailService>());

builder.Services.AddScoped<
    IWordPressReporterResolver,
    WordPressReporterResolver>();

builder.Services.AddSignalR();
//builder.Services.AddSignalR().AddAzureSignalR(builder.Configuration["Azure:SignalR:ConnectionString"]!);

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

builder.Services.AddHealthChecks();
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 1024L * 1024L * 1024L;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                      ForwardedHeaders.XForwardedProto
});

app.UseHttpsRedirection();
// Keep the small two-factor HTML response uncompressed while diagnosing browser
// content-decoding failures observed on the local authenticator sign-in page.
app.Use(async (context, next) =>
{
    if (string.Equals(context.Request.Path.Value, "/Account/LoginWithAuthenticator", StringComparison.OrdinalIgnoreCase))
        context.Request.Headers.Remove("Accept-Encoding");

    await next();
});
BolNews.Web.Services.PublisherThemeCatalog.ConfigureWebRoot(app.Environment.WebRootPath);
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path.Value ?? string.Empty;
        var isVersionedAsset =
            path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase);

        context.Context.Response.Headers.CacheControl = isVersionedAsset
            ? "public,max-age=31536000,immutable"
            : "public,max-age=604800";
    }
});

app.UseRouting();
app.UseMiddleware<UrlRedirectMiddleware>();
// Public pages follow the site language (en / ur): sets the request culture so dates, relative times and
// UiText labels render in Urdu. The admin area always stays English / left-to-right.
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (!path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase))
    {
        var profile = await context.RequestServices.GetRequiredService<SiteProfileService>().GetAsync(context.RequestAborted);
        if (PublisherThemeCatalog.IsRtl(profile.LanguageCode))
        {
            var urdu = new System.Globalization.CultureInfo("ur-PK");
            System.Globalization.CultureInfo.CurrentCulture = urdu;
            System.Globalization.CultureInfo.CurrentUICulture = urdu;
        }
    }
    await next();
});
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<SecurityHeadersMiddleware>();

app.MapHealthChecks("/health");
app.MapAppRoutes();
app.MapControllers();

app.Run();

static string ReadPassword(string prompt)
{
    Console.Write(prompt);
    var password = new System.Text.StringBuilder();

    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return password.ToString();
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (password.Length > 0)
                password.Length--;
            continue;
        }

        if (!char.IsControl(key.KeyChar))
            password.Append(key.KeyChar);
    }
}
