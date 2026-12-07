using CrimeSearch.Business.Exceptions;
using CrimeSearch.Business.Models.Request;
using CrimeSearch.Business.Models.Response;
using CrimeSearch.Business.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace CrimeSearch.Business.Services
{
    public class CrimeSearchService : ICrimeSearchService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CrimeSearchService> _logger;

        public CrimeSearchService(HttpClient httpClient, ILogger<CrimeSearchService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<IReadOnlyList<CrimeSummary>> GetCrimeSummaryAsync(CrimeSummaryRequest request, CancellationToken cancellationToken = default)
        {
            var url = string.Create(CultureInfo.InvariantCulture,
                $"crimes-street/all-crime?lat={request.Latitude}&lng={request.Longitude}&date={request.Month}");

            try
            {
                using var response = await _httpClient.GetAsync(url, cancellationToken);

                if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                    throw new CrimeSearchApiException(
                        "Too many crimes in this area to return (the API caps results at 10,000). Try a different location.");

                if (response.StatusCode == HttpStatusCode.NotFound)
                    throw new CrimeSearchApiException("No data was found for that location and month.");

                response.EnsureSuccessStatusCode();

                var crimes = await response.Content
                    .ReadFromJsonAsync<List<StreetCrimesResponse>>(cancellationToken: cancellationToken)
                    ?? new List<StreetCrimesResponse>();

                return crimes
                    .GroupBy(c => c.Category)
                    .Select(g => new CrimeSummary { Category = g.Key, Count = g.Count() })
                    .OrderByDescending(s => s.Count)
                    .ToList();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Police API request failed for {Url}", url);
                throw new CrimeSearchApiException("Could not reach the police data service. Please try again later.", ex);
            }
        }
    }
}
