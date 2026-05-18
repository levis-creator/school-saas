using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTierCapacityLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "max_staff",
                table: "subscription_tiers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_students",
                table: "subscription_tiers",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "max_staff",
                table: "subscription_tiers");

            migrationBuilder.DropColumn(
                name: "max_students",
                table: "subscription_tiers");
        }
    }
}
