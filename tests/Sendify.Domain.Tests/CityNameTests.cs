using Sendify.Domain.Cities;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests;

public class CityNameTests
{
    [Theory]
    [InlineData("  bakı  ", "Bakı")]
    [InlineData("BAKI", "Bakı")]
    [InlineData("bakı", "Bakı")]
    [InlineData("baki", "Baki")]
    [InlineData("  gəncə  ", "Gəncə")]
    [InlineData("GANJA", "Ganja")]
    [InlineData("баку", "Баку")]
    [InlineData("bakı   şəhəri", "Bakı Şəhəri")]
    public void Create_WhenGivenRawText_AppliesAzerbaijaniTitleCase(string input, string expected)
    {
        CityName.Create(input).Value.Value.Should().Be(expected);
    }

    [Fact]
    public void ToSearchKey_WhenLettersHaveDiacritics_StripsCombiningMarksOnly()
    {
        CityNameNormalizer.ToSearchKey("İstanbul").Should().Be("Istanbul");
        CityNameNormalizer.ToSearchKey("Şəki").Should().Be("Səki");
        CityName.Create("İstanbul").Value.SearchKey.Should().Be("Istanbul");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_WhenBlank_ReturnsRequired(string? input)
    {
        CityName.Create(input).Errors.Should().ContainSingle().Which.Code.Should().Be(ErrorCodes.CityRequired);
    }

    [Fact]
    public void Create_WhenLongerThanLimit_ReturnsTooLong()
    {
        var input = new string('a', FieldLimits.CityNameMaxLength + 1);

        CityName.Create(input).Errors.Should().ContainSingle().Which.Code.Should().Be(ErrorCodes.CityTooLong);
    }
}

public class CityCatalogueTests
{
    [Theory]
    [InlineData("Baku", "Bakı")]
    [InlineData("Баку", "Bakı")]
    [InlineData("BAKI", "Bakı")]
    [InlineData("bakı", "Bakı")]
    [InlineData("Ganja", "Gəncə")]
    [InlineData("Gence", "Gəncə")]
    [InlineData("Sumgait", "Sumqayıt")]
    [InlineData("SUMGAIT", "Sumqayıt")]
    [InlineData("NAKHCHIVAN", "Naxçıvan")]
    [InlineData("baki", "Baki")]
    [InlineData("Lankaran", "Lənkəran")]
    [InlineData("Nakhchivan", "Naxçıvan")]
    [InlineData("  tbilisi ", "Tbilisi")]
    public void Resolve_WhenAliasOrCanonical_ReturnsCanonical(string input, string expected)
    {
        CityCatalogue.FromSeed().Resolve(input).Value.Should().Be(expected);
    }

    [Fact]
    public void Seed_ContainsEveryAliasFromTheSpec()
    {
        CityAliasSeed.All.Select(alias => (alias.Canonical, alias.Alias)).Should().BeEquivalentTo(
        [
            ("Bakı", "Baku"),
            ("Bakı", "Баку"),
            ("Gəncə", "Ganja"),
            ("Gəncə", "Gence"),
            ("Sumqayıt", "Sumgait"),
            ("Lənkəran", "Lankaran"),
            ("Naxçıvan", "Nakhchivan"),
        ]);
    }

    [Fact]
    public void FromAliases_WhenSameAliasMapsTwice_Throws()
    {
        var first = CityAlias.Create(Guid.CreateVersion7(), "Bakı", "Baku");
        var second = CityAlias.Create(Guid.CreateVersion7(), "Gəncə", "Baku");

        var act = () => CityCatalogue.FromAliases([first, second]);

        act.Should().Throw<InvalidOperationException>().WithMessage(ErrorCodes.CityAliasConflict);
    }

    [Fact]
    public void Create_WhenAliasEqualsCanonical_Throws()
    {
        var act = () => CityAlias.Create(Guid.CreateVersion7(), "Bakı", "bakı");

        act.Should().Throw<ArgumentException>().WithMessage(ErrorCodes.CityAliasIdentical);
    }

    [Fact]
    public void Resolve_WhenUnknown_ReturnsNormalisedValue()
    {
        CityCatalogue.Empty.Resolve("  tbilisi ").Value.Should().Be("Tbilisi");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Resolve_WhenBlank_ReturnsCityRequired(string? input)
    {
        CityCatalogue.Empty.Resolve(input).Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ErrorCodes.CityRequired);
    }
}
