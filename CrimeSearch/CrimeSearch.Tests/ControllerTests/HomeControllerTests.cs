using CrimeSearch.Business.Exceptions;
using CrimeSearch.Business.Models.Request;
using CrimeSearch.Business.Models.Response;
using CrimeSearch.Business.Services.Interfaces;
using CrimeSearch.Controllers;
using CrimeSearch.Models.Home;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

public class HomeControllerTests
{
    private readonly Mock<ICrimeSearchService> _crimeService = new();
    private readonly HomeController _controller;

    public HomeControllerTests()
    {
        _controller = new HomeController(_crimeService.Object);
    }

    private static CrimeSearchViewModel ValidModel() => new()
    {
        Latitude = 51.5074,
        Longitude = -0.1278,
        Month = "2024-01"
    };

    [Fact]
    public void Index_ReturnsViewWithEmptyViewModel()
    {
        var result = _controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CrimeSearchViewModel>(view.Model);
        Assert.Null(model.Results);
    }

    [Fact]
    public async Task Search_InvalidModelState_ReturnsIndexViewAndDoesNotCallService()
    {
        _controller.ModelState.AddModelError("Latitude", "Please enter a latitude.");
        var model = ValidModel();

        var result = await _controller.Search(model, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", view.ViewName);
        Assert.Same(model, view.Model);
        _crimeService.Verify(s => s.GetCrimeSummaryAsync(
            It.IsAny<CrimeSummaryRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Search_ValidModel_CallsServiceWithInputsAndPopulatesResults()
    {
        IReadOnlyList<CrimeSummary> summaries = new List<CrimeSummary>
        {
            new() { Category = "burglary", Count = 3 },
            new() { Category = "robbery", Count = 1 }
        };

        _crimeService.Setup(s => s.GetCrimeSummaryAsync(
                It.Is<CrimeSummaryRequest>(r =>
                    r.Latitude == 51.5074 &&
                    r.Longitude == -0.1278 &&
                    r.Month == "2024-01"
                ),
                It.IsAny<CancellationToken>())
            ).ReturnsAsync(summaries);

        var result = await _controller.Search(ValidModel(), CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", view.ViewName);
        var model = Assert.IsType<CrimeSearchViewModel>(view.Model);
        Assert.Equal(2, model.Results!.Count);
        Assert.Equal("burglary", model.Results[0].Category);
        Assert.True(_controller.ModelState.IsValid);
        _crimeService.Verify(s => s.GetCrimeSummaryAsync(
            It.Is<CrimeSummaryRequest>(r =>
                r.Latitude == 51.5074 &&
                r.Longitude == -0.1278 &&
                r.Month == "2024-01"
            ),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Search_NoCrimesReturned_SetsEmptyResultsList()
    {
        IReadOnlyList<CrimeSummary> empty = new List<CrimeSummary>();
        _crimeService
            .Setup(s => s.GetCrimeSummaryAsync(It.IsAny<CrimeSummaryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(empty);

        var result = await _controller.Search(ValidModel(), CancellationToken.None);

        var model = Assert.IsType<CrimeSearchViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.NotNull(model.Results);
        Assert.Empty(model.Results!);
    }

    [Fact]
    public async Task Search_ServiceThrowsCrimeApiException_AddsModelErrorAndReturnsView()
    {
        _crimeService
            .Setup(s => s.GetCrimeSummaryAsync(It.IsAny<CrimeSummaryRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new CrimeSearchApiException("The API is down."));

        var result = await _controller.Search(ValidModel(), CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", view.ViewName);
        Assert.False(_controller.ModelState.IsValid);
        var errors = _controller.ModelState[string.Empty]!.Errors;
        Assert.Contains(errors, e => e.ErrorMessage == "The API is down.");
        Assert.Null(((CrimeSearchViewModel)view.Model!).Results);
    }

    [Fact]
    public async Task Search_PassesCancellationTokenToService()
    {
        using var cts = new CancellationTokenSource();
        IReadOnlyList<CrimeSummary> empty = new List<CrimeSummary>();
        _crimeService
            .Setup(s => s.GetCrimeSummaryAsync(It.IsAny<CrimeSummaryRequest>(), cts.Token))
            .ReturnsAsync(empty);

        await _controller.Search(ValidModel(), cts.Token);

        _crimeService.Verify(s => s.GetCrimeSummaryAsync(It.IsAny<CrimeSummaryRequest>(), cts.Token), Times.Once);
    }
}