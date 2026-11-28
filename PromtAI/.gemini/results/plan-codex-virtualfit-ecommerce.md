# KẾ HOẠCH TRIỂN KHAI FULLSTACK E-COMMERCE MỚI — `FE_VirtualFit` & MODULE `VirtualFit` (THEO TEMPLATE SPATIAL TRY-ON ARC)

> **Mục tiêu**: Xây dựng **một ứng dụng E-commerce thời trang & thử đồ ảo 3D mới hoàn toàn (`appKey = "virtualfit"`, `FE_VirtualFit` chạy ở port `5178`, schema DB `vfit`)** tích hợp trọn vẹn vào nền tảng đa công ty **OnePortal** (`.NET 10` Modular Monolith + `YARP Gateway :54612` + `FE_Portal :5176` + `FE_Tenant :5175`), với mặt tiền Storefront tuân thủ chính xác **# VirtualFit: Spatial Try-On Arc** và đầy đủ phân hệ nghiệp vụ bán lẻ: **Danh mục, Sản phẩm & Biến thể SKU, Order & Quy trình Giao hàng, Bill & Bill Detail, Tồn kho, Nhập hàng, Thanh toán Ví MoMo & Ngân hàng VietQR**.

---

## 0. TÀI NGUYÊN HÌNH ẢNH ĐÃ ĐƯỢC TẢI SẴN TRÊN MÁY (OFFLINE-READY CHO CODEX)

Toàn bộ hình ảnh gốc từ prompt và ảnh sản phẩm thực tế đã được tải, tách lớp và kiểm tra trực quan sẵn tại thư mục:
`PromtAI/.gemini/results/assets/virtualfit/`

**Khi khởi tạo `FE_VirtualFit`, Codex chỉ cần copy toàn bộ thư mục này sang `FE_VirtualFit/public/assets/virtualfit/`** để trang chạy 100% nội bộ không phụ thuộc mạng ngoài hay lo hỏng hotlink:

| Nhóm / File | Nguồn & Công dụng | Kích thước / Vai trò |
|---|---|---|
| `living-room.webp` | Room background Scandinavian từ link Higgsfield trong prompt | Nền `.room` cố định toàn màn hình + parallax |
| `model-sheet.webp` | Model spritesheet 5 dáng người từ link Higgsfield trong prompt | Thử đồ `#mCur` / `#mNext` với `background-size: 513% 111.76%` |
| `garment-sheet.webp` | Garment spritesheet 3×2 từ link Higgsfield trong prompt | Ảnh thẻ card trong 3D Arc `Tops` (`background-size: 320% 212.5%`) |
| `top-basic-tee.png`, `top-basic-sweater.png`, `top-linen-shirt.png`, `top-grey-hoodie.png`, `top-ringer-tee.png`, `top-navy-tee.png` | 6 ảnh áo tách nền `640×640` từ `garment-sheet.webp` | Dùng cho danh mục `Tops` trong trang Shop, Chi tiết, Giỏ hàng, Bill & Admin |
| `bottoms-charcoal-trousers.png`, `bottoms-jeans.jpg` | Ảnh quần tây xám & denim selvedge | Dùng cho danh mục `Bottoms` (Seed + Storefront) |
| `outerwear-cotton-jacket.jpg`, `outerwear-check-shirt.webp` | Ảnh áo khoác kaki cotton & áo khoác sơ mi caro studio | Dùng cho danh mục `Outerwear` (Seed + Storefront) |
| `shoes-sneakers.webp`, `shoes-sneaker-classic.webp`, `shoes-puma-suede.webp`, `shoes-loafers.jpg` | 4 ảnh giày sneaker & giày lười da | Dùng cho danh mục `Shoes` (Seed + Storefront) |
| `acc-watch.webp`, `acc-sunglasses.webp`, `acc-leather-bag.webp`, `acc-tote.jpg`, `acc-backpack.png` | 5 ảnh đồng hồ, kính mát, túi da, túi tote, ba lô | Dùng cho danh mục `Accessories` (Seed + Storefront) |

---

## 1. TÍCH HỢP HỆ SINH THÁI ONEPORTAL (ĐĂNG KÝ APP MỚI `virtualfit`)

