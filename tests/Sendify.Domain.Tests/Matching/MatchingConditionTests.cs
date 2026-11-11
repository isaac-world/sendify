using Sendify.Domain.Enums;
using Sendify.Domain.Services;
using Sendify.Domain.Tests.Support;

namespace Sendify.Domain.Tests.Matching;

public class DepartureCityMatchTests
{
    [Fact]
    public void Evaluate_WhenDepartureCitiesMatch_DoesNotFailDeparture()
    {
        var decision = Samples.Decide(Samples.Trip(fromCity: "Tbilisi"), Samples.Request(fromCity: "Tbilisi"));

        decision.Failed(MatchCondition.DepartureCity).Should().BeFalse();
        decision.IsMatch.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_WhenDepartureCitiesDiffer_FailsDeparture()
    {
        var decision = Samples.Decide(Samples.Trip(fromCity: "Tbilisi"), Samples.Request(fromCity: "Istanbul"));

        decision.IsMatch.Should().BeFalse();
        decision.FailedConditions.Should().Contain(MatchCondition.DepartureCity);
    }

    [Fact]
    public void Evaluate_WhenDepartureUsesAnAlias_Matches()
    {
        var decision = Samples.Decide(
            Samples.Trip(fromCity: "Baku", toCity: "Ganja"),
            Samples.Request(fromCity: "Bakı", toCity: "Gəncə"),
            CityCatalogue.FromSeed());

        decision.Failed(MatchCondition.DepartureCity).Should().BeFalse();
        decision.Failed(MatchCondition.DestinationCity).Should().BeFalse();
        decision.IsMatch.Should().BeTrue();
    }
}

public class DestinationCityMatchTests
{
    [Fact]
    public void Evaluate_WhenDestinationCitiesMatch_DoesNotFailDestination()
    {
        var decision = Samples.Decide(Samples.Trip(toCity: "Istanbul"), Samples.Request(toCity: "Istanbul"));

        decision.Failed(MatchCondition.DestinationCity).Should().BeFalse();
    }

    [Fact]
    public void Evaluate_WhenDestinationCitiesDiffer_FailsDestination()
    {
        var decision = Samples.Decide(Samples.Trip(toCity: "Istanbul"), Samples.Request(toCity: "Ankara"));

        decision.IsMatch.Should().BeFalse();
        decision.FailedConditions.Should().Equal(MatchCondition.DestinationCity);
    }
}

public class TravelDateMatchTests
{
    [Theory]
    [InlineData(2026, 12, 15, true)]
    [InlineData(2026, 12, 20, true)]
    [InlineData(2026, 12, 21, false)]
    public void Evaluate_WhenTravelDateIsComparedWithDeadline_RequiresDateOnOrBeforeDeadline(
        int year,
        int month,
        int day,
        bool matches)
    {
        var decision = Samples.Decide(
            Samples.Trip(travelDate: new DateOnly(year, month, day)),
            Samples.Request(deadline: new DateOnly(2026, 12, 20)));

        decision.IsMatch.Should().Be(matches);
        decision.Failed(MatchCondition.TravelDate).Should().Be(!matches);
    }
}

public class ParcelTypeMatchTests
{
    [Fact]
    public void Evaluate_WhenTripAcceptsTheParcelType_Matches()
    {
        var decision = Samples.Decide(
            Samples.Trip(parcelTypes: "Documents,Clothing"),
            Samples.Request(parcelType: "Clothing"));

        decision.Failed(MatchCondition.ParcelType).Should().BeFalse();
        decision.IsMatch.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_WhenTripDoesNotAcceptTheParcelType_FailsParcelType()
    {
        var decision = Samples.Decide(
            Samples.Trip(parcelTypes: "Documents"),
            Samples.Request(parcelType: "Electronics"));

        decision.IsMatch.Should().BeFalse();
        decision.FailedConditions.Should().Equal(MatchCondition.ParcelType);
    }
}

public class WeightMatchTests
{
    public static TheoryData<decimal, decimal, bool> Weights { get; } = new()
    {
        { 5m, 2m, true },
        { 5m, 5m, true },
        { 5m, 5.01m, false },
    };

    [Theory]
    [MemberData(nameof(Weights))]
    public void Evaluate_WhenWeightIsCompared_RequiresCapacityAtLeastTheParcel(decimal capacity, decimal parcel, bool matches)
    {
        var decision = Samples.Decide(Samples.Trip(weight: capacity), Samples.Request(weight: parcel));

        decision.IsMatch.Should().Be(matches);
        decision.Failed(MatchCondition.Weight).Should().Be(!matches);
    }
}

public class TripStatusMatchTests
{
    [Theory]
    [InlineData(TripState.Active, true)]
    [InlineData(TripState.Occupied, false)]
    [InlineData(TripState.Cancelled, false)]
    public void Evaluate_WhenTripStatusIsCompared_RequiresActive(TripState status, bool matches)
    {
        var decision = Samples.Decide(Samples.Trip(status: status), Samples.Request());

        decision.IsMatch.Should().Be(matches);
        decision.Failed(MatchCondition.TripStatus).Should().Be(!matches);
    }
}

public class SendRequestStatusMatchTests
{
    [Theory]
    [InlineData(SendRequestState.Open, true)]
    [InlineData(SendRequestState.Matched, false)]
    [InlineData(SendRequestState.Closed, false)]
    public void Evaluate_WhenSendRequestStatusIsCompared_RequiresOpen(SendRequestState status, bool matches)
    {
        var decision = Samples.Decide(Samples.Trip(), Samples.Request(status: status));

        decision.IsMatch.Should().Be(matches);
        decision.Failed(MatchCondition.SendRequestStatus).Should().Be(!matches);
    }
}

public class CombinedMatchFailureTests
{
    [Fact]
    public void Evaluate_WhenSeveralConditionsFail_ReportsEachFailedCondition()
    {
        var decision = Samples.Decide(
            Samples.Trip(fromCity: "Tbilisi", toCity: "Istanbul", parcelTypes: "Documents", weight: 5m, status: TripState.Occupied),
            Samples.Request(
                fromCity: "Ankara",
                toCity: "Istanbul",
                parcelType: "Documents",
                weight: 9m,
                status: SendRequestState.Closed,
                deadline: new DateOnly(2026, 12, 20)));

        decision.IsMatch.Should().BeFalse();
        decision.FailedConditions.Should().Equal(
            MatchCondition.DepartureCity,
            MatchCondition.Weight,
            MatchCondition.TripStatus,
            MatchCondition.SendRequestStatus);
    }

    [Fact]
    public void Evaluate_WhenArgumentIsNull_Throws()
    {
        var service = new MatchingService();
        var trip = Samples.Trip();
        var request = Samples.Request();

        var missingTrip = () => service.Evaluate(null!, request, CityCatalogue.Empty);
        var missingRequest = () => service.Evaluate(trip, null!, CityCatalogue.Empty);
        var missingCatalogue = () => service.Evaluate(trip, request, null!);

        missingTrip.Should().Throw<ArgumentNullException>();
        missingRequest.Should().Throw<ArgumentNullException>();
        missingCatalogue.Should().Throw<ArgumentNullException>();
    }
}
