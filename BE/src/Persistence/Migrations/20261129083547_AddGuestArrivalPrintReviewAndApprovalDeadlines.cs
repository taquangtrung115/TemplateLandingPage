using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGuestArrivalPrintReviewAndApprovalDeadlines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedInAtUtc",
                table: "RsvpEntries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CheckedInByUserId",
                table: "RsvpEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovalDueAtUtc",
                schema: "hrm",
                table: "Requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FileQualityNote",
                schema: "photo",
                table: "Orders",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FileQualityReviewedAtUtc",
                schema: "photo",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FileQualityReviewedByUserId",
                schema: "photo",
                table: "Orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FileQualityState",
                schema: "photo",
                table: "Orders",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "Unchecked");

            migrationBuilder.AddColumn<bool>(
                name: "RequiresFileReview",
                schema: "photo",
                table: "Orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE photo."Orders" AS orders
                   SET "RequiresFileReview" = true
                 WHERE orders."Status" IN ('Pending','FileChecking')
                   AND EXISTS (
                       SELECT 1 FROM photo."OrderItems" AS item
                       WHERE item."TenantId" = orders."TenantId" AND item."OrderId" = orders."Id"
                         AND (item."SendAlbumLater" OR EXISTS (
                             SELECT 1
                             FROM jsonb_array_elements(CASE WHEN jsonb_typeof(item."PhotoFilesJson") = 'array'
                                      THEN item."PhotoFilesJson" ELSE '[]'::jsonb END) AS photos(file)
                             CROSS JOIN LATERAL (SELECT
                                 CASE WHEN jsonb_typeof(file->'widthPx') = 'number' THEN (file->>'widthPx')::numeric END AS w,
                                 CASE WHEN jsonb_typeof(file->'heightPx') = 'number' THEN (file->>'heightPx')::numeric END AS h
                             ) AS dims
                             CROSS JOIN LATERAL (SELECT
                                 greatest(dims.w,dims.h) / nullif(greatest(item."WidthCm",item."HeightCm"),0) AS long_side,
                                 least(dims.w,dims.h) / nullif(least(item."WidthCm",item."HeightCm"),0) AS short_side
                             ) AS ratios
                             WHERE dims.w IS NULL OR dims.h IS NULL OR item."WidthCm" <= 0 OR item."HeightCm" <= 0
                                OR 2.54 * (CASE WHEN file->>'fitMode' = 'Fit' THEN greatest(ratios.long_side,ratios.short_side)
                                               ELSE least(ratios.long_side,ratios.short_side) END) < 150
                         ))
                   );
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_TenantId_Status_ApprovalDueAtUtc",
                schema: "hrm",
                table: "Requests",
                columns: new[] { "TenantId", "Status", "ApprovalDueAtUtc" },
                filter: "\"ApprovalDueAtUtc\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_FileQualityState_RequiresFileReview",
                schema: "photo",
                table: "Orders",
                columns: new[] { "TenantId", "FileQualityState", "RequiresFileReview" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Requests_TenantId_Status_ApprovalDueAtUtc",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TenantId_FileQualityState_RequiresFileReview",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CheckedInAtUtc",
                table: "RsvpEntries");

            migrationBuilder.DropColumn(
                name: "CheckedInByUserId",
                table: "RsvpEntries");

            migrationBuilder.DropColumn(
                name: "ApprovalDueAtUtc",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "FileQualityNote",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "FileQualityReviewedAtUtc",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "FileQualityReviewedByUserId",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "FileQualityState",
                schema: "photo",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RequiresFileReview",
                schema: "photo",
                table: "Orders");
        }
    }
}