| Thành phần | File cần sửa | Thay đổi cụ thể |
|---|---|---|
| **Domain Constants** | `BE/src/Domain/Entities/Tenancy/TenantDefaults.cs` | Thêm `VirtualFitId = Guid.Parse("6ba7809b-1af1-42ad-80e7-a2da9d58c005");` và thêm `"virtualfit"` vào `ApplicationKeys = ["landing", "quoting", "photoprint", "virtualfit"];`. |
| **Seed & Provisioning** | `BE/src/Persistence/Initialization/DatabaseInitializer.cs` | Đăng ký `new VirtualFitFoundationSeed()` vào `Steps`; thêm nhánh `"virtualfit" => "VirtualFit Store"` khi seed `PlatformApplication`; kiểm tra bảng `to_regclass('vfit."Products"')` trước khi seed. |
| **DbContext Scoping** | `BE/src/Persistence/ApplicationDbContext.cs` | Cập nhật `ApplicationFor(Type type)`: nhận diện namespace `".VirtualFit"` -> `"virtualfit"` và khai báo toàn bộ `DbSet<Vfit...>` của module mới. |
| **YARP Gateway & CORS** | `BE/src/Gateway/appsettings.json` & `Program.cs` | Thêm route `"virtualfit-pay"` (`/t/{tenantKey}/api/v1/virtualfit/payments/*` với RateLimiter riêng) + `"virtualfit"` (`/t/{tenantKey}/api/v1/virtualfit/{**remainder}` -> cluster `virtualfit` tới `http://127.0.0.1:54611/`); bổ sung `"http://localhost:5178"` vào CORS default origins. |
| **Portal Shell** | `FE_Portal/src/applications.js` | Thêm `virtualFitOrigin = readAppOrigin(import.meta.env.VITE_VIRTUALFIT_ORIGIN, '5178')`, đưa `{ key: 'virtualfit', name: 'VirtualFit Store', description: 'Thời trang thử đồ 3D, tồn kho, đơn hàng & thanh toán MoMo/QR', origin: uniqueOrigin(virtualFitOrigin) }` vào `Applications`. |
| **Tenant Admin App List** | `FE_Tenant/src/applications.js` | Thêm `{ key: 'virtualfit', name: 'VirtualFit', icon: Shirt, description: 'Bán hàng thời trang 3D Try-On, kho, nhập hàng & hóa đơn.' }` vào `applications` để cài/gỡ cài đặt cho từng công ty. |
| **Arch Verification Script** | `scripts/verify-frontend-architecture.mjs` | Thêm `'FE_VirtualFit'` vào mảng `apps` và kiểm tra bắt buộc `scopeRequest`, `assertCurrentScope`, `test`, `build`. |

---

## 2. KIẾN TRÚC BACKEND MODULE `VirtualFit` (`BE/`) — SCHEMA `vfit`

> **Quy tắc bắt buộc (tránh fail `BE/test/Architecture.Tests/`)**:
> 1. `Contract/Services/V1/VirtualFit/<Nghiệp vụ>/`: CHỈ được dùng đúng 3 tên file **`Command.cs`**, **`Query.cs`**, **`Response.cs`** (`SolutionStructureTests.cs`).
> 2. `Application/UseCases/V1/Commands/VirtualFit/<Nghiệp vụ>/` và `.../Queries/VirtualFit/<Nghiệp vụ>/`: Handler bắt buộc có đuôi **`*Handler.cs`** (độ sâu 4 từ `V1`), Validator bắt buộc nằm trong subfolder **`Validators/`** có đuôi **`*Validator.cs`**.
> 3. `Domain/Entities/VirtualFit/`: mọi entity nghiệp vụ phải triển khai **`ITenantEntity`** (`AggregateRoot<Guid>` / `TenantEntity<Guid>`) để vượt qua `TenantArchitectureTests.cs`.
> 4. Không tham chiếu chéo UseCase giữa `VirtualFit` với `PhotoPrint`, `Quoting`, `Landing`. Bổ sung rule kiểm tra isolation tương tự vào `TenantArchitectureTests.cs`.

### 2.1. Thiết kế Entities & Database (`BE/src/Domain/Entities/VirtualFit/` + `BE/src/Persistence/Configurations/VirtualFit/`)

1. **Danh mục & Sản phẩm (`VfitCategory`, `VfitProduct`, `VfitProductVariantSku`)**:
   - **`VfitCategory`**: `Id`, `Slug` (unique per tenant), `Name` (`Tops`, `Bottoms`, `Outerwear`, `Shoes`, `Accessories`), `Description`, `ImageUrl`, `SortOrder`, `IsActive`.
   - **`VfitProduct`**: `Id`, `CategoryId` (FK), `Code` (unique per tenant), `Slug` (unique per tenant), `Name`, `Summary`, `Description`, `BasePrice (decimal)`, `CompareAtPrice (decimal?)`, `ThumbnailUrl`, `GalleryJson`, `ColorsJson` (`[{ name, hex }]`), `SizesJson` (`["S","M","L","XL"]`), `TryOnEnabled (bool)`, `TryOnGarmentX (decimal)`, `TryOnGarmentY (decimal)`, `TryOnModelX (decimal)`, `SortOrder`, `IsFeatured`, `IsActive`, `Revision`.
   - **`VfitProductVariantSku` (Quản lý Tồn kho theo từng biến thể Size × Màu)**:
     - `Id`, `ProductId` (FK), `SkuCode` (`VF-TEE-WHT-M`, unique per tenant), `Size` (`S` | `M` | `L` | `XL` | `FreeSize`), `ColorName`, `ColorHex`, `StockQty (int)` (**tồn kho thực tế**), `ReservedQty (int)` (**đang giữ bởi đơn chưa xuất giao**), `ReorderPoint (int)` (mức cảnh báo tồn thấp, mặc định `5`), `AverageCost (decimal)` (giá vốn bình quân / nhập gần nhất), `IsActive`, `Revision`.
     - Thuộc tính tính sẵn: `AvailableQty => Math.Max(0, StockQty - ReservedQty)`.

