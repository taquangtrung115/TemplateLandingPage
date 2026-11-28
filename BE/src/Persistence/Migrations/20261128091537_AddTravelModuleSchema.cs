using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTravelModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "travel");

            migrationBuilder.CreateSequence(
                name: "PaymentOrderNumbers",
                schema: "travel",
                startValue: 100000L);

            migrationBuilder.CreateTable(
                name: "Guides",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Bio = table.Column<string>(type: "text", nullable: false),
                    Languages = table.Column<string>(type: "text", nullable: false),
                    TourIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guides", x => x.Id);
                    table.UniqueConstraint("AK_Guides_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Guides_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Brand = table.Column<string>(type: "text", nullable: false),
                    ZaloUrl = table.Column<string>(type: "text", nullable: true),
                    FacebookUrl = table.Column<string>(type: "text", nullable: true),
                    MessengerUrl = table.Column<string>(type: "text", nullable: true),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    Hours = table.Column<string>(type: "text", nullable: true),
                    GuideBufferMinutes = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                    table.UniqueConstraint("AK_Settings_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Settings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tours",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Destination = table.Column<string>(type: "text", nullable: false),
                    Country = table.Column<string>(type: "text", nullable: false),
                    TimeZone = table.Column<string>(type: "text", nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: false),
                    MeetingPoint = table.Column<string>(type: "text", nullable: false),
                    Included = table.Column<string>(type: "text", nullable: false),
                    Policy = table.Column<string>(type: "text", nullable: false),
                    Mode = table.Column<string>(type: "text", nullable: false),
                    Days = table.Column<int>(type: "integer", nullable: false),
                    Price = table.Column<long>(type: "bigint", nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    ItineraryJson = table.Column<string>(type: "text", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tours", x => x.Id);
                    table.UniqueConstraint("AK_Tours_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Tours_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuideBlocks",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GuideId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuideBlocks", x => x.Id);
                    table.UniqueConstraint("AK_GuideBlocks_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_GuideBlocks_Guides_TenantId_GuideId",
                        columns: x => new { x.TenantId, x.GuideId },
                        principalSchema: "travel",
                        principalTable: "Guides",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuideBlocks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Departures",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuideId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    IsOpen = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departures", x => x.Id);
                    table.UniqueConstraint("AK_Departures_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Departures_Guides_TenantId_GuideId",
                        columns: x => new { x.TenantId, x.GuideId },
                        principalSchema: "travel",
                        principalTable: "Guides",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Departures_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Departures_Tours_TenantId_TourId",
                        columns: x => new { x.TenantId, x.TourId },
                        principalSchema: "travel",
                        principalTable: "Tours",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Bookings",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepartureId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuideId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    AccessHash = table.Column<string>(type: "text", nullable: false),
                    RequestHash = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    Phone = table.Column<string>(type: "text", nullable: false),
                    Guests = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                    table.UniqueConstraint("AK_Bookings_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Bookings_Departures_TenantId_DepartureId",
                        columns: x => new { x.TenantId, x.DepartureId },
                        principalSchema: "travel",
                        principalTable: "Departures",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bookings_Guides_TenantId_GuideId",
                        columns: x => new { x.TenantId, x.GuideId },
                        principalSchema: "travel",
                        principalTable: "Guides",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bookings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "text", nullable: false),
                    OrderNumber = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedAmount = table.Column<long>(type: "bigint", nullable: false),
                    ReceivedAmount = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CheckoutUrl = table.Column<string>(type: "text", nullable: true),
                    LinkId = table.Column<string>(type: "text", nullable: true),
                    Reference = table.Column<string>(type: "text", nullable: true),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewNote = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.UniqueConstraint("AK_Payments_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Payments_Bookings_TenantId_BookingId",
                        columns: x => new { x.TenantId, x.BookingId },
                        principalSchema: "travel",
                        principalTable: "Bookings",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tickets",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "text", nullable: false),
                    AccessHash = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Reply = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tickets", x => x.Id);
                    table.UniqueConstraint("AK_Tickets_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Tickets_Bookings_TenantId_BookingId",
                        columns: x => new { x.TenantId, x.BookingId },
                        principalSchema: "travel",
                        principalTable: "Bookings",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentReceipts",
                schema: "travel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "text", nullable: false),
                    Reference = table.Column<string>(type: "text", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentReceipts", x => x.Id);
                    table.UniqueConstraint("AK_PaymentReceipts_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_PaymentReceipts_Payments_TenantId_PaymentId",
                        columns: x => new { x.TenantId, x.PaymentId },
                        principalSchema: "travel",
                        principalTable: "Payments",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentReceipts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_TenantId_AccessHash",
                schema: "travel",
                table: "Bookings",
                columns: new[] { "TenantId", "AccessHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_TenantId_Code",
                schema: "travel",
                table: "Bookings",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_TenantId_DepartureId_Status_ExpiresAtUtc",
                schema: "travel",
                table: "Bookings",
                columns: new[] { "TenantId", "DepartureId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_TenantId_GuideId_Status",
                schema: "travel",
                table: "Bookings",
                columns: new[] { "TenantId", "GuideId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Departures_TenantId_GuideId_StartsAtUtc",
                schema: "travel",
                table: "Departures",
                columns: new[] { "TenantId", "GuideId", "StartsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Departures_TenantId_TourId_LocalDate",
                schema: "travel",
                table: "Departures",
                columns: new[] { "TenantId", "TourId", "LocalDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Departures_TenantId_TourId_StartsAtUtc",
                schema: "travel",
                table: "Departures",
                columns: new[] { "TenantId", "TourId", "StartsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_GuideBlocks_TenantId_GuideId_StartsAtUtc",
                schema: "travel",
                table: "GuideBlocks",
                columns: new[] { "TenantId", "GuideId", "StartsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Guides_TenantId_IsActive",
                schema: "travel",
                table: "Guides",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentReceipts_TenantId_PaymentId",
                schema: "travel",
                table: "PaymentReceipts",
                columns: new[] { "TenantId", "PaymentId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentReceipts_TenantId_Provider_Reference",
                schema: "travel",
                table: "PaymentReceipts",
                columns: new[] { "TenantId", "Provider", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_BookingId",
                schema: "travel",
                table: "Payments",
                columns: new[] { "TenantId", "BookingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_OrderNumber",
                schema: "travel",
                table: "Payments",
                columns: new[] { "TenantId", "OrderNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_Provider_Reference",
                schema: "travel",
                table: "Payments",
                columns: new[] { "TenantId", "Provider", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Settings_TenantId",
                schema: "travel",
                table: "Settings",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_TenantId_AccessHash",
                schema: "travel",
                table: "Tickets",
                columns: new[] { "TenantId", "AccessHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_TenantId_BookingId",
                schema: "travel",
                table: "Tickets",
                columns: new[] { "TenantId", "BookingId" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_TenantId_Code",
                schema: "travel",
                table: "Tickets",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_TenantId_Status_CreatedAtUtc",
                schema: "travel",
                table: "Tickets",
                columns: new[] { "TenantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Tours_TenantId_IsPublished_Country",
                schema: "travel",
                table: "Tours",
                columns: new[] { "TenantId", "IsPublished", "Country" });

            migrationBuilder.CreateIndex(
                name: "IX_Tours_TenantId_Slug",
                schema: "travel",
                table: "Tours",
                columns: new[] { "TenantId", "Slug" },
                unique: true);

            migrationBuilder.Sql("""
                REVOKE ALL ON SCHEMA travel FROM PUBLIC;
                ALTER TABLE travel."Tours" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."Guides" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."Departures" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."GuideBlocks" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."Bookings" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."Payments" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."PaymentReceipts" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."Settings" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE travel."Tickets" ENABLE ROW LEVEL SECURITY;
                INSERT INTO platform."Applications" ("Id", "Name") VALUES ('travel', 'Travel')
                    ON CONFLICT ("Id") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM platform."TenantMemberships" WHERE "AppKey" = 'travel';
                DELETE FROM platform."TenantSeedHistory" WHERE "AppKey" = 'travel';
                DELETE FROM platform."TenantApplications" WHERE "AppKey" = 'travel';
                DELETE FROM platform."Applications" WHERE "Id" = 'travel';
                """);
            migrationBuilder.DropTable(
                name: "GuideBlocks",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "PaymentReceipts",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Tickets",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Payments",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Bookings",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Departures",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Guides",
                schema: "travel");

            migrationBuilder.DropTable(
                name: "Tours",
                schema: "travel");

            migrationBuilder.DropSequence(
                name: "PaymentOrderNumbers",
                schema: "travel");
        }
    }
}
