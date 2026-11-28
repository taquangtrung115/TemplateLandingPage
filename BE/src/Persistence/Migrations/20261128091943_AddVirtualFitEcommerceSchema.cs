using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVirtualFitEcommerceSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "vfit");

            migrationBuilder.CreateTable(
                name: "Categories",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.UniqueConstraint("AK_Categories_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Categories_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CheckoutRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    CheckoutFingerprint = table.Column<string>(type: "text", nullable: true),
                    CustomerName = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    CustomerPhone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CustomerEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    ShippingAddress = table.Column<string>(type: "text", nullable: true),
                    DeliveryMethod = table.Column<string>(type: "text", nullable: false),
                    ShippingCarrier = table.Column<string>(type: "text", nullable: true),
                    TrackingNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ShippingFee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentMethod = table.Column<string>(type: "text", nullable: false),
                    PaymentStatus = table.Column<string>(type: "text", nullable: false),
                    OrderStatus = table.Column<string>(type: "text", nullable: false),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    AdminNote = table.Column<string>(type: "text", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDemo = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.UniqueConstraint("AK_Orders_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Orders_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockReceipts",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SupplierName = table.Column<string>(type: "text", nullable: false),
                    SupplierPhone = table.Column<string>(type: "text", nullable: true),
                    WarehouseLocation = table.Column<string>(type: "text", nullable: true),
                    Note = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    TotalQuantity = table.Column<int>(type: "integer", nullable: false),
                    TotalCost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReceipts", x => x.Id);
                    table.UniqueConstraint("AK_StockReceipts_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_StockReceipts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StorePaymentConfigs",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StoreName = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    Hotline = table.Column<string>(type: "text", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    MomoEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    MomoPartnerName = table.Column<string>(type: "text", nullable: true),
                    MomoPhone = table.Column<string>(type: "text", nullable: true),
                    MomoQrImageUrl = table.Column<string>(type: "text", nullable: true),
                    MomoPayLinkTemplate = table.Column<string>(type: "text", nullable: true),
                    BankEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    BankCode = table.Column<string>(type: "text", nullable: true),
                    BankName = table.Column<string>(type: "text", nullable: true),
                    BankAccountNumber = table.Column<string>(type: "text", nullable: true),
                    BankAccountName = table.Column<string>(type: "text", nullable: true),
                    BankBranch = table.Column<string>(type: "text", nullable: true),
                    IsDemo = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StorePaymentConfigs", x => x.Id);
                    table.UniqueConstraint("AK_StorePaymentConfigs_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_StorePaymentConfigs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    BasePrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CompareAtPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ThumbnailUrl = table.Column<string>(type: "text", nullable: false),
                    GalleryJson = table.Column<string>(type: "jsonb", nullable: false),
                    ColorsJson = table.Column<string>(type: "jsonb", nullable: false),
                    SizesJson = table.Column<string>(type: "jsonb", nullable: false),
                    TryOnEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    TryOnGarmentX = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    TryOnGarmentY = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    TryOnModelX = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsFeatured = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.UniqueConstraint("AK_Products_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Products_Categories_TenantId_CategoryId",
                        columns: x => new { x.TenantId, x.CategoryId },
                        principalSchema: "vfit",
                        principalTable: "Categories",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Products_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Bills",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CustomerName = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    CustomerPhone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ShippingAddress = table.Column<string>(type: "text", nullable: true),
                    BillingStatus = table.Column<string>(type: "text", nullable: false),
                    PaymentMethod = table.Column<string>(type: "text", nullable: false),
                    PaymentStatus = table.Column<string>(type: "text", nullable: false),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ShippingFee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    VatAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IssuedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    VoidReason = table.Column<string>(type: "text", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bills", x => x.Id);
                    table.UniqueConstraint("AK_Bills_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Bills_Orders_TenantId_OrderId",
                        columns: x => new { x.TenantId, x.OrderId },
                        principalSchema: "vfit",
                        principalTable: "Orders",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bills_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderShipmentLogs",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<string>(type: "text", nullable: true),
                    ToStatus = table.Column<string>(type: "text", nullable: false),
                    Carrier = table.Column<string>(type: "text", nullable: true),
                    TrackingNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    LocationOrNote = table.Column<string>(type: "text", nullable: true),
                    ActorName = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderShipmentLogs", x => x.Id);
                    table.UniqueConstraint("AK_OrderShipmentLogs_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_OrderShipmentLogs_Orders_TenantId_OrderId",
                        columns: x => new { x.TenantId, x.OrderId },
                        principalSchema: "vfit",
                        principalTable: "Orders",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderShipmentLogs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductImages",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductImages", x => x.Id);
                    table.UniqueConstraint("AK_ProductImages_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductImages_Products_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "vfit",
                        principalTable: "Products",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductImages_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductVariantSkus",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuCode = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    Size = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    ColorName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ColorHex = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    StockQty = table.Column<int>(type: "integer", nullable: false),
                    ReservedQty = table.Column<int>(type: "integer", nullable: false),
                    ReorderPoint = table.Column<int>(type: "integer", nullable: false),
                    AverageCost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductVariantSkus", x => x.Id);
                    table.UniqueConstraint("AK_ProductVariantSkus_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_VfitSku_Stock", "\"StockQty\" >= 0 AND \"ReservedQty\" >= 0 AND \"ReservedQty\" <= \"StockQty\" AND \"ReorderPoint\" >= 0 AND \"AverageCost\" >= 0");
                    table.ForeignKey(
                        name: "FK_ProductVariantSkus_Products_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "vfit",
                        principalTable: "Products",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductVariantSkus_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    BillId = table.Column<Guid>(type: "uuid", nullable: true),
                    Channel = table.Column<string>(type: "text", nullable: false),
                    ProviderName = table.Column<string>(type: "text", nullable: false),
                    DestinationAccount = table.Column<string>(type: "text", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TransferMemo = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    ProviderTransId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    CustomerPhone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    StaffNote = table.Column<string>(type: "text", nullable: true),
                    VerifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VerifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.Id);
                    table.UniqueConstraint("AK_PaymentTransactions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Bills_TenantId_BillId",
                        columns: x => new { x.TenantId, x.BillId },
                        principalSchema: "vfit",
                        principalTable: "Bills",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Orders_TenantId_OrderId",
                        columns: x => new { x.TenantId, x.OrderId },
                        principalSchema: "vfit",
                        principalTable: "Orders",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryLedger",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantSkuId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuCode = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    MovementType = table.Column<string>(type: "text", nullable: false),
                    BeforeStockQty = table.Column<int>(type: "integer", nullable: false),
                    DeltaQty = table.Column<int>(type: "integer", nullable: false),
                    AfterStockQty = table.Column<int>(type: "integer", nullable: false),
                    BeforeReservedQty = table.Column<int>(type: "integer", nullable: false),
                    AfterReservedQty = table.Column<int>(type: "integer", nullable: false),
                    ReferenceType = table.Column<string>(type: "text", nullable: false),
                    ReferenceCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryLedger", x => x.Id);
                    table.UniqueConstraint("AK_InventoryLedger_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_InventoryLedger_ProductVariantSkus_TenantId_VariantSkuId",
                        columns: x => new { x.TenantId, x.VariantSkuId },
                        principalSchema: "vfit",
                        principalTable: "ProductVariantSkus",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryLedger_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantSkuId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuCode = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    ProductName = table.Column<string>(type: "text", nullable: false),
                    Size = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    ColorName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ColorHex = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    ThumbnailUrl = table.Column<string>(type: "text", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.UniqueConstraint("AK_OrderItems_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_TenantId_OrderId",
                        columns: x => new { x.TenantId, x.OrderId },
                        principalSchema: "vfit",
                        principalTable: "Orders",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderItems_ProductVariantSkus_TenantId_VariantSkuId",
                        columns: x => new { x.TenantId, x.VariantSkuId },
                        principalSchema: "vfit",
                        principalTable: "ProductVariantSkus",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "vfit",
                        principalTable: "Products",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockReceiptItems",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantSkuId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuCode = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    ProductName = table.Column<string>(type: "text", nullable: false),
                    Size = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    ColorName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReceiptItems", x => x.Id);
                    table.UniqueConstraint("AK_StockReceiptItems_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_StockReceiptItems_ProductVariantSkus_TenantId_VariantSkuId",
                        columns: x => new { x.TenantId, x.VariantSkuId },
                        principalSchema: "vfit",
                        principalTable: "ProductVariantSkus",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReceiptItems_Products_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "vfit",
                        principalTable: "Products",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReceiptItems_StockReceipts_TenantId_ReceiptId",
                        columns: x => new { x.TenantId, x.ReceiptId },
                        principalSchema: "vfit",
                        principalTable: "StockReceipts",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StockReceiptItems_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BillDetails",
                schema: "vfit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantSkuId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuCode = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    ItemName = table.Column<string>(type: "text", nullable: false),
                    Size = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    ColorName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillDetails", x => x.Id);
                    table.UniqueConstraint("AK_BillDetails_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_BillDetails_Bills_TenantId_BillId",
                        columns: x => new { x.TenantId, x.BillId },
                        principalSchema: "vfit",
                        principalTable: "Bills",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BillDetails_OrderItems_TenantId_OrderItemId",
                        columns: x => new { x.TenantId, x.OrderItemId },
                        principalSchema: "vfit",
                        principalTable: "OrderItems",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BillDetails_ProductVariantSkus_TenantId_VariantSkuId",
                        columns: x => new { x.TenantId, x.VariantSkuId },
                        principalSchema: "vfit",
                        principalTable: "ProductVariantSkus",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BillDetails_Products_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "vfit",
                        principalTable: "Products",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BillDetails_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BillDetails_TenantId_BillId",
                schema: "vfit",
                table: "BillDetails",
                columns: new[] { "TenantId", "BillId" });

            migrationBuilder.CreateIndex(
                name: "IX_BillDetails_TenantId_OrderItemId",
                schema: "vfit",
                table: "BillDetails",
                columns: new[] { "TenantId", "OrderItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_BillDetails_TenantId_ProductId",
                schema: "vfit",
                table: "BillDetails",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_BillDetails_TenantId_VariantSkuId",
                schema: "vfit",
                table: "BillDetails",
                columns: new[] { "TenantId", "VariantSkuId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bills_TenantId_BillNumber",
                schema: "vfit",
                table: "Bills",
                columns: new[] { "TenantId", "BillNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bills_TenantId_IssuedAtUtc",
                schema: "vfit",
                table: "Bills",
                columns: new[] { "TenantId", "IssuedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Bills_TenantId_OrderCode_CustomerPhone",
                schema: "vfit",
                table: "Bills",
                columns: new[] { "TenantId", "OrderCode", "CustomerPhone" });

            migrationBuilder.CreateIndex(
                name: "IX_Bills_TenantId_OrderId",
                schema: "vfit",
                table: "Bills",
                columns: new[] { "TenantId", "OrderId" },
                unique: true,
                filter: "\"BillingStatus\" = 'Issued'");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_TenantId_IsActive_SortOrder_Id",
                schema: "vfit",
                table: "Categories",
                columns: new[] { "TenantId", "IsActive", "SortOrder", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_TenantId_Slug1",
                schema: "vfit",
                table: "Categories",
                columns: new[] { "TenantId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryLedger_TenantId_CreatedAtUtc",
                schema: "vfit",
                table: "InventoryLedger",
                columns: new[] { "TenantId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryLedger_TenantId_SkuCode_CreatedAtUtc",
                schema: "vfit",
                table: "InventoryLedger",
                columns: new[] { "TenantId", "SkuCode", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryLedger_TenantId_VariantSkuId",
                schema: "vfit",
                table: "InventoryLedger",
                columns: new[] { "TenantId", "VariantSkuId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_TenantId_OrderId1",
                schema: "vfit",
                table: "OrderItems",
                columns: new[] { "TenantId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_TenantId_ProductId1",
                schema: "vfit",
                table: "OrderItems",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_TenantId_VariantSkuId",
                schema: "vfit",
                table: "OrderItems",
                columns: new[] { "TenantId", "VariantSkuId" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_CheckoutRequestId",
                schema: "vfit",
                table: "Orders",
                columns: new[] { "TenantId", "CheckoutRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_CreatedAtUtc",
                schema: "vfit",
                table: "Orders",
                columns: new[] { "TenantId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_OrderCode1",
                schema: "vfit",
                table: "Orders",
                columns: new[] { "TenantId", "OrderCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_OrderStatus_CreatedAtUtc",
                schema: "vfit",
                table: "Orders",
                columns: new[] { "TenantId", "OrderStatus", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_PaymentStatus_PaidAtUtc",
                schema: "vfit",
                table: "Orders",
                columns: new[] { "TenantId", "PaymentStatus", "PaidAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderShipmentLogs_TenantId_OrderId",
                schema: "vfit",
                table: "OrderShipmentLogs",
                columns: new[] { "TenantId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TenantId_BillId",
                schema: "vfit",
                table: "PaymentTransactions",
                columns: new[] { "TenantId", "BillId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TenantId_Channel_CreatedAtUtc",
                schema: "vfit",
                table: "PaymentTransactions",
                columns: new[] { "TenantId", "Channel", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TenantId_Channel_ProviderTransId",
                schema: "vfit",
                table: "PaymentTransactions",
                columns: new[] { "TenantId", "Channel", "ProviderTransId" },
                unique: true,
                filter: "\"ProviderTransId\" IS NOT NULL AND \"Status\" <> 'Rejected'");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TenantId_OrderId1",
                schema: "vfit",
                table: "PaymentTransactions",
                columns: new[] { "TenantId", "OrderId" },
                unique: true,
                filter: "\"Status\" IN ('PendingVerify', 'Verified')");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TenantId_Status_CreatedAtUtc1",
                schema: "vfit",
                table: "PaymentTransactions",
                columns: new[] { "TenantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TenantId_TransactionCode1",
                schema: "vfit",
                table: "PaymentTransactions",
                columns: new[] { "TenantId", "TransactionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductImages_TenantId_ProductId",
                schema: "vfit",
                table: "ProductImages",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_CategoryId1",
                schema: "vfit",
                table: "Products",
                columns: new[] { "TenantId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_Code1",
                schema: "vfit",
                table: "Products",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_IsActive_CategoryId_SortOrder_Id",
                schema: "vfit",
                table: "Products",
                columns: new[] { "TenantId", "IsActive", "CategoryId", "SortOrder", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_Slug1",
                schema: "vfit",
                table: "Products",
                columns: new[] { "TenantId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariantSkus_TenantId_ProductId_IsActive",
                schema: "vfit",
                table: "ProductVariantSkus",
                columns: new[] { "TenantId", "ProductId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariantSkus_TenantId_ProductId_Size_ColorName",
                schema: "vfit",
                table: "ProductVariantSkus",
                columns: new[] { "TenantId", "ProductId", "Size", "ColorName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariantSkus_TenantId_SkuCode",
                schema: "vfit",
                table: "ProductVariantSkus",
                columns: new[] { "TenantId", "SkuCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockReceiptItems_TenantId_ProductId",
                schema: "vfit",
                table: "StockReceiptItems",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockReceiptItems_TenantId_ReceiptId",
                schema: "vfit",
                table: "StockReceiptItems",
                columns: new[] { "TenantId", "ReceiptId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockReceiptItems_TenantId_VariantSkuId",
                schema: "vfit",
                table: "StockReceiptItems",
                columns: new[] { "TenantId", "VariantSkuId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_TenantId_ReceiptCode",
                schema: "vfit",
                table: "StockReceipts",
                columns: new[] { "TenantId", "ReceiptCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_TenantId_Status_CreatedAtUtc",
                schema: "vfit",
                table: "StockReceipts",
                columns: new[] { "TenantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StorePaymentConfigs_TenantId",
                schema: "vfit",
                table: "StorePaymentConfigs",
                column: "TenantId",
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO platform."Applications" ("Id", "Name") VALUES ('virtualfit', 'VirtualFit Store')
                    ON CONFLICT ("Id") DO NOTHING;
                INSERT INTO platform."Tenants" ("Id", "Key", "Name", "IsActive", "CreatedAtUtc") VALUES
                    ('6ba7809b-1af1-42ad-80e7-a2da9d58c005', 'virtualfit-default', 'VirtualFit Studio', TRUE, CURRENT_TIMESTAMP)
                    ON CONFLICT ("Id") DO NOTHING;
                INSERT INTO platform."TenantApplications" ("Id", "TenantId", "AppKey", "IsEnabled", "AllowSelfRegistration", "ProvisioningStatus", "SeedVersion") VALUES
                    ('6ba7809b-1af1-42ad-80e7-a2da9d58c015', '6ba7809b-1af1-42ad-80e7-a2da9d58c005', 'virtualfit', TRUE, FALSE, 'Provisioning', 0)
                    ON CONFLICT ("TenantId", "AppKey") DO NOTHING;
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BillDetails",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "InventoryLedger",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "OrderShipmentLogs",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "PaymentTransactions",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "ProductImages",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "StockReceiptItems",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "StorePaymentConfigs",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "OrderItems",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "Bills",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "StockReceipts",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "ProductVariantSkus",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "Orders",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "Products",
                schema: "vfit");

            migrationBuilder.DropTable(
                name: "Categories",
                schema: "vfit");

            migrationBuilder.Sql("""
                DELETE FROM platform."TenantMemberships" WHERE "AppKey" = 'virtualfit';
                DELETE FROM platform."TenantSeedHistory" WHERE "AppKey" = 'virtualfit';
                DELETE FROM platform."TenantApplications" WHERE "AppKey" = 'virtualfit';
                DELETE FROM platform."Applications" WHERE "Id" = 'virtualfit';
                """);
        }
    }
}