2. **Nhập hàng & Sổ biến động Tồn kho (`VfitStockReceipt`, `VfitStockReceiptItem`, `VfitInventoryLedger`)**:
   - **`VfitStockReceipt` (Phiếu nhập hàng)**:
     - `Id`, `ReceiptCode` (`PN-yyyyMMdd-XXXX`, unique per tenant), `SupplierName`, `SupplierPhone`, `WarehouseLocation`, `Note`, `Status` (`Draft` | `Completed` | `Cancelled`), `TotalQuantity (int)`, `TotalCost (decimal)`, `CreatedByUserId`, `CreatedAtUtc`, `CompletedAtUtc`, `Revision`, `Items`.
   - **`VfitStockReceiptItem`**:
     - `Id`, `ReceiptId`, `VariantSkuId`, `ProductId`, `SkuCode`, `ProductName`, `Size`, `ColorName`, `Quantity`, `UnitCost`, `LineTotal`.
   - **`VfitInventoryLedger` (Thẻ kho / Nhật ký xuất-nhập-tồn)**:
     - `Id`, `VariantSkuId`, `SkuCode`, `MovementType` (`Import` | `SaleOut` | `ReserveHold` | `ReserveRelease` | `CustomerReturn` | `Adjustment`), `BeforeStockQty`, `DeltaQty`, `AfterStockQty`, `ReferenceType` (`Receipt` | `Order` | `Manual`), `ReferenceCode` (`PN-...` / `VF-...`), `Note`, `CreatedByUserId`, `CreatedAtUtc`.

3. **Order & Quy trình Đặt Giao Hàng (`VfitOrder`, `VfitOrderItem`, `VfitOrderShipmentLog`)**:
   - **`VfitOrder`**:
     - `Id`, `OrderCode` (`VF-yyyyMMdd-XXXX`, unique per tenant), `CustomerName`, `CustomerPhone`, `CustomerEmail`, `ShippingAddress`, `DeliveryMethod` (`StandardShipping` | `ExpressSameDay` | `StorePickup`), `ShippingCarrier` (`GHN` | `GHTK` | `Express2H` | `StorePickup`), `TrackingNumber`, `ShippingFee (decimal)`, `PaymentMethod` (`MoMo` | `BankVietQr` | `Cod`), `PaymentStatus` (`Unpaid` | `PendingVerify` | `Paid` | `Failed` | `Refunded`), `OrderStatus` (`Pending` | `Confirmed` | `Packing` | `Shipping` | `Delivered` | `Cancelled`), `SubTotal`, `DiscountTotal`, `GrandTotal`, `Notes`, `AdminNote`, `CreatedByUserId`, `CreatedAtUtc`, `PaidAtUtc`, `DeliveredAtUtc`, `Revision`, `Items`, `ShipmentLogs`.
   - **`VfitOrderItem`**:
     - `Id`, `OrderId`, `ProductId`, `VariantSkuId`, `SkuCode`, `ProductName`, `Size`, `ColorName`, `ColorHex`, `ThumbnailUrl`, `UnitPrice`, `Quantity`, `LineTotal`.
   - **`VfitOrderShipmentLog` (Nhật ký giao hàng từng mốc)**:
     - `Id`, `OrderId`, `FromStatus`, `ToStatus`, `Carrier`, `TrackingNumber`, `LocationOrNote`, `ActorName`, `CreatedAtUtc`.

4. **Bill & Bill Detail (`VfitBill`, `VfitBillDetail`)**:
   - **`VfitBill` (Hóa đơn bán hàng)**:
     - `Id`, `BillNumber` (`HD-yyyyMMdd-XXXX`, unique per tenant), `OrderId` (FK), `OrderCode`, `CustomerName`, `CustomerPhone`, `ShippingAddress`, `BillingStatus` (`Draft` | `Issued` | `Voided`), `PaymentMethod`, `PaymentStatus`, `SubTotal`, `ShippingFee`, `DiscountAmount`, `VatRate` (vd `8` hoặc `0`), `VatAmount`, `GrandTotal`, `PaidAmount`, `IssuedAtUtc`, `IssuedByUserId`, `VoidReason`, `Revision`, `Details`.
   - **`VfitBillDetail` (Chi tiết từng dòng hóa đơn)**:
     - `Id`, `BillId`, `OrderItemId`, `ProductId`, `VariantSkuId`, `SkuCode`, `ItemName`, `Size`, `ColorName`, `Quantity`, `UnitPrice`, `DiscountAmount`, `LineTotal`, `TaxAmount`.
   - **Liên kết nghiệp vụ**: Khi giao dịch thanh toán MoMo/Ngân hàng được `Verify` thành `Paid` hoặc khi Admin chuyển đơn sang `Confirmed`/`Delivered`, hệ thống hỗ trợ xuất `VfitBill` + danh sách `VfitBillDetail` tự động (tránh xuất trùng hóa đơn đang `Issued` trên cùng `OrderId`).

5. **Thanh toán MoMo, Ngân hàng VietQR & Cấu hình Kênh (`VfitStorePaymentConfig`, `VfitPaymentTransaction`)**:
   - **`VfitStorePaymentConfig`**:
     - `Id`, `StoreName`, `Hotline`, `Address`, `MomoEnabled (bool)`, `MomoPartnerName`, `MomoPhone`, `MomoQrImageUrl`, `MomoPayLinkTemplate`, `BankEnabled (bool)`, `BankCode` (`VCB` | `MB` | `TCB` | ...), `BankName`, `BankAccountNumber`, `BankAccountName`, `BankBranch`, `UpdatedAtUtc`.
   - **`VfitPaymentTransaction`**:
     - `Id`, `TransactionCode` (`PAY-yyyyMMdd-XXXX`), `OrderId`, `OrderCode`, `BillId`, `Channel` (`MoMo` | `BankVietQr`), `ProviderName` (`Ví MoMo` / `MB Bank` / `Vietcombank`), `DestinationAccount`, `Amount (decimal)`, `TransferMemo`, `ProviderTransId` (mã giao dịch ví MoMo hoặc mã bút toán ngân hàng), `CustomerPhone`, `Note`, `Status` (`PendingVerify` | `Verified` | `Rejected`), `StaffNote`, `VerifiedByUserId`, `CreatedAtUtc`, `VerifiedAtUtc`, `Revision`.

