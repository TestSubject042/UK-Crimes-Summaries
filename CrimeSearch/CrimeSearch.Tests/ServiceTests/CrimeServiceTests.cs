using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using CrimeSearch.Business.Exceptions;
using CrimeSearch.Business.Services;
using CrimeSearch.Business.Models.Request;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Xunit;

public class CrimeServiceTests
{
    private readonly Mock<HttpMessageHandler> _handler = new();
    private readonly Mock<ILogger<CrimeSearchService>> _logger = new();
    private HttpRequestMessage? _lastRequest;

    private CrimeSearchService CreateService()
    {
        var client = new HttpClient(_handler.Object)
        {
            BaseAddress = new Uri("https://data.police.uk/api/")
        };
        return new CrimeSearchService(client, _logger.Object);
    }

    private void SetupResponse(HttpStatusCode status, string content = "[]")
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => _lastRequest = req)
            .ReturnsAsync(() => new HttpResponseMessage(status)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            });
    }

    private static string CrimesJson(params string[] categories) =>
        JsonSerializer.Serialize(categories.Select(c => new { category = c, month = "2024-01" }));

    [Fact]
    public async Task GetCrimeSummaryAsync_GroupsByCategoryAndOrdersByCountDescending()
    {
        SetupResponse(HttpStatusCode.OK,
            CrimesJson("burglary", "robbery", "burglary", "shoplifting", "burglary", "robbery"));

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var result = await CreateService().GetCrimeSummaryAsync(request);

        Assert.Collection(result,
            r => { Assert.Equal("burglary", r.Category); Assert.Equal(3, r.Count); },
            r => { Assert.Equal("robbery", r.Category); Assert.Equal(2, r.Count); },
            r => { Assert.Equal("shoplifting", r.Category); Assert.Equal(1, r.Count); });
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_EmptyArray_ReturnsEmptyList()
    {
        SetupResponse(HttpStatusCode.OK, "[]");

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var result = await CreateService().GetCrimeSummaryAsync(request);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_NullJsonBody_ReturnsEmptyList()
    {
        SetupResponse(HttpStatusCode.OK, "null");

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var result = await CreateService().GetCrimeSummaryAsync(request);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_BuildsExpectedUrl()
    {
        SetupResponse(HttpStatusCode.OK);

        var request = new CrimeSummaryRequest { Latitude = 51.5074, Longitude = -0.1278, Month = "2024-01" };
        var result = await CreateService().GetCrimeSummaryAsync(request);

        Assert.Equal(
            "https://data.police.uk/api/crimes-street/all-crime?lat=51.5074&lng=-0.1278&date=2024-01",
            _lastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_UsesInvariantCultureForCoordinates()
    {
        SetupResponse(HttpStatusCode.OK);
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE"); // uses a comma as the decimal separator

            var request = new CrimeSummaryRequest { Latitude = 51.5074, Longitude = -0.1278, Month = "2024-01" };
            await CreateService().GetCrimeSummaryAsync(request);

            Assert.Contains("lat=51.5074", _lastRequest!.RequestUri!.Query);
            Assert.Contains("lng=-0.1278", _lastRequest.RequestUri.Query);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_ServiceUnavailable_ThrowsTooManyCrimesMessage()
    {
        SetupResponse(HttpStatusCode.ServiceUnavailable);

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var ex = await Assert.ThrowsAsync<CrimeSearchApiException>(() => CreateService().GetCrimeSummaryAsync(request));

        Assert.Contains("Too many crimes", ex.Message);
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_NotFound_ThrowsNoDataMessage()
    {
        SetupResponse(HttpStatusCode.NotFound);

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var ex = await Assert.ThrowsAsync<CrimeSearchApiException>(() => CreateService().GetCrimeSummaryAsync(request));

        Assert.Contains("No data was found", ex.Message);
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_OtherErrorStatus_ThrowsCrimeApiExceptionAndLogs()
    {
        SetupResponse(HttpStatusCode.InternalServerError);

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var ex = await Assert.ThrowsAsync<CrimeSearchApiException>(() => CreateService().GetCrimeSummaryAsync(request));

        Assert.IsType<HttpRequestException>(ex.InnerException);
        VerifyLogged(LogLevel.Error, Times.Once());
    }

    [Fact]
    public async Task GetCrimeSummaryAsync_NetworkFailure_ThrowsCrimeApiExceptionAndLogs()
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("connection refused"));

        var request = new CrimeSummaryRequest { Latitude = 51.5, Longitude = -0.12, Month = "2024-01" };
        var ex = await Assert.ThrowsAsync<CrimeSearchApiException>(() => CreateService().GetCrimeSummaryAsync(request));

        Assert.Contains("Could not reach", ex.Message);
        Assert.IsType<HttpRequestException>(ex.InnerException);
        VerifyLogged(LogLevel.Error, Times.Once());
    }

    private void VerifyLogged(LogLevel level, Times times) =>
        _logger.Verify(l => l.Log(
            level,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);
}