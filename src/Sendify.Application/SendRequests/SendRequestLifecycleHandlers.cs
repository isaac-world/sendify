using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;

namespace Sendify.Application.SendRequests;

public sealed record CloseSendRequestCommand(Guid SendRequestId, Guid ActorId, string? Status);

public sealed class GetSendRequestHandler
{
    private readonly ISendRequestRepository _sendRequests;
    private readonly IErrorText _text;

    public GetSendRequestHandler(ISendRequestRepository sendRequests, IErrorText text)
    {
        _sendRequests = sendRequests;
        _text = text;
    }

    /// <summary>
    /// Loads a send request that is still visible. Closed requests are reported as not found.
    /// </summary>
    /// <param name="sendRequestId">The send request identifier.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The send request. A missing or closed request returns status 404.</returns>
    public async Task<AppResult<SendRequest>> Handle(Guid sendRequestId, CancellationToken cancellationToken)
    {
        var sendRequest = await _sendRequests.GetByIdAsync(sendRequestId, cancellationToken);
        if (sendRequest is null || sendRequest.Status.Value == SendRequestState.Closed)
        {
            return ApplicationErrors.Fail<SendRequest>(ErrorCodes.SendRequestNotFound, _text);
        }

        return AppResult<SendRequest>.Ok(sendRequest);
    }
}

public sealed class ListMySendRequestsHandler
{
    private readonly ISendRequestRepository _sendRequests;

    public ListMySendRequestsHandler(ISendRequestRepository sendRequests) => _sendRequests = sendRequests;

    /// <summary>
    /// Lists every send request owned by the signed-in sender, including matched and closed requests.
    /// Results are ordered by deadline descending, then id ascending.
    /// </summary>
    /// <param name="senderId">The authenticated sender. Only that sender's requests are returned.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The sender's requests. An empty list is returned when the sender has posted none.</returns>
    public Task<IReadOnlyList<SendRequest>> Handle(Guid senderId, CancellationToken cancellationToken) =>
        _sendRequests.ListBySenderAsync(senderId, cancellationToken);
}

public sealed class CloseSendRequestHandler
{
    private readonly ISendRequestRepository _sendRequests;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IErrorText _text;

    public CloseSendRequestHandler(ISendRequestRepository sendRequests, IUnitOfWork unitOfWork, IErrorText text)
    {
        _sendRequests = sendRequests;
        _unitOfWork = unitOfWork;
        _text = text;
    }

    /// <summary>
    /// Closes a send request owned by the acting sender.
    /// </summary>
    /// <param name="command">The send request, the acting user, and the requested status.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The closed request. Another user's request returns status 403. A status other than Closed, or a repeat close, returns status 422.</returns>
    public async Task<AppResult<SendRequest>> Handle(CloseSendRequestCommand command, CancellationToken cancellationToken)
    {
        if (!string.Equals(command.Status?.Trim(), nameof(SendRequestState.Closed), StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationErrors.Fail<SendRequest>(ErrorCodes.SendRequestInvalidStatusTransition, _text);
        }

        var sendRequest = await _sendRequests.GetByIdAsync(command.SendRequestId, cancellationToken);
        if (sendRequest is null)
        {
            return ApplicationErrors.Fail<SendRequest>(ErrorCodes.SendRequestNotFound, _text);
        }

        if (sendRequest.SenderId != command.ActorId)
        {
            return ApplicationErrors.Fail<SendRequest>(ErrorCodes.SendRequestNotOwner, _text);
        }

        try
        {
            sendRequest.Close();
        }
        catch (InvalidSendRequestStatusTransitionException)
        {
            return ApplicationErrors.Fail<SendRequest>(ErrorCodes.SendRequestInvalidStatusTransition, _text);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<SendRequest>.Ok(sendRequest);
    }
}
