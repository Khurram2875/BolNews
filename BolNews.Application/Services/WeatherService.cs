using System.Net.Http.Json;
using BolNews.Application.DTOs;
using BolNews.Application.Interfaces;
using BolNews.Application.Models;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace BolNews.Application.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _http;
        private readonly ICacheService _cache;
        private readonly string _apiKey;
        private readonly ILogger<WeatherService> _logger;

        public WeatherService(HttpClient http, ICacheService cache, IOptions<WeatherApiOptions> options, ILogger<WeatherService> logger)
        {
            _http = http;
            _cache = cache;
            _apiKey = options.Value.Key;
            _logger = logger;
        }

        public async Task<WeatherDto> GetWeatherAsync(string city)
        {
            return await _cache.GetOrCreateAsync(
                $"weather_{city}",
                async () =>
                {
                    var url = $"https://api.weatherapi.com/v1/current.json?key={_apiKey}&q={Uri.EscapeDataString(city)}&aqi=no";
                    var timer = Stopwatch.StartNew();
                    HttpResponseMessage httpResponse;
                    try
                    {
                        httpResponse = await _http.GetAsync(url);
                    }
                    catch (HttpRequestException ex)
                    {
                        _logger.LogError("Weather provider request failed for city {City} ({ErrorType}) after {ElapsedMs} ms", city, ex.GetType().Name, timer.ElapsedMilliseconds);
                        throw;
                    }

                    using (httpResponse)
                    {
                    if (!httpResponse.IsSuccessStatusCode)
                    {
                        _logger.LogWarning("Weather provider returned HTTP {StatusCode} for city {City} after {ElapsedMs} ms", httpResponse.StatusCode, city, timer.ElapsedMilliseconds);
                        return new WeatherDto { City = city };
                    }

                    WeatherApiResponse? response;
                    try
                    {
                        response = await httpResponse.Content.ReadFromJsonAsync<WeatherApiResponse>();
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        _logger.LogError("Weather provider returned invalid JSON for city {City} ({ErrorType})", city, ex.GetType().Name);
                        throw;
                    }

                    if (response == null)
                        return new WeatherDto { City = city };

                    _logger.LogInformation("Weather provider request completed for city {City} in {ElapsedMs} ms", city, timer.ElapsedMilliseconds);
                    return new WeatherDto
                    {
                        City = response.Location?.Name ?? city,
                        Temperature = (int)response.Current.Temp_C,
                        FeelsLike = (int)response.Current.Feelslike_C,
                        Humidity = (int)response.Current.Humidity,
                        Condition = response.Current.Condition?.Text ?? string.Empty,
                        WindMph = (double)response.Current.Wind_MPH,
                        Icon = response.Current.Condition?.Icon ?? string.Empty
                    };
                    }
                },
                20
            );
        }
    }
}
