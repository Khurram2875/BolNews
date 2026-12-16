using BolNews.Application.Common;
using BolNews.Application.Interfaces;
using BolNews.Application.Interfaces.Scoring;
using BolNews.Domain.Common;
using BolNews.Domain.Entities;
using BolNews.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace BolNews.Application.Services
{
    public class WorkflowTransitionService : IWorkflowTransitionService
    {
        private readonly IArticleRevisionService _articleRevisionService;
        private readonly INotificationService _notificationService;
        private readonly IArticleScoringService _articleScoringService;
        private readonly ICacheService _cacheService;
        private readonly ILogger<WorkflowTransitionService> _logger;
        private readonly IEditorialWorkflowSettingsProvider _workflowSettings;


        public WorkflowTransitionService(
            IArticleRevisionService articleRevisionService,
            INotificationService notificationService,
            IArticleScoringService articleScoringService, ICacheService cacheService, ILogger<WorkflowTransitionService> logger,
            IEditorialWorkflowSettingsProvider workflowSettings)
        {
            _articleRevisionService = articleRevisionService;
            _notificationService = notificationService;
            _articleScoringService = articleScoringService;
            _cacheService = cacheService;
            _logger = logger;
            _workflowSettings = workflowSettings;
        }

        public async Task ExecuteTransitionAsync(
            Article article,
            ArticleWorkflowStatus targetStatus,
            string currentUserId,
            IList<string> roles,
            string? reason = null)
        {
            var mode = await _workflowSettings.GetModeAsync();
            if (mode == EditorialWorkflowMode.LegacyEditorial && roles.Contains(Roles.Author) && roles.Contains(Roles.SubEditor))
                roles = roles.Where(role => !string.Equals(role, Roles.SubEditor, StringComparison.OrdinalIgnoreCase)).ToList();

            if (!(roles.Contains(Roles.Admin) ||
                  roles.Contains(Roles.Editor) ||
                  roles.Contains(Roles.SubEditor) ||
                  roles.Contains(Roles.Factchecker)))
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized for editorial workflow transitions.");
            }
            if (roles.Contains(Roles.Factchecker))
            {
                if (article.FactCheckerUserId != currentUserId)
                {
                    throw new UnauthorizedAccessException(
                        "This article is not assigned to you.");
                }
            }
            ValidateWorkflowTransition(
                article.WorkflowStatus,
                targetStatus,
                roles);

            await _articleRevisionService.CreateSnapshotAsync(
                article,
                currentUserId,
                workflowState: $"{article.WorkflowStatus} -> {targetStatus}",
                changeReason: reason);

            var now = DateTime.UtcNow;

            var rejectionReason = string.IsNullOrWhiteSpace(reason)
                ? "No reason provided."
                : reason;

            var oldStatus = article.WorkflowStatus;
            article.WorkflowStatus = targetStatus;

            if (targetStatus == ArticleWorkflowStatus.FactCheckPending)
                article.IsFactChecked = false;
            else if (oldStatus == ArticleWorkflowStatus.FactCheckPending &&
                     roles.Contains(Roles.Factchecker) &&
                     targetStatus is ArticleWorkflowStatus.UnderReview or ArticleWorkflowStatus.EditorApprovalPending)
                article.IsFactChecked = true;

            _logger.LogDebug(
                "Applying workflow transition for article {ArticleId}: {OldStatus} to {NewStatus} by {UserId}",
                article.Id,
                oldStatus,
                targetStatus,
                currentUserId);

            article.UpdatedAt = now;
            article.UpdatedBy = currentUserId;

            // Clear old workflow comments by default
            article.WorkflowComment = null;

            // SLA TIMESTAMP TRACKING
            switch (targetStatus)
            {
                case ArticleWorkflowStatus.UnderReview:
                case ArticleWorkflowStatus.EditorApprovalPending:
                    article.ReviewStartedAt = now;
                    break;

                case ArticleWorkflowStatus.FactCheckPending:
                    article.FactCheckStartedAt = now;
                    break;

                case ArticleWorkflowStatus.Approved:
                    article.ApprovedAt = now;
                    break;
            }

            // REJECTION
            if (targetStatus == ArticleWorkflowStatus.Rejected)
            {
                article.IsPublished = false;
                article.WorkflowComment = rejectionReason;

                // clear scheduling if rejected
                article.ScheduledPublishAt = null;
                article.EmbargoUntil = null;

                if (!string.IsNullOrWhiteSpace(article.Author?.UserId))
                {
                    await _notificationService.NotifyAsync(
                        article.Author.UserId,
                        "Article Rejected",
                        $"Your article '{article.Title}' was rejected. Reason: {rejectionReason}",
                        $"/Admin/Articles/Edit/{article.Id}");
                }

                await _articleScoringService.CalculateScoresAsync(article);
                return;
            }

            // APPROVED
            if (targetStatus == ArticleWorkflowStatus.Approved &&
                !string.IsNullOrWhiteSpace(article.Author?.UserId))
            {
                await _notificationService.NotifyAsync(
                    article.Author.UserId,
                    "Article Approved",
                    $"Your article '{article.Title}' has been approved.",
                    $"/Admin/Articles/Edit/{article.Id}");
            }

            // PUBLISH / SCHEDULE / EMBARGO LOGIC
            if (targetStatus == ArticleWorkflowStatus.Published)
            {
                var effectivePublishTime =
                    article.ScheduledPublishAt ?? article.EmbargoUntil;

                // FUTURE publish requested
                if (effectivePublishTime.HasValue &&
                    effectivePublishTime.Value > now)
                {
                    article.IsPublished = false;

                    // keep article approved until scheduler publishes it
                    article.WorkflowStatus = ArticleWorkflowStatus.Approved;

                    article.UpdatedAt = now;
                    article.UpdatedBy = currentUserId;

                    await _articleScoringService.CalculateScoresAsync(article);
                    return;
                }

                // IMMEDIATE publish
                article.IsPublished = true;

                if (!article.PublishedAt.HasValue)
                    article.PublishedAt = now;
                

                if (!string.IsNullOrWhiteSpace(article.Author?.UserId))
                {
                    await _notificationService.NotifyAsync(
                        article.Author.UserId,
                        "Article Published",
                        $"Your article '{article.Title}' is now live.",
                        $"/{article.Category.Slug}/{article.Slug}");
                }
                InvalidatePublicCaches();
            }
             
            await _articleScoringService.CalculateScoresAsync(article);
        }

        private static void ValidateWorkflowTransition(
            ArticleWorkflowStatus current,
            ArticleWorkflowStatus target,
            IList<string> roles)
        {
            if (roles.Contains(Roles.Admin) || roles.Contains(Roles.Editor))
                return;

            if (roles.Contains(Roles.Factchecker) && current == ArticleWorkflowStatus.FactCheckPending)
            {
                var factCheckAllowed =
                    target == ArticleWorkflowStatus.UnderReview ||
                    target == ArticleWorkflowStatus.EditorApprovalPending ||
                    target == ArticleWorkflowStatus.Rejected;
                if (!factCheckAllowed)
                    throw new UnauthorizedAccessException($"Transition from {current} to {target} is not allowed.");
                return;
            }

            if (roles.Contains(Roles.SubEditor))
            {
                var allowed = current switch
                {
                    ArticleWorkflowStatus.Submitted =>
                        target == ArticleWorkflowStatus.UnderReview ||
                        target == ArticleWorkflowStatus.Rejected,

                    ArticleWorkflowStatus.UnderReview =>
                        target == ArticleWorkflowStatus.FactCheckPending ||
                        target == ArticleWorkflowStatus.EditorApprovalPending ||
                        target == ArticleWorkflowStatus.Published ||
                        target == ArticleWorkflowStatus.Rejected,

                    ArticleWorkflowStatus.Approved =>
                        target == ArticleWorkflowStatus.Published ||
                        target == ArticleWorkflowStatus.UnderReview,

                    ArticleWorkflowStatus.EditorApprovalPending => false,

                    _ => false
                };

                if (!allowed)
                {
                    throw new UnauthorizedAccessException(
                        $"Transition from {current} to {target} is not allowed.");
                }

                return;
            }
            if (roles.Contains(Roles.Factchecker))
            {
                var allowed =
                    current == ArticleWorkflowStatus.FactCheckPending &&
                    (
                        target == ArticleWorkflowStatus.UnderReview ||
                        target == ArticleWorkflowStatus.Rejected
                    );

                if (!allowed)
                {
                    throw new UnauthorizedAccessException(
                        $"Transition from {current} to {target} is not allowed.");
                }

                return;
            }
            throw new UnauthorizedAccessException("Workflow transition denied.");
        }
        private void InvalidatePublicCaches()
        {
            _cacheService.Remove(CacheKeys.HomePage);

            _cacheService.Remove(CacheKeys.BreakingNews);

            _cacheService.Remove(CacheKeys.Trending("today"));

            _cacheService.Remove(CacheKeys.Trending("week"));

            _cacheService.Remove(CacheKeys.Trending("month"));

            _cacheService.Remove(CacheKeys.NavbarCategories);

            _cacheService.Remove(CacheKeys.LatestNews(5));

            _cacheService.Remove(CacheKeys.LatestNews(10));

            _cacheService.Remove(CacheKeys.Sitemap);
        }
    }
}
