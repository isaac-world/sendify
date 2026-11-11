using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Services;

namespace Sendify.Application.Matching;

public sealed class EvaluateMatchHandler
{
    private readonly ICityAliasRepository _aliases;
    private readonly MatchingService _matching;

    public EvaluateMatchHandler(ICityAliasRepository aliases, MatchingService matching)
    {
        _aliases = aliases;
        _matching = matching;
    }

    /// <summary>
    /// Runs the seven matching conditions after resolving both cities through the alias catalogue.
    /// </summary>
    /// <param name="trip">The traveler trip to compare.</param>
    /// <param name="sendRequest">The sender request to compare.</param>
    /// <param name="cancellationToken">Token that cancels the catalogue load.</param>
    /// <returns>Whether the pair matches, plus each failed condition.</returns>
    public async Task<AppResult<MatchDecision>> Handle(
        Trip trip,
        SendRequest sendRequest,
        CancellationToken cancellationToken)
    {
        var aliases = await _aliases.ListAsync(cancellationToken);
        var decision = _matching.Evaluate(trip, sendRequest, CityCatalogue.FromAliases(aliases));
        return AppResult<MatchDecision>.Ok(decision.Value);
    }
}
