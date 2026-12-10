using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BolNews.Domain.Common;
using BolNews.Domain.Entities;
using BolNews.Persistence.Context;
using BolNews.Web.Areas.Admin.ViewModels;
using BolNews.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BolNews.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class UrlRedirectsController(AppDbContext db, UrlRedirectCache redirectCache) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return await ViewIndexAsync(new UrlRedirectVM());
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var redirect = await db.UrlRedirects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (redirect is null) return NotFound();
        return await ViewIndexAsync(new UrlRedirectVM
        {
            Id = redirect.Id,
            SourceUrl = redirect.SourcePath,
            DestinationUrl = redirect.DestinationUrl,
            IsPermanent = redirect.IsPermanent,
            IsEnabled = redirect.IsEnabled
        });
    }

    [HttpGet]
    public async Task<IActionResult> SearchUrls(string? term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Trim().Length < 2)
            return Json(Array.Empty<string>());

        var search = term.Trim();
        var articles = await db.Articles.AsNoTracking()
            .Where(x => x.IsPublished && !x.IsDeleted &&
                        (x.Title.Contains(search) || x.Slug.Contains(search) || x.Category.Slug.Contains(search)))
            .OrderByDescending(x => x.PublishedAt)
            .Take(12)
            .Select(x => new { x.Slug, CategorySlug = x.Category.Slug })
            .ToListAsync();
        var categories = await db.Categories.AsNoTracking()
            .Where(x => !x.IsDeleted && (x.Name.Contains(search) || x.Slug.Contains(search)))
            .OrderBy(x => x.Name)
            .Take(8)
            .Select(x => x.Slug)
            .ToListAsync();

        var urls = articles.SelectMany(x => new[] { $"/{x.CategorySlug}/{x.Slug}", $"/news/{x.CategorySlug}/{x.Slug}" })
            .Concat(categories.SelectMany(x => new[] { $"/{x}", $"/category/{x}", $"/news/{x}" }))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Json(urls);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(UrlRedirectVM input)
    {
        if (!TryNormalizeSource(input.SourceUrl, out var source))
            ModelState.AddModelError(nameof(input.SourceUrl), "Enter a Bolnews.com URL or a local path such as /old-story.");

        if (!TryNormalizeDestination(input.DestinationUrl, out var destination))
            ModelState.AddModelError(nameof(input.DestinationUrl), "Destination must be a local path or an http(s) URL on bolnews.com.");

        if (ModelState.IsValid && string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(input.DestinationUrl), "Source and destination must be different.");

        if (ModelState.IsValid && input.IsEnabled)
        {
            var redirects = await db.UrlRedirects.AsNoTracking()
                .Where(x => x.IsEnabled && x.Id != input.Id)
                .ToDictionaryAsync(x => x.SourcePath, x => x.DestinationUrl, StringComparer.OrdinalIgnoreCase);
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { source };
            var current = GetPath(destination).TrimEnd('/');
            var hasLoop = false;
            while (true)
            {
                if (!visited.Add(current))
                {
                    hasLoop = true;
                    break;
                }
                if (!redirects.TryGetValue(current, out var next)) break;
                current = GetPath(next).TrimEnd('/');
            }
            if (hasLoop)
                ModelState.AddModelError(nameof(input.DestinationUrl), "This destination would create a redirect loop.");
        }

        if (!ModelState.IsValid)
        {
            return await ViewIndexAsync(input);
        }

        var sourceHash = HashSourcePath(source);
        var conflicting = await db.UrlRedirects.AnyAsync(x => x.SourcePathHash == sourceHash && x.Id != input.Id);
        if (conflicting)
        {
            ModelState.AddModelError(nameof(input.SourceUrl), "A redirect from this URL already exists.");
            return await ViewIndexAsync(input);
        }

        UrlRedirect entity;
        if (input.Id.HasValue)
        {
            entity = await db.UrlRedirects.FirstOrDefaultAsync(x => x.Id == input.Id.Value)
                ?? throw new InvalidOperationException("The redirect being edited no longer exists.");
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier);
        }
        else
        {
            entity = new UrlRedirect
            {
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier)
            };
            db.UrlRedirects.Add(entity);
        }

        entity.SourcePath = source;
        entity.SourcePathHash = sourceHash;
        entity.DestinationUrl = destination;
        entity.IsPermanent = input.IsPermanent;
        entity.IsEnabled = input.IsEnabled;
        await db.SaveChangesAsync();
        redirectCache.Invalidate();
        TempData["Success"] = input.Id.HasValue ? "Redirect updated." : "Redirect added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var redirect = await db.UrlRedirects.FindAsync(id);
        if (redirect is not null)
        {
            db.UrlRedirects.Remove(redirect);
            await db.SaveChangesAsync();
            redirectCache.Invalidate();
            TempData["Success"] = "Redirect deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> ViewIndexAsync(UrlRedirectVM form)
    {
        var redirects = await db.UrlRedirects.AsNoTracking()
            .OrderBy(x => x.SourcePath)
            .Select(x => new UrlRedirectVM
            {
                Id = x.Id,
                SourceUrl = x.SourcePath,
                DestinationUrl = x.DestinationUrl,
                IsPermanent = x.IsPermanent,
                IsEnabled = x.IsEnabled
            }).ToListAsync();
        ViewBag.Form = form;
        return View("Index", redirects);
    }

    private static bool TryNormalizeSource(string? value, out string source)
    {
        source = string.Empty;
        if (!TryGetLocalPath(value, out var path) || path == "/" || path.Contains('?') || path.Contains('#') || path.Length > 700)
            return false;
        source = path.TrimEnd('/');
        if (source.Length == 0) source = "/";
        return !source.Contains('\\') && !source.Any(char.IsControl);
    }

    private static bool TryNormalizeDestination(string? value, out string destination)
    {
        destination = string.Empty;
        if (!TryGetLocalPath(value, out var path) || path.Length > 2048 || path.Contains('#') || path.Contains('\\') || path.Any(char.IsControl))
            return false;
        destination = path;
        return true;
    }

    private static bool TryGetLocalPath(string? value, out string path)
    {
        path = string.Empty;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var trimmed = value.Trim();
        if (trimmed.StartsWith('/') && !trimmed.StartsWith("//", StringComparison.Ordinal))
        {
            path = trimmed;
            return Uri.TryCreate("https://bolnews.com" + path, UriKind.Absolute, out _);
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            !(uri.Host.Equals("bolnews.com", StringComparison.OrdinalIgnoreCase) || uri.Host.Equals("www.bolnews.com", StringComparison.OrdinalIgnoreCase)) ||
            !string.IsNullOrEmpty(uri.UserInfo))
            return false;

        path = uri.PathAndQuery;
        return path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal);
    }

    private static string GetPath(string url)
    {
        var queryIndex = url.IndexOf('?');
        return queryIndex >= 0 ? url[..queryIndex] : url;
    }

    private static string HashSourcePath(string sourcePath)
    {
        var canonicalPath = sourcePath.ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalPath))).ToLowerInvariant();
    }
}
