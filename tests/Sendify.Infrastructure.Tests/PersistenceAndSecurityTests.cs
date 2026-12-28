using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

using Sendify.Application.Abstractions;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Infrastructure;
using Sendify.Infrastructure.Persistence;
using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure.Tests;

public class SecretProtectorTests
{
    [Fact]
    public void Encrypt_WhenPurposeMatches_RoundTripsThePhoneNumber()
    {
        var protector = new AesGcmSecretProtector(DesignTimeCryptoKeys.Create());

        var encrypted = protector.Encrypt("+994501234567", SecretPurpose.Phone);

        encrypted.Should().NotContain("+994");
        protector.Decrypt(encrypted, SecretPurpose.Phone).Should().Be("+994501234567");
    }

    [Fact]
    public void Decrypt_WhenPurposeDiffers_Throws()
    {
        var protector = new AesGcmSecretProtector(DesignTimeCryptoKeys.Create());
        var encrypted = protector.Encrypt("+994501234567", SecretPurpose.Phone);

        var act = () => protector.Decrypt(encrypted, SecretPurpose.OtpCode);

        act.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void LookupHmac_WhenInputIsStable_ReturnsTheSameBytesForTheSamePurpose()
    {
        var protector = new AesGcmSecretProtector(DesignTimeCryptoKeys.Create());

        var first = protector.LookupHmac("+994501234567", SecretPurpose.PhoneLookup);
        var second = protector.LookupHmac("+994501234567", SecretPurpose.PhoneLookup);

        first.Should().Equal(second);
        first.Should().NotEqual(protector.LookupHmac("+994501234567", SecretPurpose.Phone));
    }

    [Fact]
    public void FromBase64_WhenKeyIsNot32Bytes_Throws()
    {
        var act = () => new SendifyCryptoKeys(new byte[16], new byte[32], new byte[32]);

        act.Should().Throw<ArgumentException>().WithMessage(CryptoErrors.KeyMustBe32Bytes + "*");
    }
}

public class JwtAccessTokenIssuerTests
{
    [Fact]
    public void Issue_WhenCalled_SetsFifteenMinuteExpiryAndOmitsTheFullPhone()
    {
        var keys = DesignTimeCryptoKeys.Create();
        var issuer = new JwtAccessTokenIssuer(keys);
        var userId = Guid.CreateVersion7();
        var issuedAt = new DateTimeOffset(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);
        var expiresAt = issuedAt.Add(AuthPolicy.AccessTokenLifetime);

        var token = issuer.Issue(userId, "4567", issuedAt, expiresAt);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        jwt.Issuer.Should().Be(JwtAccessTokenIssuer.TokenIssuer);
        jwt.Audiences.Should().Contain(JwtAccessTokenIssuer.Audience);
        jwt.Subject.Should().Be(userId.ToString("D"));
        jwt.ValidTo.Should().Be(expiresAt.UtcDateTime);
        jwt.Claims.Should().Contain(claim => claim.Type == JwtAccessTokenIssuer.PhoneLast4Claim && claim.Value == "4567");
        token.Should().NotContain("+994");
    }
}

public class SendifyModelTests
{
    [Fact]
    public void Model_WhenBuilt_ContainsThePhase1Schema()
    {
        var protector = new AesGcmSecretProtector(DesignTimeCryptoKeys.Create());
        var options = new DbContextOptionsBuilder<SendifyDbContext>()
            .UseNpgsql("Host=localhost;Database=sendify;Username=sendify;Password=sendify")
            .Options;
        using var context = new SendifyDbContext(options, protector);
        var model = context.GetService<IDesignTimeModel>().Model;

        var tables = model.GetEntityTypes().Select(entity => entity.GetTableName()).ToList();
        tables.Should().Contain(
        [
            "users",
            "trips",
            "send_requests",
            "contact_events",
            "city_aliases",
            "otp_challenges",
            "refresh_tokens",
        ]);

        var user = model.FindEntityType(typeof(User))!;
        user.FindProperty("PhoneNumber")!.GetColumnName().Should().Be("phone_ciphertext");
        user.FindProperty("StoredPhoneLast4")!.GetColumnName().Should().Be("phone_last4");
        user.FindProperty("PhoneLookupHmac")!.IsNullable.Should().BeFalse();
        user.FindProperty(nameof(User.TelegramUserId))!.GetColumnName().Should().Be("telegram_user_id");
        user.FindProperty(nameof(User.TelegramUserId))!.IsNullable.Should().BeTrue();

        var trip = model.FindEntityType(typeof(Trip))!;
        trip.FindProperty(nameof(Trip.FromCity))!.GetCollation().Should().Be("az-Latn-AZ-x-icu");
        trip.FindProperty("FromCitySearchKey")!.GetColumnName().Should().Be("from_city_search_key");

        model.FindEntityType(typeof(CityAlias))!.GetSeedData().Should().HaveCount(7);
    }

    [Fact]
    public void AddSendifyInfrastructure_WhenResolved_ReturnsRepositories()
    {
        var services = new ServiceCollection();
        services.AddSendifyInfrastructure(
            "Host=localhost;Database=sendify;Username=sendify;Password=sendify",
            DesignTimeCryptoKeys.Create());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ITripRepository>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IUserRepository>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IAccessTokenIssuer>().Should().BeOfType<JwtAccessTokenIssuer>();
    }
}