### 2.2. Nghiệp vụ Tồn kho & Nhập hàng An toàn (Concurrency + Transaction)
- **Khi khách tạo Order (`POST /api/v1/virtualfit/orders`)**:
  - Mở DB transaction + dùng PostgreSQL advisory lock (`pg_advisory_xact_lock`) theo `TenantId`.
  - Duyệt từng `OrderItemInput` -> đọc `VfitProductVariantSku`. Nếu `StockQty - ReservedQty < item.Quantity` -> trả lỗi `409 Conflict` nêu rõ SKU & số lượng còn có thể đặt (`"Áo Linen Shirt (Trắng / L) chỉ còn 3 sản phẩm trong kho."`).
  - Cộng `sku.ReservedQty += item.Quantity`, ghi `VfitInventoryLedger (ReserveHold)`, tạo `VfitOrder` (`Status = "Pending"`, `PaymentStatus = "Unpaid"`), trả về `orderCode`, `grandTotal`, thông tin thanh toán MoMo/VietQR.
- **Khi Order chuyển trạng thái giao hàng (`PUT /api/v1/virtualfit/orders/{id}/status`)**:
  - Kiểm tra `ExpectedRevision` (409 nếu stale).
  - Ràng buộc chuyển trạng thái hợp lệ: `Pending -> Confirmed -> Packing -> Shipping -> Delivered` (hoặc `Cancelled` trước khi `Delivered`).
  - Khi chuyển sang `Shipping` (xuất kho giao shipper): thực hiện `sku.StockQty -= item.Quantity`, `sku.ReservedQty -= item.Quantity`, ghi `VfitInventoryLedger (SaleOut)`.
  - Khi hủy đơn (`Cancelled`): nếu trước `Shipping` -> giải phóng `sku.ReservedQty -= item.Quantity` (`ReserveRelease`); nếu sau `Shipping` -> hoàn trả kho `sku.StockQty += item.Quantity` (`CustomerReturn`).
- **Khi Nhập hàng (`POST /api/v1/virtualfit/inventory/receipts` & `PUT .../complete`)**:
  - Tạo phiếu nhập `Draft` -> khi bấm **`Hoàn tất nhập hàng`**: trong transaction cộng `sku.StockQty += item.Quantity`, cập nhật `sku.AverageCost`, ghi `VfitInventoryLedger (Import)`, đánh dấu phiếu `Completed` không cho sửa ngược.

### 2.3. API Endpoints (`BE/src/Presentation/APIs/VirtualFit/`)
Nhóm prefix `/api/v1/virtualfit` (qua YARP Gateway thành `/t/{tenantKey}/api/v1/virtualfit/...`):
1. **`VirtualFitCatalogApi.cs`**:
   - `GET /categories` (`AllowAnonymous`), `POST /categories`, `PUT /categories/{id:guid}`, `DELETE /categories/{id:guid}` (`AdminOnly`)
   - `GET /products` (`AllowAnonymous` — lọc `categorySlug`, `search`, `inStockOnly`, `sort`, `page`, `pageSize`), `GET /products/{slug}` (`AllowAnonymous`, trả kèm `VariantSkus[]` có tồn kho khả dụng)
   - `POST /products`, `PUT /products/{id:guid}`, `DELETE /products/{id:guid}`, `PUT /products/{id:guid}/skus` (`AdminOnly`)
2. **`VirtualFitInventoryApi.cs`** (`AdminOnly`):
   - `GET /inventory/skus` (lọc theo `lowStockOnly`, `search`, `categorySlug`)
   - `POST /inventory/adjust` (điều chỉnh kiểm kê + ghi `VfitInventoryLedger`)
   - `GET /inventory/ledger` (nhật ký xuất nhập tồn theo SKU / khoảng thời gian)
   - `GET /inventory/receipts`, `POST /inventory/receipts`, `PUT /inventory/receipts/{id:guid}/complete`, `PUT /inventory/receipts/{id:guid}/cancel`
3. **`VirtualFitOrdersApi.cs`**:
   - `POST /orders` (`AllowAnonymous`), `GET /orders/track` (`AllowAnonymous` — theo `orderCode + customerPhone`)
   - `GET /orders` (`AdminOnly`), `GET /orders/{id:guid}` (`AdminOnly`), `PUT /orders/{id:guid}/status` (`AdminOnly`, nhận `status`, `shippingCarrier`, `trackingNumber`, `note`, `expectedRevision`)
4. **`VirtualFitBillsApi.cs`**:
   - `GET /bills/track` (`AllowAnonymous` — khách xem Bill & Bill Detail theo `billNumber` hoặc `orderCode + phone`)
   - `GET /bills` (`AdminOnly`), `GET /bills/{id:guid}` (`AdminOnly` — trả `VfitBill` + `Details[]`), `POST /bills/issue-from-order/{orderId:guid}` (`AdminOnly`), `PUT /bills/{id:guid}/void` (`AdminOnly`)
