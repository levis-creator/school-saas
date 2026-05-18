using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformRolePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "platform_role_permissions",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_platform_role_permissions", x => new { x.role_id, x.permission_code });
                });

            migrationBuilder.CreateTable(
                name: "platform_user_permission_overrides",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    platform_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_grant = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_platform_user_permission_overrides", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_platform_role_permissions_role_id",
                table: "platform_role_permissions",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_platform_user_permission_overrides_platform_user_id",
                table: "platform_user_permission_overrides",
                column: "platform_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_platform_user_permission_overrides_platform_user_id_permiss",
                table: "platform_user_permission_overrides",
                columns: new[] { "platform_user_id", "permission_code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "platform_role_permissions");

            migrationBuilder.DropTable(
                name: "platform_user_permission_overrides");
        }
    }
}
