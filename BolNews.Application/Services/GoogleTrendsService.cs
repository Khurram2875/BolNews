using System.Text.Json;
using BolNews.Application.DTOs;
using BolNews.Application.Interfaces;
using BolNews.Application.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Xml.Linq;
using System.Diagnostics;

namespace BolNews.Application.Services
{
    public class GoogleTrendsService : IGoogleTrendsService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly ICacheService _cache;
        private readonly ILogger<GoogleTrendsService> _logger;

        public GoogleTrendsService(HttpClient httpClient, IConfiguration config, ICacheService cache, ILogger<GoogleTrendsService> logger)
        {
            _httpClient = httpClient;
            _apiKey = config["RapidApi:Key"]
                ?? throw new InvalidOperationException("RapidApi:Key is not configured.");
            _cache = cache;
            _logger = logger;
        }

        public async Task<List<string>> GetTrendingTopicsAsync(string geo = "PK")
        {
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");

            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
                RequestUri = new Uri(
                    $"https://google-trends8.p.rapidapi.com/trendings?region_code={geo}&date={today}&hl=en-US"),
                Headers =
                {
                    { "x-rapidapi-key",  _apiKey },
                    { "x-rapidapi-host", "google-trends8.p.rapidapi.com" },
                },
            };

            var timer = Stopwatch.StartNew();
            try
            {
                using var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Google Trends API returned HTTP {StatusCode} for region {Region}", response.StatusCode, geo);
                    return new List<string>();
                }

                var json = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<GoogleTrendsResponse>(json);
                var topics = data?.Trends?.Select(t => t.Title).ToList() ?? new List<string>();
                _logger.LogInformation("Google Trends API request completed for region {Region}: {TopicCount} topics in {ElapsedMs} ms", geo, topics.Count, timer.ElapsedMilliseconds);
                return topics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Google Trends API request failed for region {Region} after {ElapsedMs} ms", geo, timer.ElapsedMilliseconds);
                throw;
            }
        }

        public async Task<List<TrendingTopicDto>> GetTrendingTopicsAsync()
        {
            return await _cache.GetOrCreateAsync("google_trends_pk", async () =>
            {
                var url = "https://trends.google.com/trending/rss?geo=PK";
                var timer = Stopwatch.StartNew();
                try
                {
                var xmlString = await _httpClient.GetStringAsync(url);

                var doc = XDocument.Parse(xmlString);

                XNamespace ht = "https://trends.google.com/trending/rss";

                var items = doc.Descendants("item")
                    .Take(10)
                    .Select(x => new TrendingTopicDto
                    {
                        Title = x.Element("title")?.Value,
                        Traffic = x.Element(ht + "approx_traffic")?.Value,
                        Url = x.Element("link")?.Value,
                        Image = x.Element(ht + "picture")?.Value,
                        Source = x.Element(ht + "picture_source")?.Value
                    })
                    .ToList();

                _logger.LogInformation("Google Trends RSS request completed: {TopicCount} topics in {ElapsedMs} ms", items.Count, timer.ElapsedMilliseconds);
                return items;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Google Trends RSS request failed after {ElapsedMs} ms", timer.ElapsedMilliseconds);
                    throw;
                }

            }, (15));
        }
    }
}

