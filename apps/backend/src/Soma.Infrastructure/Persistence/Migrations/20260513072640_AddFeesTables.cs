using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFeesTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "fee_structures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    academic_year = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    total_kes = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fee_structures", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "fee_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fee_structure_id = table.Column<Guid>(type: "uuid", nullable: false),
                    total_kes = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    paid_kes = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fee_assignments", x => x.id);
                    table.ForeignKey(
                        name: "fk_fee_assignments_fee_structures_fee_structure_id",
                        column: x => x.fee_structure_id,
                        principalTable: "fee_structures",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fee_structure_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fee_structure_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    amount_kes = table.Column<decimal>(type: "numeric(12,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fee_structure_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_fee_structure_items_fee_structures_fee_structure_id",
                        column: x => x.fee_structure_id,
                        principalTable: "fee_structures",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mpesa_checkout_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fee_assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    checkout_request_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    merchant_request_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    phone_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    amount_kes = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    result_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    result_description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    mpesa_receipt_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mpesa_checkout_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_mpesa_checkout_requests_fee_assignments_fee_assignment_id",
                        column: x => x.fee_assignment_id,
                        principalTable: "fee_assignments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fee_assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount_kes = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    external_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.ForeignKey(
                        name: "fk_payments_fee_assignments_fee_assignment_id",
                        column: x => x.fee_assignment_id,
                        principalTable: "fee_assignments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fee_assignments_fee_structure_id",
                table: "fee_assignments",
                column: "fee_structure_id");

            migrationBuilder.CreateIndex(
                name: "ix_fee_assignments_school_id",
                table: "fee_assignments",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_fee_assignments_school_id_student_id",
                table: "fee_assignments",
                columns: new[] { "school_id", "student_id" });

            migrationBuilder.CreateIndex(
                name: "ix_fee_structure_items_fee_structure_id",
                table: "fee_structure_items",
                column: "fee_structure_id");

            migrationBuilder.CreateIndex(
                name: "ix_fee_structure_items_school_id",
                table: "fee_structure_items",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_fee_structures_school_id",
                table: "fee_structures",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_fee_structures_school_id_academic_year_name",
                table: "fee_structures",
                columns: new[] { "school_id", "academic_year", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mpesa_checkout_requests_checkout_request_id",
                table: "mpesa_checkout_requests",
                column: "checkout_request_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mpesa_checkout_requests_fee_assignment_id",
                table: "mpesa_checkout_requests",
                column: "fee_assignment_id");

            migrationBuilder.CreateIndex(
                name: "ix_mpesa_checkout_requests_school_id",
                table: "mpesa_checkout_requests",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_fee_assignment_id",
                table: "payments",
                column: "fee_assignment_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_school_id",
                table: "payments",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_school_id_fee_assignment_id",
                table: "payments",
                columns: new[] { "school_id", "fee_assignment_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fee_structure_items");

            migrationBuilder.DropTable(
                name: "mpesa_checkout_requests");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "fee_assignments");

            migrationBuilder.DropTable(
                name: "fee_structures");
        }
    }
}
