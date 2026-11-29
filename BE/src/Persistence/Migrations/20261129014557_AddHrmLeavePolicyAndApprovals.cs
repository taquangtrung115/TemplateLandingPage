using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHrmLeavePolicyAndApprovals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApprovalStep",
                schema: "hrm",
                table: "Requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalWorkflowJson",
                schema: "hrm",
                table: "Requests",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LeaveYear",
                schema: "hrm",
                table: "Requests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PendingApproverUserId",
                schema: "hrm",
                table: "Requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmittedByUserId",
                schema: "hrm",
                table: "Requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LeavePolicies",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ResetMonth = table.Column<int>(type: "integer", nullable: false),
                    ResetDay = table.Column<int>(type: "integer", nullable: false),
                    AnnualDays = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CarryoverLimit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AllowProxyRequests = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovalFlowsJson = table.Column<string>(type: "text", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeavePolicies", x => x.Id);
                    table.UniqueConstraint("AK_LeavePolicies_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_LeavePolicies_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Requests_TenantId_PendingApproverUserId_Status",
                schema: "hrm",
                table: "Requests",
                columns: new[] { "TenantId", "PendingApproverUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_LeavePolicies_TenantId",
                schema: "hrm",
                table: "LeavePolicies",
                column: "TenantId",
                unique: true);

            migrationBuilder.Sql("""
                ALTER TABLE hrm."LeavePolicies" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON hrm."LeavePolicies" FROM PUBLIC;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LeavePolicies",
                schema: "hrm");

            migrationBuilder.DropIndex(
                name: "IX_Requests_TenantId_PendingApproverUserId_Status",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ApprovalStep",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ApprovalWorkflowJson",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "LeaveYear",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "PendingApproverUserId",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "SubmittedByUserId",
                schema: "hrm",
                table: "Requests");
        }
    }
}
