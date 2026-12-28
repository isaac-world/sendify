using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sendify.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTelegramUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "telegram_user_id",
                table: "users",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_telegram_user_id",
                table: "users",
                column: "telegram_user_id",
                unique: true,
                filter: "telegram_user_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_users_telegram_user_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "telegram_user_id",
                table: "users");
        }
    }
}
