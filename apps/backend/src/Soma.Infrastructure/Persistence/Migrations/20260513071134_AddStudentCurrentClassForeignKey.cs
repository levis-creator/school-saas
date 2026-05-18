using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentCurrentClassForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "fk_students_classes_current_class_id",
                table: "students",
                column: "current_class_id",
                principalTable: "classes",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_students_classes_current_class_id",
                table: "students");
        }
    }
}
