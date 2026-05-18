using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exams",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    class_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    academic_year = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    term = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    exam_date = table.Column<DateOnly>(type: "date", nullable: false),
                    grading_system = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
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
                    table.PrimaryKey("pk_exams", x => x.id);
                    table.ForeignKey(
                        name: "fk_exams_classes_class_id",
                        column: x => x.class_id,
                        principalTable: "classes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "marks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    school_id = table.Column<Guid>(type: "uuid", nullable: false),
                    exam_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    score = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    max_score = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    grade = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    position = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marks", x => x.id);
                    table.ForeignKey(
                        name: "fk_marks_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_marks_students_student_id",
                        column: x => x.student_id,
                        principalTable: "students",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_exams_class_id",
                table: "exams",
                column: "class_id");

            migrationBuilder.CreateIndex(
                name: "ix_exams_school_id",
                table: "exams",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_exams_school_id_class_id_academic_year_term",
                table: "exams",
                columns: new[] { "school_id", "class_id", "academic_year", "term" });

            migrationBuilder.CreateIndex(
                name: "ix_marks_exam_id",
                table: "marks",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_marks_school_id",
                table: "marks",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "ix_marks_school_id_exam_id_student_id_subject",
                table: "marks",
                columns: new[] { "school_id", "exam_id", "student_id", "subject" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_marks_student_id",
                table: "marks",
                column: "student_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "marks");

            migrationBuilder.DropTable(
                name: "exams");
        }
    }
}
