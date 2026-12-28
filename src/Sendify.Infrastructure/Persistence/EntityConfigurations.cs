using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Sendify.Domain.Cities;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.ValueObjects;
using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure.Persistence;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private readonly ISecretProtector _protector;

    public UserConfiguration(ISecretProtector protector) => _protector = protector;

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(user => user.PhoneNumber)
            .HasConversion(new PhoneNumberConverter(_protector))
            .HasColumnName("phone_ciphertext")
            .IsRequired();
        builder.Property<byte[]>("PhoneLookupHmac")
            .HasColumnName("phone_lookup_hmac")
            .IsRequired();
        builder.HasIndex("PhoneLookupHmac")
            .IsUnique()
            .HasDatabaseName("ux_users_phone_lookup_hmac");
        builder.Ignore(user => user.PhoneLast4);
        builder.Property<string>("StoredPhoneLast4")
            .HasColumnName("phone_last4")
            .HasMaxLength(4)
            .IsFixedLength()
            .IsRequired();
        builder.Property(user => user.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(FieldLimits.DisplayNameMaxLength)
            .IsRequired();
        builder.Property(user => user.Email)
            .HasConversion(new EmailAddressConverter())
            .HasColumnName("email")
            .HasMaxLength(FieldLimits.EmailMaxLength);
        builder.Property(user => user.Locale).HasColumnName("locale").HasMaxLength(35).IsRequired();
        builder.Property(user => user.TimeZone).HasColumnName("time_zone").HasMaxLength(64).IsRequired();
        builder.Property(user => user.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(user => user.TelegramUserId).HasColumnName("telegram_user_id");
        builder.HasIndex(user => user.TelegramUserId)
            .IsUnique()
            .HasFilter("telegram_user_id IS NOT NULL")
            .HasDatabaseName("ux_users_telegram_user_id");
    }
}

