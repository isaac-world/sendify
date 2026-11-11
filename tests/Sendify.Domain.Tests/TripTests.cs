using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;
using Sendify.Domain.Services;
using Sendify.Domain.Tests.Support;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests;

public class TripStatusTests
{
    [Theory]
    [InlineData(TripState.Active, TripState.Occupied, true)]
    [InlineData(TripState.Active, TripState.Cancelled, true)]
    [InlineData(TripState.Occupied, TripState.Active, true)]
    [InlineData(TripState.Occupied, TripState.Cancelled, true)]
    [InlineData(TripState.Active, TripState.Active, false)]
    [InlineData(TripState.Occupied, TripState.Occupied, false)]
    [InlineData(TripState.Cancelled, TripState.Active, false)]
    [InlineData(TripState.Cancelled, TripState.Occupied, false)]
    [InlineData(TripState.Cancelled, TripState.Cancelled, false)]
    public void CanTransition_WhenPairIsKnown_MatchesTheAllowedSet(TripState from, TripState to, bool allowed)
    {
        TripStatus.CanTransition(from, to).Should().Be(allowed);
    }

    [Fact]
    public void Deactivate_WhenActiveAndOwner_BecomesOccupied()
    {
        var trip = Samples.Trip();

        trip.Deactivate(trip.TravelerId);

        trip.Status.Should().Be(TripStatus.Occupied);
    }

    [Fact]
    public void Reactivate_WhenOccupiedAndOwner_BecomesActive()
    {
        var trip = Samples.Trip(status: TripState.Occupied);

        trip.Reactivate(trip.TravelerId);

        trip.Status.Should().Be(TripStatus.Active);
    }

    [Fact]
    public void Cancel_WhenActiveOrOccupiedAndOwner_BecomesCancelled()
    {
        var active = Samples.Trip();
        var occupied = Samples.Trip(status: TripState.Occupied);

        active.Cancel(active.TravelerId);
        occupied.Cancel(occupied.TravelerId);

        active.Status.Should().Be(TripStatus.Cancelled);
        occupied.Status.Should().Be(TripStatus.Cancelled);
    }

    [Fact]
    public void Reactivate_WhenCancelled_ThrowsAndKeepsCancelled()
    {
        var trip = Samples.Trip(status: TripState.Cancelled);

        var act = () => trip.Reactivate(trip.TravelerId);

        act.Should().Throw<InvalidTripStatusTransitionException>()
            .Which.From.Should().Be(TripState.Cancelled);
        trip.Status.Should().Be(TripStatus.Cancelled);
    }

    [Fact]
    public void Deactivate_WhenActorIsNotOwner_ThrowsAndKeepsActive()
    {
        var trip = Samples.Trip();

        var act = () => trip.Deactivate(Guid.CreateVersion7());

        act.Should().Throw<TripNotOwnerException>();
        trip.Status.Should().Be(TripStatus.Active);
    }

    [Fact]
    public void FromPersisted_WhenValueIsUnknown_Throws()
    {
        var act = () => TripStatus.FromPersisted("Paused");

        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("Active", TripState.Active)]
    [InlineData("Occupied", TripState.Occupied)]
    [InlineData("Cancelled", TripState.Cancelled)]
    public void FromPersisted_WhenValueIsKnown_ReturnsThatStatus(string raw, TripState expected)
    {
        TripStatus.FromPersisted(raw).Value.Should().Be(expected);
    }
}