5. **`VirtualFitPaymentsApi.cs`**:
   - `GET /payments/config` (`AllowAnonymous` — trả cấu hình MoMo & Ngân hàng công khai của shop), `PUT /payments/config` (`AdminOnly`)
   - `POST /payments/momo-confirm` (`AllowAnonymous` — nhận `orderCode`, `amount`, `momoTransId`, `customerPhone`, `note`), `POST /payments/bank-confirm` (`AllowAnonymous` — nhận `orderCode`, `bankCode`, `amount`, `transferMemo`, `customerPhone`, `note`)
   - `GET /payments` (`AdminOnly`), `PUT /payments/{id:guid}/verify` (`AdminOnly` — xác nhận tiền về -> set `Order.PaymentStatus = "Paid"` + auto `IssueBill` nếu đơn chưa có Bill!)

### 2.4. Foundation Seed (`BE/src/Persistence/Initialization/VirtualFitFoundationSeed.cs`)
- `AppKey => "virtualfit"`, `Key => "foundation"`, `Version => 1`.
- Seed tự động khi bật app `virtualfit` cho bất kỳ công ty nào:
  - **5 Danh mục**: `Tops`, `Bottoms`, `Outerwear`, `Shoes`, `Accessories`.
  - **15 Sản phẩm chuẩn hình ảnh từ `FE_VirtualFit/public/assets/virtualfit/`**:
    - 5 sản phẩm chủ lực **Spatial Try-On Arc** ở danh mục `Tops` (`Basic T-shirt` `$45` / `1.090.000đ`, `Basic Sweater` `$105`, `Linen Shirt` `$95`, `Grey Hoodie` `$110`, `Ringer Tee` `$55`) khớp 100% tọa độ `g` (`[x%, y%]`) trên `garment-sheet.webp` và `m` (`x%`) trên `model-sheet.webp`, cùng `Navy Crew Tee` dùng `top-navy-tee.png`.
    - 2 sản phẩm `Bottoms` (`Charcoal Tailored Trousers`, `Raw Selvedge Denim Jeans`).
    - 2 sản phẩm `Outerwear` (`Minimalist Cotton Field Jacket`, `Studio Check Overshirt`).
    - 3 sản phẩm `Shoes` (`Classic Suede Sneakers`, `Air High-Top Trainers`, `Handwoven Leather Loafers`).
    - 3 sản phẩm `Accessories` (`Master Leather Strap Watch`, `Tortoise Club Sunglasses`, `Structured Leather Tote`).
  - **SKU Tồn kho**: Mỗi sản phẩm seed 3–4 SKU theo Size × Màu (`StockQty` 10–45 cái; cố ý seed 2 SKU tồn dưới `ReorderPoint = 5` để giao diện Cảnh báo tồn kho có dữ liệu demo ngay!).
  - **Dữ liệu giao dịch mẫu**: 1 Phiếu nhập hàng `Completed` (`PN-20261128-0001`), 2 Đơn hàng (`Delivered` đã xuất **Bill + Bill Detail** + giao dịch `Verified` qua MoMo/VietQR, và `Pending` đang chờ đóng gói & đối soát VietQR), 1 `VfitStorePaymentConfig` mặc định (`MoMo` + `MB Bank`).

---

## 3. KIẾN TRÚC FRONTEND MỚI `FE_VirtualFit/` (DEV PORT `5178`)

### 3.1. Khởi tạo Project & Design Tokens VisionOS Glassmorphism
- Copy toàn bộ ảnh từ `PromtAI/.gemini/results/assets/virtualfit/*` -> **`FE_VirtualFit/public/assets/virtualfit/`**.
- `package.json`: `react: ^19.0.0`, `react-dom: ^19.0.0`, `react-router-dom: ^7.2.0`, `lucide-react: ^0.475.0`, `qrcode: ^1.5.4`, `axios: ^1.7.9`, `@oneportal/uiverse-ui: file:../packages/uiverse-ui`, `vitest`, `@testing-library/react`, `vite: ^6.1.0`, `tailwindcss: ^3.4.17`.
- `vite.config.js`: `port: 5178`, proxy `/api` & `^/t/[^/]+/api/` tới `http://127.0.0.1:54612` giống `FE_PhotoPrint`.
- `src/api/axios.js`: triển khai chuẩn **`scopeRequest`** & **`assertCurrentScope`** giống `FE_PhotoPrint/src/api/axios.js` để vượt qua `scripts/verify-frontend-architecture.mjs`.
- Font & CSS Tokens (`FE_VirtualFit/index.html`, `src/index.css`):
  - Font: `Inter` (400, 500, 600, 700, 800, 900) + `JetBrains Mono` (`tabular-nums` cho giá, số SKU, tồn kho, Bill/Order code).
  - Bề mặt Glass signature của VirtualFit:
    - `--room-bg: #e9e4dc`, `--ease: cubic-bezier(.2,.8,.2,1)`, `--MH: min(78vh, 62vw)` (trên mobile `min(62vh, 128vw)`).
    - Class `.vf-glass`: `background: linear-gradient(155deg, rgba(250,248,245,.30), rgba(150,144,136,.20) 48%, rgba(205,200,192,.24)); backdrop-filter: blur(22px) saturate(1.5); border: 1px solid rgba(255,255,255,.5); box-shadow: inset 0 1px 0 rgba(255,255,255,.7), inset 0 -1px 0 rgba(255,255,255,.12), 0 20px 50px -24px rgba(40,30,20,.45);`