internal sealed class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    private readonly ISecretProtector _protector;

    public OtpChallengeConfiguration(ISecretProtector protector) => _protector = protector;

    public void Configure(EntityTypeBuilder<OtpChallenge> builder)
    {
        builder.ToTable("otp_challenges");
        builder.HasKey(challenge => challenge.Id);
        builder.Property(challenge => challenge.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(challenge => challenge.PhoneNumber)
            .HasConversion(new PhoneNumberConverter(_protector))
            .HasColumnName("phone_ciphertext")
            .IsRequired();
        builder.Property<byte[]>("PhoneLookupHmac")
            .HasColumnName("phone_lookup_hmac")
            .IsRequired();
        builder.Property<string>("Code")
            .HasConversion(new ProtectedStringConverter(_protector, SecretPurpose.OtpCode))
            .HasColumnName("code_ciphertext")
            .IsRequired();
        builder.Property(challenge => challenge.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(challenge => challenge.AttemptCount).HasColumnName("attempt_count").IsRequired();
        builder.Property(challenge => challenge.IsConsumed).HasColumnName("is_consumed").IsRequired();
        builder.Property(challenge => challenge.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.HasIndex("PhoneLookupHmac", nameof(OtpChallenge.CreatedAt))
            .HasDatabaseName("ix_otp_challenges_phone_created");
    }
}

internal sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable("trips", table =>
        {
            table.HasCheckConstraint("ck_trips_weight_positive", "max_weight_kg > 0");
            table.HasCheckConstraint("ck_trips_status", "status in ('Active', 'Occupied', 'Cancelled')");
            table.HasCheckConstraint(
                "ck_trips_price_shape",
                "(price_negotiable = true and price_amount is null and price_currency is null) or (price_negotiable = false and price_amount is not null and price_currency is not null)");
        });
        builder.HasKey(trip => trip.Id);
        builder.Property(trip => trip.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(trip => trip.TravelerId).HasColumnName("traveler_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(trip => trip.TravelerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_trips_traveler");
        MapCity(builder, trip => trip.FromCity, "from_city", "FromCitySearchKey", "from_city_search_key");
        builder.Property(trip => trip.FromCountry)
            .HasConversion(new CountryCodeConverter())
            .HasColumnName("from_country")
            .HasMaxLength(FieldLimits.CountryCodeLength)
            .IsFixedLength()
            .IsRequired();
        MapCity(builder, trip => trip.ToCity, "to_city", "ToCitySearchKey", "to_city_search_key");
        builder.Property(trip => trip.ToCountry)
            .HasConversion(new CountryCodeConverter())
            .HasColumnName("to_country")
            .HasMaxLength(FieldLimits.CountryCodeLength)
            .IsFixedLength()
            .IsRequired();
        builder.Property(trip => trip.TravelDate).HasColumnName("travel_date").IsRequired();
        builder.Property<List<ParcelType>>("_acceptedParcelTypes")
            .HasField("_acceptedParcelTypes")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasColumnName("accepted_parcel_types")
            .HasConversion(
                values => EnumListCodec.SerializeParcelTypes(values),
                value => EnumListCodec.DeserializeParcelTypes(value))
            .IsRequired();
        builder.Property(trip => trip.MaxWeight)
            .HasConversion(new WeightKgConverter())
            .HasColumnName("max_weight_kg")
            .HasPrecision(18, 2)
            .IsRequired();
        builder.OwnsOne(trip => trip.Price, price =>
        {
            price.Property(value => value.Amount).HasColumnName("price_amount").HasPrecision(18, 2);
            price.Property(value => value.Currency).HasColumnName("price_currency").HasMaxLength(3);
            price.Property(value => value.IsNegotiable).HasColumnName("price_negotiable").IsRequired();
        });
        builder.Property<List<ContactChannel>>("_contactChannels")
            .HasField("_contactChannels")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasColumnName("contact_channels")
            .HasConversion(
                values => EnumListCodec.SerializeChannels(values),
                value => EnumListCodec.DeserializeChannels(value))
            .IsRequired();
        builder.Property(trip => trip.Notes).HasColumnName("notes").HasMaxLength(FieldLimits.NotesMaxLength);
        builder.Property(trip => trip.Status)
            .HasConversion(new TripStatusConverter())
            .HasColumnName("status")
            .HasMaxLength(16)
            .IsRequired();
        builder.Property(trip => trip.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(trip => trip.ExpiresAtUtc).HasColumnName("expires_at").IsRequired();
        builder.HasIndex(trip => trip.TravelerId).HasDatabaseName("ix_trips_traveler");
        builder.HasIndex(trip => new { trip.FromCity, trip.ToCity, trip.TravelDate }).HasDatabaseName("ix_trips_route_date");
        builder.Ignore(trip => trip.AcceptedParcelTypes);
        builder.Ignore(trip => trip.ContactChannels);
    }

    private static void MapCity(
        EntityTypeBuilder<Trip> builder,
        System.Linq.Expressions.Expression<Func<Trip, CityName>> property,
        string column,
        string searchKeyProperty,
        string searchKeyColumn)
    {
        builder.Property(property)
            .HasConversion(new CityNameConverter())
            .HasColumnName(column)
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .UseCollation(CityColumns.Collation)
            .IsRequired();
        builder.Property<string>(searchKeyProperty)
            .HasColumnName(searchKeyColumn)
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .IsRequired();
    }
}

internal sealed class SendRequestConfiguration : IEntityTypeConfiguration<SendRequest>
{
    public void Configure(EntityTypeBuilder<SendRequest> builder)
    {
        builder.ToTable("send_requests", table =>
        {
            table.HasCheckConstraint("ck_send_requests_weight_positive", "weight_kg > 0");
            table.HasCheckConstraint("ck_send_requests_status", "status in ('Open', 'Matched', 'Closed')");
        });
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(request => request.SenderId).HasColumnName("sender_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(request => request.SenderId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_send_requests_sender");
        builder.Property(request => request.FromCity)
            .HasConversion(new CityNameConverter())
            .HasColumnName("from_city")
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .UseCollation(CityColumns.Collation)
            .IsRequired();
        builder.Property<string>("FromCitySearchKey")
            .HasColumnName("from_city_search_key")
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .IsRequired();
        builder.Property(request => request.FromCountry)
            .HasConversion(new CountryCodeConverter())
            .HasColumnName("from_country")
            .HasMaxLength(FieldLimits.CountryCodeLength)
            .IsFixedLength()
            .IsRequired();
        builder.Property(request => request.ToCity)
            .HasConversion(new CityNameConverter())
            .HasColumnName("to_city")
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .UseCollation(CityColumns.Collation)
            .IsRequired();
        builder.Property<string>("ToCitySearchKey")
            .HasColumnName("to_city_search_key")
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .IsRequired();
        builder.Property(request => request.ToCountry)
            .HasConversion(new CountryCodeConverter())
            .HasColumnName("to_country")
            .HasMaxLength(FieldLimits.CountryCodeLength)
            .IsFixedLength()
            .IsRequired();
        builder.Property(request => request.Deadline).HasColumnName("deadline").IsRequired();
        builder.Property(request => request.ParcelType)
            .HasConversion<string>()
            .HasColumnName("parcel_type")
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(request => request.Weight)
            .HasConversion(new WeightKgConverter())
            .HasColumnName("weight_kg")
            .HasPrecision(18, 2)
            .IsRequired();
        builder.OwnsOne(request => request.Dimensions, dimensions =>
        {
            dimensions.Property(value => value.LengthCm).HasColumnName("length_cm").HasPrecision(18, 2);
            dimensions.Property(value => value.WidthCm).HasColumnName("width_cm").HasPrecision(18, 2);
            dimensions.Property(value => value.HeightCm).HasColumnName("height_cm").HasPrecision(18, 2);
        });
        builder.Navigation(request => request.Dimensions).IsRequired(false);
        builder.Property(request => request.Notes).HasColumnName("notes").HasMaxLength(FieldLimits.NotesMaxLength);
        builder.Property(request => request.Status)
            .HasConversion(new SendRequestStatusConverter())
            .HasColumnName("status")
            .HasMaxLength(16)
            .IsRequired();
        builder.Property(request => request.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.HasIndex(request => request.SenderId).HasDatabaseName("ix_send_requests_sender");
        builder.HasIndex(request => new { request.FromCity, request.ToCity, request.Deadline })
            .HasDatabaseName("ix_send_requests_route_deadline");
    }
}

internal sealed class ContactEventConfiguration : IEntityTypeConfiguration<ContactEvent>
{
    public void Configure(EntityTypeBuilder<ContactEvent> builder)
    {
        builder.ToTable("contact_events");
        builder.HasKey(contactEvent => contactEvent.Id);
        builder.Property(contactEvent => contactEvent.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(contactEvent => contactEvent.SenderId).HasColumnName("sender_id").IsRequired();
        builder.Property(contactEvent => contactEvent.TravelerId).HasColumnName("traveler_id").IsRequired();
        builder.Property(contactEvent => contactEvent.TripId).HasColumnName("trip_id").IsRequired();
        builder.Property(contactEvent => contactEvent.SendRequestId).HasColumnName("send_request_id").IsRequired();
        builder.Property(contactEvent => contactEvent.Channel)
            .HasConversion<string>()
            .HasColumnName("channel")
            .HasMaxLength(16)
            .IsRequired();
        builder.Property(contactEvent => contactEvent.OccurredAt).HasColumnName("occurred_at").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(contactEvent => contactEvent.SenderId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_contact_events_sender");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(contactEvent => contactEvent.TravelerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_contact_events_traveler");
        builder.HasOne<Trip>()
            .WithMany()
            .HasForeignKey(contactEvent => contactEvent.TripId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_contact_events_trip");
        builder.HasOne<SendRequest>()
            .WithMany()
            .HasForeignKey(contactEvent => contactEvent.SendRequestId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_contact_events_send_request");
        builder.HasIndex(contactEvent => new { contactEvent.TripId, contactEvent.OccurredAt })
            .HasDatabaseName("ix_contact_events_trip_occurred");
    }
}

internal sealed class CityAliasConfiguration : IEntityTypeConfiguration<CityAlias>
{
    public void Configure(EntityTypeBuilder<CityAlias> builder)
    {
        builder.ToTable("city_aliases");
        builder.HasKey(alias => alias.Id);
        builder.Property(alias => alias.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(alias => alias.Canonical)
            .HasColumnName("canonical")
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .UseCollation(CityColumns.Collation)
            .IsRequired();
        builder.Property(alias => alias.Alias)
            .HasColumnName("alias")
            .HasMaxLength(FieldLimits.CityNameMaxLength)
            .UseCollation(CityColumns.Collation)
            .IsRequired();
        builder.HasIndex(alias => alias.Alias).IsUnique().HasDatabaseName("ux_city_aliases_alias");
        builder.HasData(CityAliasSeed.All);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(token => token.UserId).HasColumnName("user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_refresh_tokens_user");
        builder.Property(token => token.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("ux_refresh_tokens_token_hash");
        builder.Property(token => token.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(token => token.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(token => token.RevokedAt).HasColumnName("revoked_at");
        builder.Property(token => token.ReplacedByTokenId).HasColumnName("replaced_by_token_id");
    }
}

internal static class CityColumns
{
    public const string Collation = "az-Latn-AZ-x-icu";
}
