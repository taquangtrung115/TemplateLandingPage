using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRestaurantWalkInsAndTenantAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsWalkIn",
                schema: "restaurant",
                table: "Reservations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "TenantAuditEvents",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantKey = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    Action = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    AppKey = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubjectUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousValue = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    NewValue = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantAuditEvents", x => x.Id);
                });

            migrationBuilder.Sql("""
                ALTER TABLE platform."TenantAuditEvents" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE platform."TenantAuditEvents" FROM PUBLIC;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_TenantAuditEvents_Action_OccurredAtUtc_Id",
                schema: "platform",
                table: "TenantAuditEvents",
                columns: new[] { "Action", "OccurredAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TenantAuditEvents_OccurredAtUtc_Id",
                schema: "platform",
                table: "TenantAuditEvents",
                columns: new[] { "OccurredAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TenantAuditEvents_TenantKey_OccurredAtUtc_Id",
                schema: "platform",
                table: "TenantAuditEvents",
                columns: new[] { "TenantKey", "OccurredAtUtc", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantAuditEvents",
                schema: "platform");

            migrationBuilder.DropColumn(
                name: "IsWalkIn",
                schema: "restaurant",
                table: "Reservations");
        }
    }
}
