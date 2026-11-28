using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHrmWeightedAppraisals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CriteriaJson",
                schema: "hrm",
                table: "ReviewCycles",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "ManagerBreakdownJson",
                schema: "hrm",
                table: "PerformanceReviews",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "SelfBreakdownJson",
                schema: "hrm",
                table: "PerformanceReviews",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CriteriaJson",
                schema: "hrm",
                table: "ReviewCycles");

            migrationBuilder.DropColumn(
                name: "ManagerBreakdownJson",
                schema: "hrm",
                table: "PerformanceReviews");

            migrationBuilder.DropColumn(
                name: "SelfBreakdownJson",
                schema: "hrm",
                table: "PerformanceReviews");
        }
    }
}
