using System.Xml.Linq;
using BolNews.Application.Common;
using BolNews.Application.Interfaces;
using BolNews.Web.Interfaces;

namespace BolNews.Web.Services
{
    public class SitemapService : ISitemapService
    {
        private readonly IArticleService _articleService;
        private readonly IAuthorService _authorService;
        private readonly ICategoryService _categoryService;
        private readonly IUrlService _urlService;
        private readonly ICacheService _cache;
        private readonly ITagService _tagService;
        private readonly SiteProfileService _profiles;

        public SitemapService(
            IArticleService articleService,
            ICategoryService categoryService,
            IUrlService urlService,
            ICacheService cache,
            IAuthorService authorService,
            ITagService tagService,
            SiteProfileService profiles)
        {
            _profiles = profiles;
            _articleService = articleService;
            _categoryService = categoryService;
            _urlService = urlService;
            _cache = cache;
            _authorService = authorService;
            _tagService = tagService;
        }

        // SITEMAP INDEX
        public async Task<string> GenerateSitemapIndexAsync()
        {
            return await _cache.GetOrCreateAsync(
                CacheKeys.Sitemap + "_index",
                async () =>
                {
                    var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
                    var baseUrl = _urlService.GetBaseUrl();

                    var xml = new XDocument(
                        new XElement(ns + "sitemapindex",
                            new XElement(ns + "sitemap",
                                new XElement(ns + "loc", $"{baseUrl}/sitemap-articles.xml")
                            ),
                            new XElement(ns + "sitemap",
                                new XElement(ns + "loc", $"{baseUrl}/sitemap-categories.xml")
                            ),
                            new XElement(ns + "sitemap",
                                new XElement(ns + "loc", $"{baseUrl}/news-sitemap.xml")
                            ),
                            new XElement(ns + "sitemap",
                                new XElement(ns + "loc", $"{baseUrl}/sitemap-authors.xml")
                            ),
                            new XElement(ns + "sitemap",
                                new XElement(ns + "loc", $"{baseUrl}/sitemap-tags.xml")
                            )
                        )
                    );

                    return xml.ToString();
                },
                30
            );
        }

        // ARTICLES SITEMAP
        public async Task<string> GenerateArticleSitemapAsync()
        {
            return await _cache.GetOrCreateAsync(
                CacheKeys.Sitemap + "_articles",
                async () =>
                {
                    var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
                    var baseUrl = _urlService.GetBaseUrl();
                    var articles = await _articleService.GetAllPublishedAsync();

                    var urls = articles.Select(a =>
                        new XElement(ns + "url",
                            new XElement(ns + "loc", $"{baseUrl}/{a.Category.Slug}/{a.Slug}"),
                            new XElement(ns + "lastmod",
                                (a.UpdatedAt ?? a.PublishedAt)?.ToString("yyyy-MM-dd")),
                            new XElement(ns + "changefreq", "hourly"),
                            new XElement(ns + "priority", "0.9")
                        )
                    );

                    return new XDocument(new XElement(ns + "urlset", urls)).ToString();
                },
                10
            );
        }

        // CATEGORY SITEMAP
        public async Task<string> GenerateCategorySitemapAsync()
        {
            return await _cache.GetOrCreateAsync(
                CacheKeys.Sitemap + "_categories",
                async () =>
                {
                    var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
                    var baseUrl = _urlService.GetBaseUrl();
                    var categories = await _categoryService.GetAllAsync();

                    var urls = categories.Select(c =>
                        new XElement(ns + "url",
                            new XElement(ns + "loc", $"{baseUrl}/category/{c.Slug}"),
                            new XElement(ns + "changefreq", "daily"),
                            new XElement(ns + "priority", "0.8")
                        )
                    );

                    return new XDocument(new XElement(ns + "urlset", urls)).ToString();
                },
                60
            );
        }

        public async Task<string> GenerateNewsSitemapAsync()
        {
            return await _cache.GetOrCreateAsync(
                CacheKeys.Sitemap + "_news",
                async () =>
                {
                    var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
                    var newsNs = XNamespace.Get("http://www.google.com/schemas/sitemap-news/0.9");
                    var baseUrl = _urlService.GetBaseUrl();
                    var fromDate = DateTime.UtcNow.AddHours(-48);
                    var articles = await _articleService.GetLatestPublishedAsync(fromDate, 1000);

                    var publicationName = (await _profiles.GetAsync()).SiteName;
                    var urls = articles.Select(a =>
                        new XElement(ns + "url",
                            new XElement(ns + "loc", $"{baseUrl}/{a.Category.Slug}/{a.Slug}"),
                            new XElement(newsNs + "news",
                                new XElement(newsNs + "publication",
                                    new XElement(newsNs + "name", publicationName),
                                    new XElement(newsNs + "language", "en")
                                ),
                                new XElement(newsNs + "publication_date",
                                    a.PublishedAt?.ToString("yyyy-MM-ddTHH:mm:ssZ")),
                                new XElement(newsNs + "title", a.Title)
                            )
                        )
                    );

                    return new XDocument(
                        new XElement(ns + "urlset",
                            new XAttribute(XNamespace.Xmlns + "news", newsNs),
                            urls
                        )
                    ).ToString();
                },
                5
            );
        }

        public async Task<string> GenerateAuthorSitemapAsync()
        {
            return await _cache.GetOrCreateAsync(
                CacheKeys.Sitemap + "_authors",
                async () =>
                {
                    var authors = (await _authorService.GetAll())
                        .Where(a => a.Articles.Any(ar => ar.IsPublished))
                        .ToList();

                    var baseUrl = _urlService.GetBaseUrl();
                    XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

                    var urls = authors.Select(a =>
                        new XElement(ns + "url",
                            new XElement(ns + "loc", $"{baseUrl}/author/{a.Slug}"),
                            new XElement(ns + "lastmod", $"{(a.UpdatedAt ?? a.CreatedAt):yyyy-MM-ddTHH:mm:ssZ}"),
                            new XElement(ns + "changefreq", "weekly"),
                            new XElement(ns + "priority", "0.6")
                        )
                    );

                    return new XDocument(new XElement(ns + "urlset", urls)).ToString();
                },
                60
            );
        }

        public async Task<string> GenerateTagSitemapAsync()
        {
            return await _cache.GetOrCreateAsync(
                CacheKeys.Sitemap + "_tags",
                async () =>
                {
                    var baseUrl = _urlService.GetBaseUrl();
                    XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
                    var publishedTags = await _tagService.GetPublishedTagsAsync();

                    var tagUrls = publishedTags.Select(tag =>
                        new XElement(ns + "url",
                            new XElement(ns + "loc", $"{baseUrl}/tag/{tag.Slug}"),
                            new XElement(ns + "lastmod", tag.LastModified.ToString("yyyy-MM-ddTHH:mm:ssZ")),
                            new XElement(ns + "changefreq", "daily"),
                            new XElement(ns + "priority", "0.6")
                        )
                    );

                    return new XDocument(new XElement(ns + "urlset", tagUrls)).ToString();
                },
                60);
        }
    }
}