public class TripTests
{
    [Fact]
    public void Post_WhenFieldsAreValid_StoresActiveTripAndNormalisesCities()
    {
        var result = Trip.Post(
            Guid.CreateVersion7(),
            "  bakı  ",
            "az",
            "  gəncə  ",
            "AZ",
            Samples.TravelDate,
            ["Documents", "documents", "Clothing"],
            5.5m,
            null,
            null,
            true,
            ["WhatsApp", "Call"],
            "  fragile glass  ",
            null,
            Samples.Today,
            Samples.Now);

        result.IsSuccess.Should().BeTrue();
        var trip = result.Value;
        trip.Status.Should().Be(TripStatus.Active);
        trip.FromCity.Value.Should().Be("Bakı");
        trip.ToCity.Value.Should().Be("Gəncə");
        trip.FromCountry.Value.Should().Be("AZ");
        trip.Price.IsNegotiable.Should().BeTrue();
        trip.Price.Amount.Should().BeNull();
        trip.AcceptedParcelTypes.Should().Equal(ParcelType.Documents, ParcelType.Clothing);
        trip.ContactChannels.Should().Equal(ContactChannel.WhatsApp, ContactChannel.Call);
        trip.Notes.Should().Be("fragile glass");
        trip.MaxWeight.Value.Should().Be(5.5m);
        trip.ExpiresAtUtc.Should().Be(new DateTimeOffset(2026, 12, 16, 20, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Post_WhenRequiredFieldsAreMissing_ReturnsEveryValidationCode()
    {
        var result = Trip.Post(
            Guid.CreateVersion7(),
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            true,
            null,
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.IsFailure.Should().BeTrue();
        result.Errors.Select(error => error.Code).Should().BeEquivalentTo(
        [
            ErrorCodes.TripFromCityRequired,
            ErrorCodes.TripToCityRequired,
            ErrorCodes.TripFromCountryRequired,
            ErrorCodes.TripToCountryRequired,
            ErrorCodes.TripTravelDateRequired,
            ErrorCodes.TripParcelTypesRequired,
            ErrorCodes.TripWeightRequired,
            ErrorCodes.TripContactChannelsRequired,
        ]);
    }

    [Fact]
    public void Post_WhenTravelDateIsPast_ReturnsPastDate()
    {
        var result = Trip.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            new DateOnly(2026, 1, 1),
            ["Documents"],
            5m,
            20m,
            "AZN",
            false,
            ["WhatsApp"],
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Equal(ErrorCodes.TripTravelDateInPast);
    }

    [Fact]
    public void Post_WhenEmailChannelHasNoAddress_ReturnsEmailRequired()
    {
        var result = Trip.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            Samples.TravelDate,
            ["Food"],
            1m,
            0m,
            "USD",
            false,
            ["Email"],
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Equal(ErrorCodes.TripEmailRequired);
    }

    [Fact]
    public void Post_WhenCurrencyIsUnsupported_ReturnsCurrencyError()
    {
        var result = Trip.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            Samples.TravelDate,
            ["1"],
            0m,
            -1m,
            "GBP",
            false,
            ["Smoke"],
            new string('n', FieldLimits.NotesMaxLength + 1),
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().BeEquivalentTo(
        [
            ErrorCodes.TripParcelTypeInvalid,
            ErrorCodes.TripWeightInvalid,
            ErrorCodes.TripPriceInvalid,
            ErrorCodes.TripCurrencyUnsupported,
            ErrorCodes.TripContactChannelInvalid,
            ErrorCodes.TripNotesTooLong,
        ]);
    }

    [Fact]
    public void IsExpired_WhenNowReachesExpiry_ReturnsTrue()
    {
        var trip = Samples.Trip();

        trip.IsExpired(trip.ExpiresAtUtc.AddTicks(-1)).Should().BeFalse();
        trip.IsExpired(trip.ExpiresAtUtc).Should().BeTrue();
    }

    [Fact]
    public void Post_WhenTravelerIsEmpty_ReturnsTravelerRequired()
    {
        var result = Trip.Post(
            Guid.Empty,
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            Samples.TravelDate,
            ["Documents"],
            5m,
            20m,
            "eur",
            false,
            ["Telegram"],
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Equal(ErrorCodes.TripTravelerRequired);
    }

    [Fact]
    public void Post_WhenPriceIsMissingAndNotNegotiable_ReturnsPriceRequired()
    {
        var result = Trip.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            Samples.TravelDate,
            ["Documents"],
            5m,
            null,
            null,
            false,
            ["WhatsApp"],
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Equal(ErrorCodes.TripPriceRequired);
    }

    [Fact]
    public void Post_WhenCityExceedsTheLimit_ReturnsCityTooLong()
    {
        var longCity = new string('a', FieldLimits.CityNameMaxLength + 1);
        var result = Trip.Post(
            Guid.CreateVersion7(),
            longCity,
            "GE",
            "Istanbul",
            "TR",
            Samples.TravelDate,
            ["Documents"],
            5m,
            null,
            null,
            true,
            ["WhatsApp"],
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Contain(ErrorCodes.CityTooLong);
    }
}
