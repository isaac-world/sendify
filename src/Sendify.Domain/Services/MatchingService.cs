using System.Globalization;

using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;

namespace Sendify.Domain.Services;

public sealed record MatchDecision(bool IsMatch, IReadOnlyList<MatchCondition> FailedConditions)
{
    public bool Failed(MatchCondition condition) => FailedConditions.Contains(condition);
}

public sealed class MatchingService
{
    private static readonly CultureInfo Azerbaijani = CultureInfo.GetCultureInfo("az-AZ");

    public Result<MatchDecision> Evaluate(Trip trip, SendRequest sendRequest, CityCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(trip);
        ArgumentNullException.ThrowIfNull(sendRequest);
        ArgumentNullException.ThrowIfNull(catalogue);

        var failed = new List<MatchCondition>(7);
        if (!SameCity(catalogue.Resolve(trip.FromCity), catalogue.Resolve(sendRequest.FromCity)))
        {
            failed.Add(MatchCondition.DepartureCity);
        }

        if (!SameCity(catalogue.Resolve(trip.ToCity), catalogue.Resolve(sendRequest.ToCity)))
        {
            failed.Add(MatchCondition.DestinationCity);
        }

        if (trip.TravelDate > sendRequest.Deadline)
        {
            failed.Add(MatchCondition.TravelDate);
        }

        if (!trip.AcceptedParcelTypes.Contains(sendRequest.ParcelType))
        {
            failed.Add(MatchCondition.ParcelType);
        }

        if (trip.MaxWeight.Value < sendRequest.Weight.Value)
        {
            failed.Add(MatchCondition.Weight);
        }

        if (!trip.Status.IsActive)
        {
            failed.Add(MatchCondition.TripStatus);
        }

        if (!sendRequest.Status.IsOpen)
        {
            failed.Add(MatchCondition.SendRequestStatus);
        }

        return Result<MatchDecision>.Ok(new MatchDecision(failed.Count == 0, failed));
    }

    private static bool SameCity(string left, string right) =>
        string.Compare(left, right, Azerbaijani, CompareOptions.IgnoreCase) == 0;
}
