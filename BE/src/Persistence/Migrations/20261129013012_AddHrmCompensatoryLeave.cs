using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHrmCompensatoryLeave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LeaveType",
                schema: "hrm",
                table: "Requests",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CompensatoryEntitledDays",
                schema: "hrm",
                table: "LeaveBalances",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CompensatoryUsedDays",
                schema: "hrm",
                table: "LeaveBalances",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LeaveType",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "CompensatoryEntitledDays",
                schema: "hrm",
                table: "LeaveBalances");

            migrationBuilder.DropColumn(
                name: "CompensatoryUsedDays",
                schema: "hrm",
                table: "LeaveBalances");
        }
    }
}
