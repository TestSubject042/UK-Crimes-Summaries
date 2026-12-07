using CrimeSearch.Models.Home;
using System.ComponentModel.DataAnnotations;
using Xunit;

public class CrimeSearchViewModelValidationTests
{
    private static List<ValidationResult> Validate(CrimeSearchViewModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static CrimeSearchViewModel ValidModel() => new()
    {
        Latitude = 51.5,
        Longitude = -0.12,
        Month = DateTime.UtcNow.AddMonths(-3).ToString("yyyy-MM")
    };

    [Fact]
    public void ValidModel_HasNoErrors()
    {
        Assert.Empty(Validate(ValidModel()));
    }

    [Fact]
    public void MissingLatitude_IsInvalid()
    {
        var model = ValidModel();
        model.Latitude = null;

        var errors = Validate(model);

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.Latitude)));
    }

    [Fact]
    public void MissingLongitude_IsInvalid()
    {
        var model = ValidModel();
        model.Longitude = null;

        var errors = Validate(model);

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.Longitude)));
    }

    [Theory]
    [InlineData(48.999)]
    [InlineData(61.001)]
    public void LatitudeOutOfRange_IsInvalid(double latitude)
    {
        var model = ValidModel();
        model.Latitude = latitude;

        Assert.Contains(Validate(model), e => e.MemberNames.Contains(nameof(model.Latitude)));
    }

    [Theory]
    [InlineData(49)]
    [InlineData(55)]
    [InlineData(61)]
    public void LatitudeWithinRange_IsValid(double latitude)
    {
        var model = ValidModel();
        model.Latitude = latitude;

        Assert.Empty(Validate(model));
    }

    [Theory]
    [InlineData(-9.001)]
    [InlineData(2.001)]
    public void LongitudeOutOfRange_IsInvalid(double longitude)
    {
        var model = ValidModel();
        model.Longitude = longitude;

        Assert.Contains(Validate(model), e => e.MemberNames.Contains(nameof(model.Longitude)));
    }

    [Theory]
    [InlineData(-9)]
    [InlineData(0)]
    [InlineData(2)]
    public void LongitudeWithinRange_IsValid(double longitude)
    {
        var model = ValidModel();
        model.Longitude = longitude;

        Assert.Empty(Validate(model));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingMonth_IsInvalid(string? month)
    {
        var model = ValidModel();
        model.Month = month;

        Assert.Contains(Validate(model), e => e.MemberNames.Contains(nameof(model.Month)));
    }

    [Fact]
    public void FutureMonth_IsInvalid()
    {
        var model = ValidModel();
        model.Month = DateTime.UtcNow.AddMonths(1).ToString("yyyy-MM");

        var errors = Validate(model);

        Assert.Contains(errors, e => e.ErrorMessage == "The month cannot be in the future.");
    }

    [Fact]
    public void CurrentMonth_IsValid()
    {
        var model = ValidModel();
        model.Month = DateTime.UtcNow.ToString("yyyy-MM");

        Assert.Empty(Validate(model));
    }

    [Fact]
    public void PastMonth_IsValid()
    {
        var model = ValidModel();
        model.Month = "2020-01";

        Assert.Empty(Validate(model));
    }

    [Theory]
    [InlineData("not-a-month")]
    [InlineData("2024-13")]
    [InlineData("01-2024")]
    public void MalformedMonth_IsInvalid(string month)
    {
        var model = ValidModel();
        model.Month = month;

        Assert.Contains(Validate(model), e => e.ErrorMessage == "Please enter a valid month.");
    }
}