### 3.2. Trải nghiệm Cốt lõi Trang Chủ (`/`) — Spatial Try-On Arc (Bám sát 100% Prompt)
- **`src/pages/HomeTryOnPage.jsx` + `src/components/tryon/SpatialTryOnStage.jsx` + `ScanRevealModel.jsx` + `GlassBuyDock.jsx` + `GlassCursor.jsx`**:
  1. **Nền `.room` & Chữ `.ghost` `FIT`**:
     - `living-room.webp` blur `2.5px` + `saturate(1.05)` + parallax chuột.
     - Chữ `FIT` khổng lồ (`Inter 900`, `rgba(255,255,255,.3)`) có 3 `<span>` bay lên lúc khởi động (`ie = 1 - (1 - intro)^3`).
  2. **Thanh Top Tabs `.tabs.glass`**:
     - Render 5 danh mục (`Tops`, `Bottoms`, `Outerwear`, `Shoes`, `Accessories`) từ `virtualfitCatalogApi.categories()`.
     - Vạch pill trắng trượt mượt (`transform` + `width`, `.6s --ease`). Khi chuyển tab: cập nhật bộ sản phẩm đang trình diễn trên Arc 3D (mặc định `Tops` là 5 sản phẩm lặp vòng thành 10 card trên Arc).
  3. **Thanh Rail trái `.rail.glass`**:
     - 4 nút tròn `42px`: Try-On Studio (`/`), Cửa hàng & Danh mục đầy đủ (`/shop`), Giỏ hàng trượt (`Drawer` + `/cart`), Theo dõi Đơn & Bill (`/orders/track`), và nút Quản trị Kho/Bill (`/admin`).
  4. **Sân khấu Arc 3D `.stage` & Scan Line Reveal `.model`**:
     - Giữ nguyên toán học arc từ prompt (`pos += (target - pos) * .11`, `u = mod(i - pos + 5, 10) - 5`, `perspective(1300px) translateZ(z) rotateY(ry)`, blur ở rìa, bobbing, diagonal `.sheen`).
     - Hỗ trợ kéo chuột, flick quán tính, cuộn wheel (`>= 60` delta), phím `ArrowLeft`/`ArrowRight`, 2 nút mũi tên `46px` (ẩn trên mobile), và click chọn card.
     - Khi Arc dừng vào item `Tops` có `tryOnEnabled`: kích hoạt **Web Animations Scan Line (`950ms cubic-bezier(.65,0,.35,1)`)** với `#mNext` clip inset + lưới `.grid` (`mix-blend-mode: screen`) + vệt sáng `.scan` (`2px`, wash `MH * 0.12`). Với item ở tab khác (`Bottoms`, `Outerwear`, `Shoes`, `Accessories`), hiển thị preview sản phẩm studio trên frosted glass stage mượt mà không lỗi crop.
     - Tôn trọng `@media (prefers-reduced-motion: reduce)`: bỏ bob/sheen/scan, đổi trực tiếp.
  5. **Thẻ Mua dưới đáy `.buy.glass` (kết nối dữ liệu Tồn kho & Giỏ hàng thật!)**:
     - Thumbnail `64px` (`top-basic-tee.png` / sprite crop), hiệu ứng **lăn chữ (`roll 620ms`)** cho Tên sản phẩm, Giá bán và Nhãn `Color · <name>`.
     - Chips chọn Size (`S`, `M`, `L`, `XL`) và chấm màu (`Color dots`): kết nối trực tiếp tới `VariantSkus[]` để **hiển thị badge tồn kho thực tế của tổ hợp Size × Màu đang chọn** (vd: `Còn 14 sp` hoặc vô hiệu hóa nút mua nếu `AvailableQty === 0`!).
     - 2 nút nhanh bên phải `.buy.glass`: **`+ Giỏ hàng`** và **`Mua ngay / Xem chi tiết`** (`/products/:slug`).
  6. **Custom Glass Cursor `.cur` (`58px`)**:
     - Hoạt động khi `@media (pointer: fine)` ở chế độ Try-On Stage (`TRY ON` trên card, `DRAG` ở khoảng trống, thu nhỏ `0.6` trên nút bấm). Tự động khôi phục con trỏ chuẩn khi mở dialog/drawer hoặc điều hướng sang các trang Shop/Checkout/Admin để tránh gây khó thao tác nhập liệu!

### 3.3. Đầy đủ Trang E-commerce Storefront (`/shop`, `/products/:slug`, `/cart`, `/checkout`, `/orders/track`, `/bills/:billNumber`)
1. **`CatalogPage.jsx` (`/shop`)**:
   - Giao diện frosted-glass card trên nền `#e9e4dc` / `.room` mờ nhẹ: lọc theo **Danh mục**, **Kích thước**, **Khoảng giá**, **Chỉ xem hàng còn kho**, tìm kiếm theo Tên/SKU.
   - Mỗi card hiển thị ảnh sản phẩm sạch (từ `/assets/virtualfit/`), tổng tồn kho còn lại, chấm màu biến thể và nút thêm nhanh vào giỏ hoặc mở Try-On nếu hỗ trợ.
2. **`ProductDetailPage.jsx` (`/products/:slug`)**:
   - Thư viện ảnh sản phẩm, chọn `Size × Color` cập nhật đúng `SkuCode`, `Price`, `AvailableQty`, mô tả chất liệu, nút **"Thử trên Spatial Arc"** (`/try-on?product=...`), **`Thêm vào giỏ`**, **`Đặt hàng ngay`**.
