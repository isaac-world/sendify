using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;
using Sendify.Domain.Tests.Support;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests;

public class SendRequestTests
{
    [Fact]
    public void Post_WhenFieldsAreValid_StoresOpenRequestAndNormalisesCities()
    {
        var result = SendRequest.Post(
            Guid.CreateVersion7(),
            "  bakı  ",
            "az",
            "  gəncə  ",
            "AZ",
            Samples.Deadline,
            "documents",
            2.5m,
            10m,
            20m,
            5m,
            "  papers  ",
            Samples.Today,
            Samples.Now);

        result.IsSuccess.Should().BeTrue();
        var request = result.Value;
        request.Status.Should().Be(SendRequestStatus.Open);
        request.FromCity.Value.Should().Be("Bakı");
        request.ToCity.Value.Should().Be("Gəncə");
        request.ParcelType.Should().Be(ParcelType.Documents);
        request.Weight.Value.Should().Be(2.5m);
        request.Dimensions!.LengthCm.Should().Be(10m);
        request.Notes.Should().Be("papers");
    }

    [Fact]
    public void Post_WhenRequiredFieldsAreMissing_ReturnsEveryValidationCode()
    {
        var result = SendRequest.Post(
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
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().BeEquivalentTo(
        [
            ErrorCodes.SendRequestFromCityRequired,
            ErrorCodes.SendRequestToCityRequired,
            ErrorCodes.SendRequestFromCountryRequired,
            ErrorCodes.SendRequestToCountryRequired,
            ErrorCodes.SendRequestDeadlineRequired,
            ErrorCodes.SendRequestParcelTypeRequired,
            ErrorCodes.SendRequestWeightRequired,
        ]);
    }

    [Fact]
    public void Post_WhenDeadlineIsPast_ReturnsPastDeadline()
    {
        var result = SendRequest.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            new DateOnly(2026, 1, 1),
            "Documents",
            2m,
            null,
            null,
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Equal(ErrorCodes.SendRequestDeadlineInPast);
    }

    [Fact]
    public void Post_WhenDimensionsAreIncompleteOrInvalid_ReturnsDimensionsError()
    {
        var missingSide = SendRequest.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            Samples.Deadline,
            "NoSuchType",
            -1m,
            1m,
            null,
            1m,
            new string('n', FieldLimits.NotesMaxLength + 1),
            Samples.Today,
            Samples.Now);

        missingSide.Errors.Select(error => error.Code).Should().BeEquivalentTo(
        [
            ErrorCodes.SendRequestParcelTypeInvalid,
            ErrorCodes.SendRequestWeightInvalid,
            ErrorCodes.SendRequestDimensionsInvalid,
            ErrorCodes.SendRequestNotesTooLong,
        ]);
    }

    [Fact]
    public void MarkMatched_WhenOpen_BecomesMatchedAndCanThenClose()
    {
        var request = Samples.Request();

        request.MarkMatched();
        request.Status.Should().Be(SendRequestStatus.Matched);
        request.Close();
        request.Status.Should().Be(SendRequestStatus.Closed);
    }

    [Fact]
    public void Close_WhenOpen_BecomesClosed()
    {
        var request = Samples.Request();

        request.Close();

        request.Status.Should().Be(SendRequestStatus.Closed);
    }

    [Fact]
    public void MarkMatched_WhenAlreadyMatched_Throws()
    {
        var request = Samples.Request(status: SendRequestState.Matched);

        var act = () => request.MarkMatched();

        act.Should().Throw<InvalidSendRequestStatusTransitionException>();
        request.Status.Value.Should().Be(SendRequestState.Matched);
    }

    [Fact]
    public void Close_WhenAlreadyClosed_Throws()
    {
        var request = Samples.Request(status: SendRequestState.Closed);

        var act = () => request.Close();

        act.Should().Throw<InvalidSendRequestStatusTransitionException>();
        request.Status.Value.Should().Be(SendRequestState.Closed);
    }

    [Fact]
    public void MarkMatched_WhenClosed_Throws()
    {
        var request = Samples.Request(status: SendRequestState.Closed);

        var act = () => request.MarkMatched();

        act.Should().Throw<InvalidSendRequestStatusTransitionException>();
    }

    [Fact]
    public void Post_WhenSenderIsEmpty_ReturnsSenderRequired()
    {
        var result = SendRequest.Post(
            Guid.Empty,
            "Tbilisi",
            "A1",
            "Istanbul",
            "TR",
            Samples.Deadline,
            "Documents",
            2m,
            null,
            null,
            null,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Contain(ErrorCodes.SendRequestSenderRequired);
        result.Errors.Select(error => error.Code).Should().Contain(ErrorCodes.SendRequestCountryInvalid);
    }

    [Fact]
    public void FromPersisted_WhenStatusIsUnknown_Throws()
    {
        var act = () => SendRequestStatus.FromPersisted("Draft");

        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("Open", SendRequestState.Open)]
    [InlineData("Matched", SendRequestState.Matched)]
    [InlineData("Closed", SendRequestState.Closed)]
    public void FromPersisted_WhenStatusIsKnown_ReturnsThatStatus(string raw, SendRequestState expected)
    {
        SendRequestStatus.FromPersisted(raw).Value.Should().Be(expected);
    }

    [Fact]
    public void Post_WhenADimensionIsNotPositive_ReturnsDimensionsInvalid()
    {
        var result = SendRequest.Post(
            Guid.CreateVersion7(),
            "Tbilisi",
            "GE",
            "Istanbul",
            "TR",
            Samples.Deadline,
            "Documents",
            2m,
            0m,
            10m,
            10m,
            null,
            Samples.Today,
            Samples.Now);

        result.Errors.Select(error => error.Code).Should().Contain(ErrorCodes.SendRequestDimensionsInvalid);
    }
}
