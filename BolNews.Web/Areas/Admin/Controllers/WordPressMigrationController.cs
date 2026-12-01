using BolNews.Application.Interfaces;
using BolNews.Infrastructure.Services.WordPressMigration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BolNews.Persistence.Context;
using BolNews.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BolNews.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class WordPressMigrationController : Controller
    {
        private readonly IWordPressArticleReader _reader;
        private readonly IWordPressAuthorResolver _authorResolver;
        private readonly IWordPressCategoryResolver _categoryResolver;
        private readonly IWordPressReporterResolver _reporterResolver;
        private readonly IWordPressArticleImportService _importService;
        private readonly WordPressMigrationRepairService _repairService;
        private readonly ILogger<WordPressMigrationController> _logger;
        private readonly WordPressMigrationState _migrationState;
        private readonly IWordPressMigrationQueue _migrationQueue;
        private readonly AppDbContext _db;
        private readonly IWordPressRestSettingsProvider _restSettings;
        private const string ApproachSettingKey = "WordPressMigration.Approach";
        private const string RestApproach = "Rest";
        private const string DeveloperApproach = "DeveloperAssisted";
        
        public WordPressMigrationController(
            IWordPressArticleReader reader, IWordPressAuthorResolver authorResolver, 
            IWordPressCategoryResolver categoryResolver,IWordPressReporterResolver reporterResolver, 
            IWordPressArticleImportService importService, WordPressMigrationRepairService repairService, 
            ILogger<WordPressMigrationController> logger, WordPressMigrationState migrationState, 
            IWordPressMigrationQueue migrationQueue,
            AppDbContext db,
            IWordPressRestSettingsProvider restSettings)
        {
            _reader = reader;
            _authorResolver = authorResolver;
            _categoryResolver = categoryResolver;
            _reporterResolver = reporterResolver;
            _importService = importService;
            _repairService = repairService;
            _logger = logger;
            _migrationState = migrationState;
            _migrationQueue = migrationQueue;
            _db = db;
            _restSettings = restSettings;
        }

        // Dry run: shows what the configured source returns without importing anything.
        // /Admin/WordPressMigration/Test?from=2026-10-01&to=2026-11-12   (defaults to the last 30 days)
        public async Task<IActionResult> Test(DateTime? from, DateTime? to)
        {
            var toDate = to ?? DateTime.UtcNow;
            var fromDate = from ?? toDate.AddDays(-30);

            var articles = await _reader.GetArticlesAsync(
                fromDate,
                toDate);

            return Json(new
            {
                count = articles.Count,
                articles = articles.Take(5)
            });
        }
        [HttpGet]
        public async Task<IActionResult> TestAuthor(
    int wordpressAuthorId,
    string authorName)
        {
            var author = await _authorResolver.ResolveAsync(
                wordpressAuthorId,
                authorName);

            if (author == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Author could not be resolved."
                });
            }

            return Json(new
            {
                success = true,
                authorId = author.Id,
                authorName = author.Name,
                authorSlug = author.Slug,
                userId = author.UserId
            });
        }
        [HttpGet]
        public async Task<IActionResult> TestCategoryReporter()
        {
            var articles = await _reader.GetArticlesAsync(
                new DateTime(2026, 6, 1),
                new DateTime(2026, 7, 1));

            var wpArticle = articles.FirstOrDefault();

            if (wpArticle == null)
            {
                return Json(new
                {
                    success = false,
                    message = "No WordPress articles found."
                });
            }

            var category =
                await _categoryResolver.ResolveAsync(
                    wpArticle.WordPressCategoryId,
                    wpArticle.CategoryName,
                    wpArticle.CategorySlug);

            var reporters =
                await _reporterResolver.ResolveAsync(
                    wpArticle.Reporters);

            return Json(new
            {
                success = true,

                wordpressPostId =
                    wpArticle.WordPressPostId,

                category = category == null
                    ? null
                    : new
                    {
                        id = category.Id,
                        name = category.Name,
                        slug = category.Slug
                    },

                reporters = reporters.Select(r => new
                {
                    id = r.Id,
                    name = r.Name,
                    slug = r.Slug
                }).ToList()
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import(
    DateTime fromDate,
    DateTime toDate,
    int? take)
        {
            var approach = await _db.SiteSettings.AsNoTracking()
                .Where(x => x.Key == ApproachSettingKey)
                .Select(x => x.Value)
                .FirstOrDefaultAsync();
            if (string.Equals(approach, DeveloperApproach, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "This publisher selected developer-assisted migration. Contact your CMS support team to arrange the migration under your SLA.";
                return RedirectToAction(nameof(Index));
            }

            if (fromDate >= toDate)
            {
                TempData["Error"] =
                    "From Date must be earlier than To Date.";

                return RedirectToAction(nameof(Index));
            }

            if (_migrationState.IsRunning)
            {
                TempData["Error"] =
                    "Another migration operation is already running.";

                return RedirectToAction(nameof(Index));
            }

            var currentUserId =
                User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)
                ?.Value;

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                TempData["Error"] =
                    "Unable to determine the current user.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                _migrationState.Start("Import");

                await _migrationQueue.QueueAsync(
                    new WordPressMigrationJob(
                        WordPressMigrationOperation.Import,
                        fromDate,
                        toDate,
                        currentUserId,
                        take));

                TempData["Success"] =
                    "WordPress import started in the background.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to start WordPress import.");

                TempData["Error"] =
                    "Unable to start WordPress import.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.MigrationState =
                _migrationState;
            ViewBag.MigrationApproach = await _db.SiteSettings.AsNoTracking()
                .Where(x => x.Key == ApproachSettingKey)
                .Select(x => x.Value)
                .FirstOrDefaultAsync() ?? RestApproach;
            var rest = await _restSettings.GetAsync();
            ViewBag.RestBaseUrl = rest.BaseUrl;
            ViewBag.RestUsername = rest.Username;
            ViewBag.HasRestPassword = !string.IsNullOrWhiteSpace(rest.ApplicationPassword);
            ViewBag.DownloadRemoteMedia = rest.DownloadRemoteMedia;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveRestSettings(string baseUrl, string? username, string? applicationPassword, bool downloadRemoteMedia = true)
        {
            try
            {
                await _restSettings.SaveAsync(new BolNews.Application.DTOs.WordPressRestConnectionSettings
                {
                    BaseUrl = baseUrl ?? string.Empty,
                    Username = username,
                    ApplicationPassword = applicationPassword,
                    DownloadRemoteMedia = downloadRemoteMedia
                }, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
                TempData["Success"] = "WordPress REST connection settings saved. The application password is encrypted in the database.";
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveApproach(string approach)
        {
            if (approach is not (RestApproach or DeveloperApproach))
            {
                TempData["Error"] = "Choose a supported migration approach.";
                return RedirectToAction(nameof(Index));
            }

            var setting = await _db.SiteSettings.FirstOrDefaultAsync(x => x.Key == ApproachSettingKey);
            if (setting == null)
            {
                setting = new SiteSetting { Key = ApproachSettingKey };
                _db.SiteSettings.Add(setting);
            }
            setting.Value = approach;
            setting.UpdatedAt = DateTime.UtcNow;
            setting.UpdatedBy = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            await _db.SaveChangesAsync();
            TempData["Success"] = approach == RestApproach
                ? "WordPress REST API selected. It is the default and fallback migration method."
                : "Developer-assisted migration selected. Contact your CMS support team to arrange work under your SLA.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RepairFeaturedImages(
      DateTime fromDate,
      DateTime toDate)
        {
            if (fromDate >= toDate)
            {
                TempData["Error"] =
                    "From Date must be earlier than To Date.";

                return RedirectToAction(nameof(Index));
            }

            if (_migrationState.IsRunning)
            {
                TempData["Error"] =
                    "Another migration operation is already running.";

                return RedirectToAction(nameof(Index));
            }

            _migrationState.Start(
                "Repair Featured Images");

            await _migrationQueue.QueueAsync(
                new WordPressMigrationJob(
                    WordPressMigrationOperation.RepairFeaturedImages,
                    fromDate,
                    toDate));

            TempData["Success"] =
                "Featured image repair started in the background.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NormalizeContent(
    DateTime fromDate,
    DateTime toDate)
        {
            if (fromDate >= toDate)
            {
                TempData["Error"] =
                    "From Date must be earlier than To Date.";

                return RedirectToAction(nameof(Index));
            }

            if (_migrationState.IsRunning)
            {
                TempData["Error"] =
                    "Another migration operation is already running.";

                return RedirectToAction(nameof(Index));
            }

            _migrationState.Start(
                "Normalize Content");

            await _migrationQueue.QueueAsync(
                new WordPressMigrationJob(
                    WordPressMigrationOperation.NormalizeContent,
                    fromDate,
                    toDate));

            TempData["Success"] =
                "Content normalization started in the background.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessInlineMedia(
     DateTime fromDate,
     DateTime toDate)
        {
            if (fromDate >= toDate)
            {
                TempData["Error"] =
                    "From Date must be earlier than To Date.";

                return RedirectToAction(nameof(Index));
            }

            if (_migrationState.IsRunning)
            {
                TempData["Error"] =
                    "Another migration operation is already running.";

                return RedirectToAction(nameof(Index));
            }

            _migrationState.Start(
                "Process Inline Media");

            await _migrationQueue.QueueAsync(
                new WordPressMigrationJob(
                    WordPressMigrationOperation.ProcessInlineMedia,
                    fromDate,
                    toDate));

            TempData["Success"] =
                "Inline media processing started in the background.";

            return RedirectToAction(nameof(Index));
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Abort()
        {
            if (!_migrationState.IsRunning)
            {
                TempData["Error"] =
                    "No migration operation is currently running.";

                return RedirectToAction(nameof(Index));
            }

            _logger.LogWarning(
                "Abort requested. Operation={Operation}",
                _migrationState.Operation);

            _migrationState.RequestAbort();

            TempData["Success"] =
                "Abort requested. The operation will stop shortly.";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public IActionResult Status()
        {
            return Json(new
            {
                isRunning = _migrationState.IsRunning,
                operation = _migrationState.Operation,
                status = _migrationState.Status,

                startTime = _migrationState.StartTime,
                finishTime = _migrationState.FinishTime,

                total = _migrationState.Total,
                imported = _migrationState.Imported,
                repaired = _migrationState.Repaired,
                skipped = _migrationState.Skipped,
                failed = _migrationState.Failed
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult>
    ProcessWordPressVideos(
        DateTime fromDate,
        DateTime toDate)
        {
            if (fromDate >= toDate)
            {
                TempData["Error"] =
                    "From Date must be earlier than To Date.";

                return RedirectToAction(nameof(Index));
            }

            if (_migrationState.IsRunning)
            {
                TempData["Error"] =
                    "Another migration operation is already running.";

                return RedirectToAction(nameof(Index));
            }

            var currentUserId =
                User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)
                ?.Value;

            if (string.IsNullOrWhiteSpace(
                    currentUserId))
            {
                TempData["Error"] =
                    "Unable to determine the current user.";

                return RedirectToAction(nameof(Index));
            }

            _migrationState.Start(
                "Process WordPress Videos");

            await _migrationQueue.QueueAsync(
                new WordPressMigrationJob(
                    WordPressMigrationOperation.ProcessWordPressVideos,
                    fromDate,
                    toDate,
                    currentUserId));

            TempData["Success"] =
                "WordPress video processing started.";

            return RedirectToAction(nameof(Index));
        }
    }
}
