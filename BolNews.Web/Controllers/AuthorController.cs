using BolNews.Application.Interfaces;
using BolNews.Web.Areas.Admin.ViewModels;
using BolNews.Web.Interfaces;
using BolNews.Application.DTOs;
using BolNews.Application.Common.Helpers;
using BolNews.Domain.Common;
using BolNews.Domain.Entities;
using BolNews.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BolNews.Web.Controllers
{
    public class AuthorController : Controller
    {
        private readonly IAuthorService _authorService;
        private readonly IArticleService _articleService;
        private readonly IUrlService _urlService;
        private readonly ISeoService _seoService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IImageService _imageService;
        private readonly IWebHostEnvironment _environment;

        public AuthorController(
            IAuthorService authorService,
            IArticleService articleService,
            IUrlService urlService,
            ISeoService seoService,
            UserManager<ApplicationUser> userManager,
            IImageService imageService,
            IWebHostEnvironment environment)
        {
            _authorService = authorService;
            _articleService = articleService;
            _urlService = urlService;
            _seoService = seoService;
            _userManager = userManager;
            _imageService = imageService;
            _environment = environment;
        }

        [Authorize(Roles = Roles.Author)]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var author = await _authorService.GetAuthorByUserId(_userManager.GetUserId(User)!);
            if (author is null) return NotFound();

            return View(new AuthorVM
            {
                Id = author.Id,
                Name = author.Name,
                Bio = author.Bio,
                JobTitle = author.JobTitle,
                FacebookUrl = author.FacebookUrl,
                InstagramUrl = author.InstagramUrl,
                XUrl = author.XUrl,
                LinkedInUrl = author.LinkedInUrl,
                ProfileImageUrl = author.ProfileImageUrl
            });
        }

        [Authorize(Roles = Roles.Author)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(AuthorVM vm)
        {
            var author = await _authorService.GetAuthorByUserId(_userManager.GetUserId(User)!);
            if (author is null) return NotFound();

            ModelState.Remove(nameof(vm.Name));
            ModelState.Remove(nameof(vm.Email));
            ModelState.Remove(nameof(vm.Password));
            if (!ModelState.IsValid)
            {
                vm.Name = author.Name;
                vm.ProfileImageUrl = author.ProfileImageUrl;
                return View(vm);
            }

            if (vm.ImageFile is not null && !ImageValidator.IsValid(vm.ImageFile, out var imageError))
            {
                ModelState.AddModelError(nameof(vm.ImageFile), imageError);
                vm.Name = author.Name;
                vm.ProfileImageUrl = author.ProfileImageUrl;
                return View(vm);
            }

            await _authorService.UpdateAsync(new AuthorDto
            {
                Id = author.Id,
                UserId = author.UserId,
                Name = author.Name,
                Bio = vm.Bio ?? string.Empty,
                JobTitle = vm.JobTitle,
                FacebookUrl = vm.FacebookUrl,
                InstagramUrl = vm.InstagramUrl,
                XUrl = vm.XUrl,
                LinkedInUrl = vm.LinkedInUrl,
                ProfileImageUrl = author.ProfileImageUrl
            });

            if (vm.ImageFile is not null)
            {
                _imageService.DeleteAuthorImage(author.Id, _environment.WebRootPath);
                using var stream = vm.ImageFile.OpenReadStream();
                var imagePath = await _imageService.SaveAuthorImageAsync(stream, author.Id, _environment.WebRootPath);
                await _authorService.UpdateImageAsync(author.Id, imagePath);
            }

            TempData["Success"] = "Your author profile has been updated.";
            return RedirectToAction(nameof(Profile));
        }

        public async Task<IActionResult> Details(string authorSlug)
        {
            var author = await _authorService.GetBySlugAsync(authorSlug);

            if (author == null)
                return NotFound();

            var articles = await _articleService.GetByAuthorAsync(author.Id);

            var baseUrl = _urlService.GetBaseUrl();

            var vm = new AuthorPageVM
            {
                Name = author.Name,
                Bio = author.Bio,
                ProfileImage = author.ProfileImageUrl,
                Slug = author.Slug,
                JobTitle = author.JobTitle,
                FacebookUrl = author.FacebookUrl,
                InstagramUrl = author.InstagramUrl,
                XUrl = author.XUrl,
                LinkedInUrl = author.LinkedInUrl,
                Articles = articles,
                BaseUrl = baseUrl
            };

            vm.SchemaJson = _seoService.BuildAuthorSchema(vm);

            ViewBag.MetaTitle = author.Name;
            ViewBag.MetaDescription = string.IsNullOrWhiteSpace(author.Bio)
                ? $"Latest articles by {author.Name}"
                : author.Bio;
            ViewBag.CanonicalUrl = $"/author/{author.Slug}";
            ViewBag.OgType = "profile";
            ViewBag.OgImage = author.ProfileImageUrl;

            return View(vm);
        }
    }
}
