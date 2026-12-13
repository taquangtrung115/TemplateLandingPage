using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductionSafeguards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_Orders_TenantId_CheckoutRequestId",
                schema: "vfit",
                table: "Orders",
                newName: "IX_Orders_TenantId_CheckoutRequestId1");

            migrationBuilder.AddColumn<int>(
                name: "SessionVersion",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                schema: "quo",
                table: "Quotations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "HoldUntilUtc",
                schema: "vfit",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RefundReference",
                schema: "vfit",
                table: "Orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefundedAtUtc",
                schema: "vfit",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RefundedBy",
                schema: "vfit",
                table: "Orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CheckoutFingerprint",
                schema: "photo",
                table: "Orders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CheckoutRequestId",
                schema: "photo",
                table: "Orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssigneeId",
                schema: "reelmark",
                table: "Inquiries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                schema: "reelmark",
                table: "Inquiries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "reelmark",
                table: "Inquiries",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "New");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "reelmark",
                table: "Inquiries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "GuestbookEntries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModeratedAtUtc",
                table: "GuestbookEntries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ModeratedBy",
                table: "GuestbookEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CancellationFee",
                schema: "travel",
                table: "Bookings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                schema: "travel",
                table: "Bookings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                schema: "travel",
                table: "Bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CancelledBy",
                schema: "travel",
                table: "Bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Uploads",
                schema: "photo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    WidthPx = table.Column<int>(type: "integer", nullable: false),
                    HeightPx = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uploads", x => x.Id);
                    table.UniqueConstraint("AK_Uploads_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Uploads_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_HoldUntilUtc",
                schema: "vfit",
                table: "Orders",
                columns: new[] { "TenantId", "HoldUntilUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_CheckoutRequestId",
                schema: "photo",
                table: "Orders",
                columns: new[] { "TenantId", "CheckoutRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Uploads_TenantId_FileName",
                schema: "photo",
                table: "Uploads",
                columns: new[] { "TenantId", "FileName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Uploads",
                schema: "photo");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TenantId_HoldUntilUtc",
                schema: "vfit",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TenantId_CheckoutRequestId",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SessionVersion",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Revision",
                schema: "quo",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "HoldUntilUtc",
                schema: "vfit",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RefundReference",
                schema: "vfit",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RefundedAtUtc",
                schema: "vfit",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RefundedBy",
                schema: "vfit",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CheckoutFingerprint",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CheckoutRequestId",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AssigneeId",
                schema: "reelmark",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "Revision",
                schema: "reelmark",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "reelmark",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "reelmark",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "IsHidden",
                table: "GuestbookEntries");

            migrationBuilder.DropColumn(
                name: "ModeratedAtUtc",
                table: "GuestbookEntries");

            migrationBuilder.DropColumn(
                name: "ModeratedBy",
                table: "GuestbookEntries");

            migrationBuilder.DropColumn(
                name: "CancellationFee",
                schema: "travel",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                schema: "travel",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                schema: "travel",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CancelledBy",
                schema: "travel",
                table: "Bookings");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_TenantId_CheckoutRequestId1",
                schema: "vfit",
                table: "Orders",
                newName: "IX_Orders_TenantId_CheckoutRequestId");
        }
    }
}
