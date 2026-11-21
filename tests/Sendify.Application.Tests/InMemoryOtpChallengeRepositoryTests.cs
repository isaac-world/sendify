using Sendify.Application.Tests.Support;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Tests;

public class InMemoryOtpChallengeRepositoryTests
{
    [Fact]
    public async Task FindLatestAsync_WhenCreatedAtTies_ReturnsTheChallengeAddedLast()
    {
        var phone = PhoneNumber.Parse("+994501234567");
        phone.IsSuccess.Should().BeTrue();
        var now = new DateTimeOffset(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);

        for (var attempt = 0; attempt < 40; attempt++)
        {
            var repository = new InMemoryOtpChallengeRepository(new InMemoryDatabase());
            await repository.AddAsync(OtpChallenge.Issue(phone.Value, "111111", now), CancellationToken.None);
            await repository.AddAsync(OtpChallenge.Issue(phone.Value, "222222", now), CancellationToken.None);

            var latest = await repository.FindLatestAsync(phone.Value, CancellationToken.None);

            latest.Should().NotBeNull();
            latest!.Verify("222222", now).Should().Be(OtpVerifyStatus.Success);
        }
    }
}
