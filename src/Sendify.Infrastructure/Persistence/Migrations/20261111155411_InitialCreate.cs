using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sendify.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_collation WHERE collname = 'az-Latn-AZ-x-icu') THEN
                        CREATE COLLATION "az-Latn-AZ-x-icu" (provider = icu, locale = 'az-Latn-AZ');
                    END IF;
                END
                $$;
                """);

            migrationBuilder.CreateTable(
                name: "city_aliases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    canonical = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false, collation: "az-Latn-AZ-x-icu"),
                    alias = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false, collation: "az-Latn-AZ-x-icu")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_city_aliases", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "otp_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    phone_ciphertext = table.Column<string>(type: "text", nullable: false),
                    code_ciphertext = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    is_consumed = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    phone_lookup_hmac = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_otp_challenges", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    phone_ciphertext = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    locale = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    time_zone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    phone_lookup_hmac = table.Column<byte[]>(type: "bytea", nullable: false),
                    phone_last4 = table.Column<string>(type: "character(4)", fixedLength: true, maxLength: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    replaced_by_token_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "send_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_city = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false, collation: "az-Latn-AZ-x-icu"),
                    from_country = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    to_city = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false, collation: "az-Latn-AZ-x-icu"),
                    to_country = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    deadline = table.Column<DateOnly>(type: "date", nullable: false),
                    parcel_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    weight_kg = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    length_cm = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    width_cm = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    height_cm = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    from_city_search_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    to_city_search_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_send_requests", x => x.id);
                    table.CheckConstraint("ck_send_requests_status", "status in ('Open', 'Matched', 'Closed')");
                    table.CheckConstraint("ck_send_requests_weight_positive", "weight_kg > 0");
                    table.ForeignKey(
                        name: "fk_send_requests_sender",
                        column: x => x.sender_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    traveler_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_city = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false, collation: "az-Latn-AZ-x-icu"),
                    from_country = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    to_city = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false, collation: "az-Latn-AZ-x-icu"),
                    to_country = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    travel_date = table.Column<DateOnly>(type: "date", nullable: false),
                    max_weight_kg = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    price_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    price_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    price_negotiable = table.Column<bool>(type: "boolean", nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    from_city_search_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    to_city_search_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    accepted_parcel_types = table.Column<string>(type: "text", nullable: false),
                    contact_channels = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trips", x => x.id);
                    table.CheckConstraint("ck_trips_price_shape", "(price_negotiable = true and price_amount is null and price_currency is null) or (price_negotiable = false and price_amount is not null and price_currency is not null)");
                    table.CheckConstraint("ck_trips_status", "status in ('Active', 'Occupied', 'Cancelled')");
                    table.CheckConstraint("ck_trips_weight_positive", "max_weight_kg > 0");
                    table.ForeignKey(
                        name: "fk_trips_traveler",
                        column: x => x.traveler_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "contact_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_id = table.Column<Guid>(type: "uuid", nullable: false),
                    traveler_id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    send_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contact_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_contact_events_send_request",
                        column: x => x.send_request_id,
                        principalTable: "send_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_contact_events_sender",
                        column: x => x.sender_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_contact_events_traveler",
                        column: x => x.traveler_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_contact_events_trip",
                        column: x => x.trip_id,
                        principalTable: "trips",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "city_aliases",
                columns: new[] { "id", "alias", "canonical" },
                values: new object[,]
                {
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000001"), "Baku", "Bakı" },
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000002"), "Баку", "Bakı" },
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000003"), "Ganja", "Gəncə" },
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000004"), "Gence", "Gəncə" },
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000005"), "Sumgait", "Sumqayıt" },
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000006"), "Lankaran", "Lənkəran" },
                    { new Guid("6f1c0a1e-1f4a-4a1e-9a1e-000000000007"), "Nakhchivan", "Naxçıvan" }
                });

            migrationBuilder.CreateIndex(
                name: "ux_city_aliases_alias",
                table: "city_aliases",
                column: "alias",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contact_events_send_request_id",
                table: "contact_events",
                column: "send_request_id");

            migrationBuilder.CreateIndex(
                name: "IX_contact_events_sender_id",
                table: "contact_events",
                column: "sender_id");

            migrationBuilder.CreateIndex(
                name: "IX_contact_events_traveler_id",
                table: "contact_events",
                column: "traveler_id");

            migrationBuilder.CreateIndex(
                name: "ix_contact_events_trip_occurred",
                table: "contact_events",
                columns: new[] { "trip_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_phone_created",
                table: "otp_challenges",
                columns: new[] { "phone_lookup_hmac", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_user_id",
                table: "refresh_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_refresh_tokens_token_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_send_requests_route_deadline",
                table: "send_requests",
                columns: new[] { "from_city", "to_city", "deadline" });

            migrationBuilder.CreateIndex(
                name: "ix_send_requests_sender",
                table: "send_requests",
                column: "sender_id");

            migrationBuilder.CreateIndex(
                name: "ix_trips_route_date",
                table: "trips",
                columns: new[] { "from_city", "to_city", "travel_date" });

            migrationBuilder.CreateIndex(
                name: "ix_trips_traveler",
                table: "trips",
                column: "traveler_id");

            migrationBuilder.CreateIndex(
                name: "ux_users_phone_lookup_hmac",
                table: "users",
                column: "phone_lookup_hmac",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "city_aliases");

            migrationBuilder.DropTable(
                name: "contact_events");

            migrationBuilder.DropTable(
                name: "otp_challenges");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "send_requests");

            migrationBuilder.DropTable(
                name: "trips");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.Sql("""DROP COLLATION IF EXISTS "az-Latn-AZ-x-icu";""");
        }
    }
}