3. **`CartDrawer.jsx` & `CartPage.jsx` (`/cart`)**:
   - Hiển thị danh sách từng SKU (`Ảnh`, `Tên`, `SkuCode`, `Size`, `Màu`, `SL` có `+ / −` giới hạn tối đa theo `AvailableQty` tồn kho), tính tạm tính, kiểm tra lại tồn kho với server trước khi sang Checkout.
4. **`CheckoutPage.jsx` (`/checkout`) — Quy trình Đặt Giao Hàng & Thanh Toán MoMo / Ngân hàng**:
   - **Bước 1 — Thông tin Nhận hàng & Chọn Đơn vị Vận chuyển**:
     - Form: Họ tên, SĐT, Email, Địa chỉ giao, chọn `DeliveryMethod` (`Giao tiêu chuẩn GHN/GHTK 25.000đ`, `Hỏa tốc trong ngày 45.000đ`, `Nhận tại Showroom 0đ`).
   - **Bước 2 — Chọn Phương thức Thanh toán**:
     - **`Ví MoMo (Quét QR / Deep Link)`**
     - **`Chuyển khoản Ngân hàng (VietQR 24/7)`**
     - **`Thanh toán khi nhận hàng (COD)`**
   - **Bước 3 — Thanh toán tức thì & Ghi nhận Giao dịch (`PaymentCheckoutModal.jsx`)**:
     - Khi chọn **`MoMo`**: hiển thị QR Ví MoMo (`qrcode` / ảnh QR shop cấu hình), Số điện thoại ví shop, Số tiền khớp 100% đơn, Nội dung `VFxxxx MOMO`, ô nhập **Mã giao dịch MoMo (`MomoTransId`)** -> bấm **`Xác nhận đã thanh toán MoMo`** (`POST /payments/momo-confirm`).
     - Khi chọn **`Ngân hàng VietQR`**: chọn ngân hàng cấu hình (`MB Bank` / `Vietcombank`...), hiển thị QR VietQR động, `Copy` STK & nội dung `VFxxxx BANK`, ô ghi chú -> bấm **`Xác nhận đã chuyển khoản`** (`POST /payments/bank-confirm`).
     - Thành công: hiển thị mã đơn `VF-...`, link xem **Quy trình giao hàng (`/orders/track`)** và link xem **Bill chi tiết (`/bills/:billNumber`)**.
5. **`OrderTrackingPage.jsx` (`/orders/track`) & `BillDetailPage.jsx` (`/bills/:billNumber`)**:
   - **Order Tracking**: Nhập `Mã đơn + SĐT`, hiển thị Stepper **Quy trình đặt giao hàng 6 mốc** (`Chờ xác nhận` -> `Đã xác nhận` -> `Đang đóng gói` -> `Đang giao (Mã vận đơn & Nhà vận chuyển)` -> `Giao thành công`), kèm lịch sử `ShipmentLogs`, trạng thái thanh toán MoMo/VietQR, nút thanh toán bổ sung nếu đơn vẫn `Unpaid`, và nút **`Xem Hóa Đơn (Bill Detail)`**.
   - **Bill & Bill Detail View (`/bills/:billNumber`)**: Hóa đơn bán lẻ trình bày dạng frosted studio receipt sắc nét: Số Bill `HD-...`, ngày xuất, trạng thái `Đã thanh toán / Phát hành`, bảng **Chi tiết hóa đơn (`BillDetails`)** từng dòng `SKU | Sản phẩm | Size/Màu | SL | Đơn giá | Chiết khấu | Thành tiền`, tổng `SubTotal + ShippingFee + VAT = GrandTotal`, thông tin bút toán thanh toán (`MoMo #...` / `VietQR #...`), nút **`In Hóa Đơn`**.

### 3.4. Đầy đủ Phân hệ Quản trị Admin (`FE_VirtualFit/src/pages/admin/`)
Bảo vệ bằng `WorkspaceGate.jsx`, dùng chung `AdminLayout.jsx` đồng bộ phong cách VisionOS Glass + Light Clean Table (`#f4f2ee` / `#ffffff`):
1. **`AdminDashboardPage.jsx` (`/admin`)**: KPI Doanh thu hôm nay, Số đơn chờ duyệt/đang giao, **Cảnh báo SKU sắp hết tồn kho**, Giao dịch MoMo & VietQR chờ đối soát.
2. **`AdminCatalogPage.jsx` (`/admin/catalog`)**: Tabs CRUD **Danh mục (`VfitCategory`)** và **Sản phẩm + Biến thể SKU (`VfitProduct` + `VfitProductVariantSku`)** (cấu hình Size/Màu, giá vốn, tồn ban đầu, ngưỡng cảnh báo, upload/chọn ảnh từ `/assets/virtualfit/` hoặc ảnh mới, tọa độ Try-On).
3. **`AdminInventoryPage.jsx` (`/admin/inventory`)**:
   - Tab 1 — **Tồn kho hiện tại (`Stock Levels`)**: Bảng `SkuCode`, `Tên SP / Size / Màu`, `Tồn vật lý (StockQty)`, `Đang giữ đơn (ReservedQty)`, `Khả dụng (AvailableQty)`, badge đỏ **Sắp hết** nếu `AvailableQty <= ReorderPoint`, nút **`Điều chỉnh kiểm kê`** (`POST /inventory/adjust`).
   - Tab 2 — **Nhập hàng (`Stock Receipts`)**: Form tạo phiếu nhập hàng mới (Nhà cung cấp, SĐT, ghi chú, chọn nhiều SKU + Số lượng nhập + Giá nhập -> `Tổng tiền phiếu`), nút **`Hoàn tất nhập kho`** cộng ngay vào `StockQty` và cập nhật giá vốn bình quân.
   - Tab 3 — **Thẻ kho (`Inventory Ledger`)**: Lịch sử mọi biến động (`Import`, `ReserveHold`, `SaleOut`, `ReserveRelease`, `Adjustment`) gắn mã phiếu `PN-...` / mã đơn `VF-...`.
