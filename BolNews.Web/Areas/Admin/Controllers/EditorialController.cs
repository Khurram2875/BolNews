using BolNews.Application.Interfaces;
using BolNews.Domain.Common;
using BolNews.Domain.Entities;
using BolNews.Domain.Enums;
using BolNews.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BolNews.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles =
    Roles.Admin + "," +
    Roles.Editor + "," +
    Roles.SubEditor + "," +
    Roles.Factchecker)]
    public class EditorialController : Controller
    {
        private readonly IArticleService _articleService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IOperationalAnalyticsService _analyticsService;
        private readonly ICacheService _cacheService;
        private readonly IEditorialCategoryConfigurationService _editorialCategoryConfigurationService;
        private readonly ICategoryService _categoryService;

        public EditorialController(IArticleService articleService, UserManager<ApplicationUser> userManager, 
            IOperationalAnalyticsService analyticsService, ICacheService cacheService,
            IEditorialCategoryConfigurationService editorialCategoryConfigurationService,
            ICategoryService categoryService)
        {
            _articleService = articleService;
            _userManager = userManager;
            _analyticsService = analyticsService;
            _cacheService = cacheService;
            _editorialCategoryConfigurationService = editorialCategoryConfigurationService;
            _categoryService = categoryService;

        }

        public async Task<IActionResult> Index(string filter = "all")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var currentUserId = _userManager.GetUserId(User);
            var roles = await _userManager.GetRolesAsync(user);
            var admins = (await _userManager.GetUsersInRoleAsync(Roles.Admin)).Where(x => x.EmailConfirmed).ToList();
            var editors = (await _userManager.GetUsersInRoleAsync(Roles.Editor)).Where(x => x.EmailConfirmed).ToList();
            var subEditors = (await _userManager.GetUsersInRoleAsync(Roles.SubEditor)).Where(x => x.EmailConfirmed).ToList();
            var factChecker = (await _userManager.GetUsersInRoleAsync(Roles.Factchecker)).Where(x => x.EmailConfirmed).ToList();

            var queue = await _articleService.GetEditorialQueueAsync(roles);
            var isFactcheckerOnly =
                roles.Contains(Roles.Factchecker) &&
                !roles.Any(role =>
                    role == Roles.Admin ||
                    role == Roles.Editor ||
                    role == Roles.SubEditor);

            if (isFactcheckerOnly)
            {
                queue = queue
                    .Where(x =>
                        x.WorkflowStatus == ArticleWorkflowStatus.FactCheckPending &&
                        (string.IsNullOrWhiteSpace(x.FactCheckerUserId) ||
                         x.FactCheckerUserId == user.Id))
                    .ToList();
            }
            switch (filter.ToLower())
            {
                case "mine":
                    queue = queue
                        .Where(x =>
                            x.ReviewerUserId == user.Id ||
                            x.FactCheckerUserId == user.Id)
                        .ToList();
                    break;

                case "unassigned":
                    queue = queue
                        .Where(x =>
                            string.IsNullOrWhiteSpace(x.ReviewerUserId) ||
                            string.IsNullOrWhiteSpace(x.FactCheckerUserId))
                        .ToList();
                    break;
            }
            var vm = new EditorialDashboardVM
            {
                Submitted = queue
                        .Where(x => x.WorkflowStatus == ArticleWorkflowStatus.Submitted)
                        .ToList(),

                UnderReview = queue
                        .Where(x => x.WorkflowStatus == ArticleWorkflowStatus.UnderReview)
                        .ToList(),

                FactCheckPending = queue
                        .Where(x => x.WorkflowStatus == ArticleWorkflowStatus.FactCheckPending)
                        .ToList(),

                MyFactChecks = queue
                        .Where(x => x.WorkflowStatus == ArticleWorkflowStatus.FactCheckPending
                        && x.FactCheckerUserId == user.Id)
                        .ToList(),

                Approved = queue
                        .Where(x => x.WorkflowStatus == ArticleWorkflowStatus.Approved)
                        .ToList(),

                EditorApprovalPending = queue
                        .Where(x => x.WorkflowStatus == ArticleWorkflowStatus.EditorApprovalPending)
                        .ToList(),

                PublishedToday = 0, // temporary placeholder

                Analytics = await _analyticsService.GetAnalyticsAsync()

            };

            vm.MyFactChecks = vm.FactCheckPending
              .Where(x => x.FactCheckerUserId == currentUserId)
              .ToList();

            var editorialUsers = admins
                .Concat(editors)
                .Concat(subEditors)
                .Concat(factChecker)
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .ToList();
            ViewBag.EditorialUsers = editorialUsers;
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.CurrentFilter = filter;
            return View(vm);
        }

        [HttpGet]
        [Authorize(Roles = Roles.Factchecker)]
        public async Task<IActionResult> FactCheckReview(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var article = await _articleService.GetEntityByIdAsync(id);
            if (article == null)
                return NotFound();

            if (article.WorkflowStatus != ArticleWorkflowStatus.FactCheckPending ||
                article.FactCheckerUserId != user.Id)
            {
                return Forbid();
            }

            var model = await _articleService.GetByIdAsync(id);
            return model == null ? NotFound() : View(model);
        }
       

        [HttpGet]
        [Authorize(Roles = Roles.Admin + "," + Roles.Editor)]
        public async Task<IActionResult> CategoryConfiguration()
        {
            var categories = await _categoryService.GetAllAsync();

            var configurations =
                await _editorialCategoryConfigurationService.GetAllAsync();

            ViewBag.Categories = categories
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.Name)
                .ToList();

            ViewBag.CategoryConfigurations = configurations;

            return View();
        }
        [HttpPost]
        [Authorize(Roles = Roles.Admin + "," + Roles.Editor)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCategoryConfiguration(string placementType,List<int> categoryIds)
        {
            if (string.IsNullOrWhiteSpace(placementType))
            {
                TempData["Error"] =
                    "Placement type is required.";

                return RedirectToAction(
                    nameof(CategoryConfiguration));
            }

            var allowedPlacementTypes = new[]
            {
                EditorialPlacementKeys.HomepageTopStory,
                EditorialPlacementKeys.HomepageSecondaryStory,
                EditorialPlacementKeys.HomepageFeaturedStory
            };

            if (!allowedPlacementTypes.Contains(placementType))
            {
                TempData["Error"] =
                    "Invalid placement type.";

                return RedirectToAction(
                    nameof(CategoryConfiguration));
            }

            await _editorialCategoryConfigurationService.SaveAsync(
                placementType,
                categoryIds ?? new List<int>());

            BolNews.Application.Common.CacheServiceExtensions.InvalidateHomePage(
    _cacheService);

            TempData["Success"] =
                "Homepage category configuration saved successfully.";

            return RedirectToAction(
                nameof(CategoryConfiguration));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transition(int articleId, ArticleWorkflowStatus targetStatus, string? reason = null, DateTime? scheduledPublishAt = null,
                DateTime? embargoUntil = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains(Roles.Factchecker) &&
                targetStatus == ArticleWorkflowStatus.Rejected &&
                string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Add the factual discrepancy before rejecting this article.";
                return RedirectToAction(nameof(Index));
            }

            if (scheduledPublishAt.HasValue)
            {
                scheduledPublishAt = DateTime.SpecifyKind(
                    scheduledPublishAt.Value,
                    DateTimeKind.Local)
                    .ToUniversalTime();
            }

            if (embargoUntil.HasValue)
            {
                embargoUntil = DateTime.SpecifyKind(
                    embargoUntil.Value,
                    DateTimeKind.Local)
                    .ToUniversalTime();
            }
            if (scheduledPublishAt.HasValue && embargoUntil.HasValue)
            {
                TempData["Error"] =
                    "Choose either Scheduled Publish OR Embargo, not both.";

                return RedirectToAction(nameof(Index));
            }
            await _articleService.TransitionWorkflowAsync(
                articleId,
                targetStatus,
                user.Id,
                roles,
                reason, 
                scheduledPublishAt,
                embargoUntil);

            BolNews.Application.Common.CacheServiceExtensions.InvalidateHomePage(_cacheService);

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignReviewer(int articleId, string reviewerUserId)
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user);

            await _articleService.AssignReviewerAsync(
                articleId,
                reviewerUserId,
                user.Id,
                roles);

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignFactChecker(int articleId, string factCheckerUserId)
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user);

            await _articleService.AssignFactCheckerAsync(
                articleId,
                factCheckerUserId,
                user.Id,
                roles);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = Roles.Factchecker)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakeFactCheck(int articleId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var roles = await _userManager.GetRolesAsync(user);
            await _articleService.AssignFactCheckerAsync(
                articleId,
                user.Id,
                user.Id,
                roles);

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelSchedule(int articleId)
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user);

            await _articleService.CancelScheduleAsync(
                articleId,
                user.Id,
                roles);

            return RedirectToAction(nameof(Index));
        }
    }
}