4. **`AdminOrdersPage.jsx` (`/admin/orders`)**: Danh sách đơn hàng, bộ lọc trạng thái giao hàng & thanh toán, Modal chi tiết đơn cho phép:
   - Chuyển từng bước giao hàng (`Confirmed -> Packing -> Shipping -> Delivered` / `Cancelled`) + nhập `ShippingCarrier` & `TrackingNumber`.
   - Nút **`Xuất Hóa Đơn (Issue Bill)`** tạo ngay `VfitBill` + `VfitBillDetail` từ đơn hàng.
5. **`AdminBillsPage.jsx` (`/admin/bills`)**: Danh sách toàn bộ **Bill**, xem & in chi tiết **`BillDetail`**, theo dõi số tiền đã thu và hủy hóa đơn (`Void`) khi cần thiết.
6. **`AdminPaymentsPage.jsx` (`/admin/payments`) & Cài đặt Thanh toán**:
   - Bảng đối soát giao dịch **Ví MoMo** & **Ngân hàng VietQR**: lọc theo kênh `MoMo` / `BankVietQr` và trạng thái `PendingVerify` / `Verified` / `Rejected`, nút **`Xác nhận đã nhận tiền`** (tự động set đơn thành `Paid` + xuất `Bill` nếu chưa có).
   - Tab **Cấu hình MoMo & Ngân hàng**: cài đặt SĐT/QR Ví MoMo và Số tài khoản/Ngân hàng VietQR của tiệm.

---

## 4. THỨ TỰ TRIỂN KHAI & KIỂM CHỨNG CHO CODEX

1. **Bước 1 — Đăng ký `AppKey = "virtualfit"` & Backend Schema (`BE/`)**:
   - Cập nhật `TenantDefaults.cs`, `DatabaseInitializer.cs`, `ApplicationDbContext.cs`, `Gateway/appsettings.json` & `Program.cs`.
   - Tạo đủ Domain Entities + EF Configurations (`Schema: "vfit"`) + EF Migration (`AddVirtualFitEcommerceSchema`).
2. **Bước 2 — Backend CQRS Contracts, Handlers, Inventory/Order/Bill/Payment Logic & Seed**:
   - Tạo Contracts (`Command.cs`, `Query.cs`, `Response.cs`) cho `Catalog`, `Inventory`, `Orders`, `Bills`, `Payments` tuân thủ `SolutionStructureTests.cs`.
   - Tạo `IVirtualFitStore` + `VirtualFitStore.*.cs` (xử lý giữ/trừ/hoàn tồn kho trong transaction + xuất `VfitBill/VfitBillDetail` + đối soát MoMo/VietQR) + Handlers/Validators + `VirtualFit*Api.cs` + `VirtualFitFoundationSeed.cs`.
3. **Bước 3 — Tích hợp Portal, Tenant & Khởi tạo `FE_VirtualFit/`**:
   - Cập nhật `FE_Portal/src/applications.js`, `FE_Tenant/src/applications.js`, `scripts/verify-frontend-architecture.mjs`.
   - Khởi tạo `FE_VirtualFit/` (`port 5178`), copy bộ ảnh đã tải từ `PromtAI/.gemini/results/assets/virtualfit/` sang `FE_VirtualFit/public/assets/virtualfit/`.
4. **Bước 4 — Build Frontend Storefront (`Spatial Try-On Arc` + `Shop` + `Checkout MoMo/Bank` + `Order Tracking & Bill Detail`)**:
   - Dựng trọn vẹn màn Try-On Hero 1:1 theo prompt (`.room`, `.ghost` `FIT`, `.tabs.glass`, `.rail.glass`, 3D `.arc`, 950ms `.scan` reveal, `.buy.glass` gắn tồn kho thật, `.cur` 58px) + nối liền mạch sang `/shop`, `/products/:slug`, `/cart`, `/checkout`, `/orders/track`, `/bills/:billNumber`.
5. **Bước 5 — Build Frontend Admin (`Catalog + SKU`, `Inventory + Nhập hàng`, `Orders + Giao hàng`, `Bills + BillDetail`, `Payments MoMo/VietQR`)**.
6. **Bước 6 — Viết Test & Chạy Kiểm Chứng Toàn Bộ Repo**:

```powershell
# 1. Backend Build, Architecture Tests, Unit Tests
cd c:\Source\TemplateLandingPage\BE
dotnet build OnePortal.sln
dotnet test test\Architecture.Tests\OnePortal.Architecture.Tests.csproj
dotnet test test\UnitTests\OnePortal.UnitTests.csproj

# 2. Kiểm tra kiến trúc ranh giới FE toàn monorepo
cd c:\Source\TemplateLandingPage
node scripts\verify-frontend-architecture.mjs

# 3. Build & Unit Test FE_VirtualFit (cùng FE_Tenant / FE_Portal)
cd c:\Source\TemplateLandingPage\FE_VirtualFit
npm test
npm run build
```
