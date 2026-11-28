# Báo cáo Review Toàn diện Hệ thống OnePortal (BE & 9 FE Apps)

> **Ngày đánh giá**: 2026-11-28  
> **Phạm vi**: Toàn bộ Backend (`BE/src/{Domain,Contract,Application,Persistence,Infrastructure,Presentation,API,Gateway}`, `BE/test/*`), shared package (`packages/uiverse-ui`), cấu hình triển khai (`Dockerfile*`, `render*.yaml`, `*/vercel.json`, `*/vite.config.js`) và toàn bộ 9 ứng dụng Frontend (`FE_Portal`, `FE_Tenant`, `FE_TemplateLandingPage`, `FE_Quoting`, `FE_PhotoPrint`, `FE_VirtualFit`, `FE_Restaurant`, `FE_Travel`, `FE_Hrm`).  
> **Phương pháp**: Đối chiếu trực tiếp từng endpoint BE, handler, validator, entity, repository/seed, migration, client API FE, page/component UI, và chạy kiểm tra build/test tự động.

---

## 1. Tổng quan Kiến trúc & Kết quả Kiểm thử Hiện trạng

Hệ thống OnePortal đang vận hành theo mô hình **Modular Monolith + YARP Gateway + Multi-Frontend**:
- **Backend**: 1 `OnePortal.Gateway` (YARP, JWT RS256 edge validation, rate limiting) + 1 `OnePortal.API` phục vụ 7 ứng dụng nghiệp vụ (`landing`, `quoting`, `photoprint`, `virtualfit`, `restaurant`, `hrm`, `travel`) và khối nền tảng (`auth`, `platform`, `portal`, `members`) trên PostgreSQL dùng chung với `ApplicationDbContext` cô lập theo `(TenantId, AppKey)`.
- **Frontend**: 9 project React 19 + Vite 6 độc lập (`FE_Portal` làm shell, `FE_Tenant` cho `PlatformAdmin`, và 7 app nghiệp vụ).

### 1.1 Bảng tổng hợp hiện trạng 9 Frontend & Backend module

| App / Module | Port | Unit/Component Tests (FE) | Production Build | UI Kit chính | Đánh giá BE–FE & Độ hoàn thiện |
| --- | :---: | --- | :---: | --- | --- |
| **FE_Portal** | `5176` | 3 pass (`node --test`) | `vite build` OK | `@oneportal/uiverse-ui` (tối thiểu) | Shell cơ bản chạy được, nhưng chặn popup `FE_Tenant`, đẩy route non-`/admin` ra ngoài, chưa có login/danh sách workspace. |
| **FE_Tenant** (`Platform`) | `5175` | 14 pass (1 file Vitest) + E2E | `vite build` OK | `@oneportal/uiverse-ui` (8 files) | Quản lý tenant/app/member tốt, nhưng thiếu hoàn toàn UI quản lý Global Users (`UserApi` đã có ở BE), thiếu Platform KPI, Audit log. |
| **FE_TemplateLandingPage** (`landing`) | `5173` | 179 pass (23 files Vitest) | `vite build` OK (chunk 1.73 MB) | Tailwind + `UiverseButton` | Editor phong phú nhưng thiếu upload ảnh, thiếu UI xem/xuất RSVP & duyệt Guestbook, Admin ẩn mất item tắt `isActive`, `Products` bị cô lập. |
| **FE_Quoting** (`quoting`) | `5174` | 238 pass (25 files Vitest) + E2E | `vite build` OK (chunk 1.05 MB) | `@astryxdesign/core` + `UiverseButton` | Nghiệp vụ báo giá/PDF khá trưởng thành, nhưng thiếu phân quyền owner/Admin trên Quotation/Customer, summary cộng cả đơn Hủy/Từ chối, PDF/Template còn thiếu phần tùy biến. |
| **FE_PhotoPrint** (`photoprint`) | `5177` | 13 pass (2 files Vitest) | `vite build` OK (chunk 530 kB) | `@oneportal/uiverse-ui` (28 files) | Studio 3D & DPI check tốt, nhưng URL upload thiếu `/t/{tenantKey}`, không có dọn rác upload, thiếu state-machine đơn hàng, chưa có hoàn tiền/chốt thanh toán Tiền mặt/Cọc. |
| **FE_VirtualFit** (`virtualfit`) | `5178` | 5 pass (1 file Vitest) | `vite build` OK | CSS thuần + `UiverseLoader` | Tồn kho/advisory lock chặt chẽ, nhưng "Try-On" chỉ là sprite sheet tĩnh 5 áo mẫu; hủy đơn không hủy hóa đơn đã xuất; thiếu xóa ảnh SP; thiếu giữ chỗ hết hạn. |
| **FE_Restaurant** (`restaurant`) | `5180` | 2 pass (`node --test`) | `vite build` OK | CSS thuần + `Fields` | Kho/công thức/đặt bàn chặt chẽ, nhưng POS chỉ là ghi nhận bán 1 lần (chưa có order mở bàn/thanh toán/in hóa đơn), **thiếu PostgreSQL RLS**, thiếu tìm kiếm đặt bàn. |
| **FE_Travel** (`travel`) | `5179` | 3 pass (`node --test`) | `vite build` OK | CSS thuần | Có tích hợp MoMo/payOS thật + khóa giữ chỗ, nhưng **thiếu port `5179` trong CORS**, kẹt provider khi tạo link thanh toán lỗi, không auto-seed `krung-travel`, admin bookings chỉ đọc. |
| **FE_Hrm** (`hrm`) | `5181` | 7 pass (2 files Vitest) | `vite build` OK | CSS thuần + `Primitives` | Phạm vi nghiệp vụ lớn nhất (88 endpoints), nhưng chấm công bỏ qua nhân viên chưa xếp ca, tính lương bỏ qua trạng thái BHXH, không sửa/xóa được người phụ thuộc, không chấm dứt/gia hạn HĐ đang hiệu lực. |

### 1.2 Kết quả kiểm tra tự động trong phiên review
- `node scripts/verify-frontend-architecture.mjs`: **PASS** (đủ 9 FE).
- `dotnet test BE/test/Architecture.Tests/OnePortal.Architecture.Tests.csproj --no-restore`: **20/20 PASS**.
- `dotnet test BE/test/UnitTests/OnePortal.UnitTests.csproj --no-restore`: **634/634 PASS**.
- `dotnet build BE/OnePortal.sln --no-restore`: build thành công `Domain`, `Contract`, `Application`, `Infrastructure`, `Persistence`, `Presentation`, `API`, `UnitTests`, `Architecture.Tests`; riêng `OnePortal.Gateway.dll` không ghi đè được do đang bị khóa bởi tiến trình `.NET Host` (PID 7380) đang chạy cục bộ.
- `npm test` trên 9 Frontend: **100% PASS** (`FE_TemplateLandingPage`: 179, `FE_Quoting`: 238, `FE_Tenant`: 14, `FE_Portal`: 3, `FE_PhotoPrint`: 13, `FE_VirtualFit`: 5, `FE_Travel`: 3, `FE_Restaurant`: 2, `FE_Hrm`: 7).
- `npm run build` trên 9 Frontend: **9/9 PASS** (`EXIT=0`).
- *Lưu ý phạm vi chưa chạy*: `BE/test/IntegrationTests` (yêu cầu biến môi trường PostgreSQL test riêng) và Playwright E2E (`FE_Tenant/e2e`, `FE_Quoting/e2e`).

---

## 2. Các Vấn đề Xuyên suốt Toàn Nền tảng (Platform, Auth, Gateway, Deploy)

### 2.1 Lỗi & Lỗ hổng Nghiêm trọng (Critical Bugs / Security / Config)
1. **Role bị lệch ngay sau đăng nhập (`LoginCommandHandler.cs:43`)**:
   - `LoginCommandHandler` luôn trả `new UserResponse(..., "User", ...)` bất kể vai trò trong workspace.
   - `FE_TemplateLandingPage/src/contexts/AuthContext.jsx:123-135` và `FE_Quoting/src/contexts/AuthContext.jsx:90-102` không gọi `/auth/me` hoặc `/context` sau `login()`, đồng thời `WorkspaceGate` chỉ bật trên `/admin*` (`FE_TemplateLandingPage/src/App.jsx:39`, `FE_Quoting/src/main.jsx:20`). Hậu quả: Admin đăng nhập xong vẫn bị coi là `"User"`, không tự chuyển hướng sang `/admin` (`LoginPage.jsx:28`), menu quản trị bị ẩn cho tới khi F5 hoặc vào thẳng `/admin`.
2. **Tạo lại / đăng ký lại email đã xóa mềm gây crash 500 (`UserRepository.cs:28-31`)**:
   - `UserConfiguration.cs:20-21, 52` đặt unique index trên `Email` không có filter `!IsDeleted` dù có global query filter `!u.IsDeleted`.
   - `UserRepository.ExistsByEmailAsync` không dùng `.IgnoreQueryFilters()`, khiến `RegisterCommandHandler` và `CreateUserCommandHandler` vượt qua kiểm tra rồi nổ `DbUpdateException` (`23505`). Lỗi tương tự tại `TenantStore.Memberships.cs:60` (`SetWorkspaceMembershipAsync`).
3. **Rò rỉ số liệu xuyên tenant tại `AdminOverviewRepository.cs:12`**:
   - `AdminOverviewApi` dành cho Admin cấp tenant (`Landing`), nhưng `AdminOverviewRepository.GetCountsAsync` chạy `dbContext.Users.CountAsync(u => !u.IsDeleted)` trên bảng `Users` toàn cục -> Admin của một công ty thấy tổng số user toàn nền tảng. Đồng thời `AdminOverviewApi.cs:19` không kiểm tra `result.IsFailure`.
4. **`TenantApi.Respond<T>` nuốt lỗi chi tiết của FluentValidation (`TenantApi.cs:76-78`)**:
   - Khác với `AuthApi.cs:63-70` và `UserApi.cs:86-93`, `TenantApi.Respond<T>` không xử lý `IValidationResult`, khiến client không nhận được mảng `errors[]` theo từng trường khi validate thất bại.
5. **Thiếu `http://localhost:5179` (`FE_Travel`) trong toàn bộ CORS backend & giới hạn 5 slot ở `render*.yaml`**:
   - `FE_Travel/vite.config.js:8` chạy cổng `5179`, nhưng cổng này bị bỏ sót ở **cả** `BE/src/API/Program.cs:94` (cũng thiếu `5175`), `BE/src/API/appsettings.json:20-30`, `BE/src/Gateway/Program.cs:27`, `BE/src/API/appsettings.Development.json:14-21` và `BE/src/Gateway/appsettings.Development.json:7`.
   - `render.yaml:52-60` và `render-free.yaml:36-44` chỉ khai báo `Cors__AllowedOrigins__0..4` (5 origin) cho hệ thống có **9 FE** độc lập.
6. **`render.yaml` thiếu cấu hình cluster cho `virtualfit` và thiếu env bucket**:
   - `BE/src/Gateway/appsettings.json:140-146` đặt tên destination của `virtualfit` là `monolith` (khác với `backend` ở 4 app khác) và thiếu `ActivityTimeout`. `render.yaml:44-50` không khai báo `ReverseProxy__Clusters__virtualfit__Destinations__monolith__Address`, khiến `virtualfit` trên môi trường 2-service Render vẫn trỏ về `127.0.0.1:54611`. `render.yaml` cũng thiếu `Supabase__Bucket` và `Quoting__Images__Bucket` so với `render-free.yaml`.
7. **CSP `frame-ancestors` thiếu hoặc hardcode cứng trên Vercel**:
   - `FE_TemplateLandingPage/vercel.json` và `FE_Quoting/vercel.json` **không có** header `Content-Security-Policy: frame-ancestors` -> nguy cơ clickjacking cho trang đăng nhập/quản trị.
   - 6 app còn lại (`FE_Tenant`, `FE_PhotoPrint`, `FE_VirtualFit`, `FE_Travel`, `FE_Restaurant`, `FE_Hrm`) đều hardcode cứng `frame-ancestors https://oneportal-workspace.vercel.app`, sẽ vỡ iframe nếu đổi domain Portal hoặc chạy preview URL.
8. **Thiếu `UseForwardedHeaders()` cho Rate Limiter**:
   - `Gateway/Program.cs:32-46` và `API/Program.cs:137-163` chia bucket rate-limit theo `RemoteIpAddress`, nhưng không cấu hình `UseForwardedHeaders()` -> đứng sau reverse proxy/Render/Gateway, mọi user ẩn danh bị gộp chung một bucket IP.
9. **Thiếu RLS ở schema `restaurant` & thiếu kiểm thử biên module**:
   - Migration `20261128091537_AddTravelModuleSchema.cs:481-491` và `20261128123417_AddHrmModuleSchema.cs:1336-1362` bật `REVOKE ALL ON SCHEMA ... FROM PUBLIC` và `ENABLE ROW LEVEL SECURITY`, nhưng `20261128092450_AddRestaurantModuleSchema.cs` **không có RLS**.
   - `TenantArchitectureTests.cs:69-117` chưa có rule chặn phụ thuộc chéo cho module `Restaurant` và `Travel`.

### 2.2 Chức năng nền tảng còn thiếu (BE & FE)
- **Vòng đời tài khoản & Auth (`AuthApi.cs:14-54`)**:
  - Thiếu hoàn toàn: **Quên mật khẩu / Đặt lại mật khẩu**, **Đổi mật khẩu tự phục vụ**, **Cập nhật hồ sơ & Avatar** (`User.AvatarUrl` có trong DB nhưng không có endpoint sửa), **Xác thực email** khi tự đăng ký, **Refresh Token / Thu hồi token (logout server-side / security stamp)** — hiện token sống 24h (`ExpirationMinutes: 1440`) và đổi mật khẩu/logout không vô hiệu hóa JWT cũ.
  - `User.Provider` (`User.cs:12`) khai báo `"Local"`, `"Google"`, `"Facebook"` nhưng chưa có bất kỳ endpoint OAuth nào.
- **Tài khoản & Nền tảng (`FE_Tenant` + `FE_Portal`)**:
  - Không có UI quản lý Global Users trong `FE_Tenant` (dù `UserApi.cs` đã có đủ `GET/POST/PUT/DELETE /api/v1/platform/users`, và `tenantApi.js:46` có hàm `createUser` bị bỏ không).
  - Thiếu **Platform Dashboard KPI**, **Audit Log** (ai tạo/xóa tenant, bật/tắt app, đổi quyền, reset mật khẩu), **Gói cước / Quota** (giới hạn user/dung lượng/app).
  - `FE_Portal` chưa có đăng nhập & danh sách "Workspace của tôi" (`/api/v1/auth/contexts`) mà bắt nhập tay `tenantKey`; chưa có SSO xuyên subdomain/origin.

---

## 3. Đánh giá Chi tiết Từng Ứng dụng (BE & FE)

### 3.1 Portal & Quản trị Nền tảng (`FE_Portal`, `FE_Tenant`, `packages/uiverse-ui`)
1. **Lỗi & Đứt gãy**:
   - **Portal chặn popup của `FE_Tenant`**: `FE_Portal/src/App.jsx:84` không truyền `onRouteChange` cho `PlatformApp`, làm `ApplicationFrame.jsx:38-40` gán `sandbox="allow-scripts allow-forms allow-same-origin"` thiếu `allow-popups` -> nút `"Mở quản trị"` (`target="_blank"` trong `FE_Tenant/src/components/AppStore.jsx:46`) bị trình duyệt chặn khi mở `/platform` trong Portal.
   - **Portal đẩy route non-`/admin` ra ngoài**: `FE_Portal/src/routes/portal-routes.js:7-9` và `Workspace.jsx:44-48` chuyển hướng `window.location.replace` cho mọi URL không bắt đầu bằng `/admin`, khiến deep link tới `/hrm/me`, `/quoting/quotations` hay `/landing/customize/...` bị văng khỏi Portal.
   - **`/api/v1/context` thiếu `tenantName` (`TenantApi.cs:27`)**: Làm `FE_Hrm/src/components/Shell.jsx:60,78` hiển thị fallback `tenantKey` thay vì tên công ty.
   - **Lỗi mất nguyên nhân khởi tạo (`TenantApplication.cs:30`, `DatabaseInitializer.cs:132`)**: `MarkFailed()` ghi đè lỗi cứng `"Workspace initialization failed..."`, xóa mất exception gốc khiến PlatformAdmin khó chẩn đoán khi seed lỗi.
2. **Chức năng làm chưa tới**:
   - `FE_Portal` reload toàn bộ iframe khi bấm Back/Forward trình duyệt (`Workspace.jsx:87` dùng `key={selectedApp.key:src}`); `FE_Tenant` không phát event `oneportal:navigation` nên URL `/platform` không đồng bộ khi chuyển tab.
   - `FE_Tenant`: `CommandRail.jsx` và `PortalHeader.jsx` lặp cùng 5 mục điều hướng; tab `Tổng quan` (`overview`) và `Công ty` (`tenants`) gần như trùng lặp (`App.jsx:362`); nút Thử lại seed (`ApplicationSettings.jsx:78-84`) bị khóa nếu app đang tắt; `GetUsersQueryHandler.cs:21-28` trả `User.Role` cũ mà **bỏ quên `IsPlatformAdmin`**.
   - **Mức độ đồng bộ `@oneportal/uiverse-ui` không đều**: Chỉ `FE_PhotoPrint` (28 files) và `FE_Tenant` (8 files) dùng thực chất; `FE_Travel`, `FE_Restaurant`, `FE_Hrm` không cài package này; `FE_TemplateLandingPage`, `FE_Quoting`, `FE_VirtualFit` chỉ import tượng trưng 1 component.
   - **Thiếu UI quản trị thành viên đồng nhất**: Chỉ `FE_Quoting`, `FE_PhotoPrint` và `FE_TemplateLandingPage` (hạn chế: không tạo user mới, không đổi role user có sẵn) có UI `/members`; 4 app còn lại (`FE_VirtualFit`, `FE_Restaurant`, `FE_Travel`, `FE_Hrm`) không có quản lý thành viên ngay trong app, và `/api/v1/members` của BE cũng thiếu `DELETE`.
3. **Đề xuất phát triển thêm & Test**:
   - Bổ sung màn hình **Global Users**, **Audit Logs** và **Platform Overview** cho `FE_Tenant`.
   - Thêm màn hình chọn workspace sau đăng nhập cho `FE_Portal`.
   - Bổ sung unit test cho `AuthApi`/`UserApi` handlers, `FE_Portal` (`Workspace`, `ApplicationFrame` postMessage/sandbox), `FE_Tenant` (`MemberActionDialog`), và E2E luồng mở app từ `FE_Portal`.

---

### 3.2 Landing Page (`FE_TemplateLandingPage` + BE `Categories`, `Templates`, `Customizations`, `Products`, `Interactions`, `NavigationMenus`, `Admin`)
1. **Đối chiếu BE–FE**:
   - `GET /api/v1/rsvp/{customizationId}` (`InteractionApi.cs:29-50`) đã wrap ở `interactionApi.js:16-25` nhưng **chưa có màn hình FE nào gọi**.
   - `POST /api/v1/members` (`TenantApi.cs:69-70`) không được `FE_TemplateLandingPage` dùng (chỉ dùng `GET`/`PUT`).
   - `AdminDashboardPage.jsx:22` truyền `{ page: 1, pageSize: 5 }` cho `getTemplates` và `CustomizerPage.jsx:774` truyền `{ page: 1, pageSize: 100 }` cho `getCategories`, nhưng BE `TemplateApi.cs` & `CategoryApi.cs` chưa hỗ trợ phân trang.
   - `CustomizerPage.jsx:782` lấy thumbnail cộng đồng từ `configRef.current?.hero?.imageUrl` (field chết; code thực dùng `hero.coverImageUrl`).
2. **Lỗi & Điểm làm chưa tới**:
   - **Admin không thấy dữ liệu đã tắt (`IsActive = false`)**: Cả 4 trang `AdminTemplatesPage.jsx:53`, `AdminCategoriesPage.jsx:41`, `AdminMenusPage.jsx:42`, `ProductsPage.jsx` -> `useProducts.js:13` đều gọi API thiếu cờ `isActiveOnly=false` / `includeInactive=true`. Hễ tắt một template/danh mục/menu/sản phẩm là biến mất vĩnh viễn khỏi trang Admin, không bật lại được!
   - **Trùng slug sau xóa mềm nổ 500**: `CategoryConfiguration.cs:24-25` & `TemplateConfiguration.cs:24-25` đặt unique index trên `Slug` không lọc `!IsDeleted`, trong khi `ExistsBySlugAsync` không dùng `.IgnoreQueryFilters()`.
   - **Lỗi `extractPersonsList` (`animationConstants.js:132-167`)**: Tự bịa `person1` mặc định cho các template không phải thiệp cưới/tiệc (như SaaS/AI Summit), làm lộ tab `Nhân vật (Dynamic)` và render thừa `PersonsSection`.
   - **Thiếu điều khiển trong `CustomizerSidebar.jsx`**: Không thể thêm/xóa item ở `servicesGrid` (`1958-2001`) và `featureCardsGrid` (`2028-2051`); không chỉnh sửa được `treatmentProcess`, `metrics`, `booking.{enabled,title,description,ctaText}`, `pricing[].perks`, `sectionOrder`, `hero.{videoUrl,editorialLabel,imageCaption}`; icon mạng xã hội ở `SpeakersSection.jsx:101-111` chỉ là `<span>` tĩnh không gắn link.
   - **`htmlExporter.js` lỗi scope tenant & phụ thuộc CDN**: `resolveResponseUrl` (`lines 55-58`) chỉ khớp `/p/{slug}/v/{v}`, từ chối URL có `/t/{tenantKey}/p/...`; HTML xuất ra phụ thuộc `cdn.tailwindcss.com` và không giữ được tính năng gửi RSVP/Guestbook.
   - **Admin UI thiếu ổn định**: `AdminLayout.jsx:27,89-92` ẩn sidebar trên mobile mà không có nút menu thay thế; `AdminSitesPage.jsx:27,90` chỉ tải 20 thành viên trang 1 cho dropdown chọn chủ sở hữu; `AdminTemplatesPage`/`AdminCategoriesPage`/`AdminMenusPage` nuốt lỗi tải bằng `console.error` thay vì hiện nút thử lại; `Navbar.jsx:99-120` fallback về menu đám cưới cứng nếu lỗi mạng.
   - **File test lạc chỗ**: `FE_TemplateLandingPage/test/quotingCalculationAndStorage.test.js` đang test code của `FE_Quoting`.
3. **Chức năng còn thiếu & Phát triển thêm**:
   - **Upload media thật**: Toàn bộ ảnh và nhạc nền đều phải dán URL ngoài, chưa có upload lên Storage.
   - **Quản trị RSVP & Guestbook**: Chưa có trang xem danh sách RSVP, lọc/tìm kiếm, xuất CSV/Excel, hay sửa/xóa/duyệt lời chúc Guestbook.
   - **Xử lý module `Products` bị cô lập**: `ProductsPage.jsx` định dạng tiền USD (`$`), không nằm trong menu `AdminLayout`, không gắn với template hay thanh toán nào — cần xác định giữ lại để bán gói/sản phẩm đính kèm hay tách/gỡ bỏ.
   - **SEO, Domain riêng, Analytics & Nhân bản Template**: Chưa có meta OpenGraph/description, gắn custom domain, thống kê lượt xem/RSVP, import JSON cấu hình hoặc nhân bản template ở Admin.
   - **Test gaps**: Chưa có unit test cho toàn bộ khối trang Admin (`AdminDashboard`, `AdminTemplates`, `AdminCategories`, `AdminMenus`, `AdminSites`), `ProductsPage`, `PublicLandingPage`, `LivePreviewPage`.

---

### 3.3 Quoting (`FE_Quoting` + BE `Quoting/*`)
1. **Đối chiếu BE–FE**:
   - `PUT /api/v1/quoting/templates/{id}` (`QuotationTemplateApi.cs:83-89`) không được gọi ở FE -> Admin **không thể sửa tên, mô tả hoặc bật/tắt trạng thái mẫu báo giá**, và `UpdateQuotationTemplateCommand` chưa có FluentValidation validator. BE cũng thiếu `DELETE /templates/{id}`.
   - `GET /templates/{id}/versions/{version?}` không được dùng trong FE.
2. **Lỗi & Điểm làm chưa tới**:
   - **Lỗ hổng phân quyền BE trên Báo giá & Khách hàng (`QuotationApi.cs:18-99`, `QuotingCustomerApi.cs:15-71`)**: Chỉ dùng `.RequireAuthorization()` mà **không có `AdminOnly` hay kiểm tra `CreatedByUserId`**. Bất kỳ user thường nào trong workspace đều có thể sửa, duyệt (`Approved`), hoặc xóa mềm báo giá và khách hàng của người khác.
   - **Dashboard tính cả đơn Đã hủy / Từ chối vào doanh thu (`QuotationSummaryService.cs:22,29`)**: Cộng `TotalAmount` trên mọi báo giá không phân biệt trạng thái; `DashboardPage.jsx:208-212` tự sort lại top 5 theo `IssueDate` lệch với tiêu đề `"mới nhất được cập nhật"`; ẩn mất `RejectedCount` và `CancelledCount`.
   - **State machine báo giá lỏng lẻo & thiếu nút Hủy**: BE (`ChangeQuotationStatusCommandHandler.cs`) cho nhảy từ `Approved` về `Draft` hoặc `Rejected` sang `Approved`; FE (`QuotationDetailPage.jsx:125,363-386`) thiếu hẳn nút chuyển sang `Cancelled` và hardcode lý do chuyển trạng thái; bảng `QuotationListPage.jsx:174-184` không dịch `"Rejected"` / `"Cancelled"` sang tiếng Việt.
   - **`TemplateListPage.jsx` làm chưa tới nghiêm trọng**: Tab `"Lịch sử phiên bản mẫu"` (`lines 402-420`) truyền nhầm `data={templates}` thay vì `selectedTemplate.versions` nên không xem/khôi phục được phiên bản cũ; form sửa mẫu thiếu hoàn toàn trình chỉnh sửa `columnsConfigJson`, `signatureConfigJson`, `customCss`, logo công ty, nhiều tài khoản ngân hàng.
   - **PDF & HTML Export chưa khớp thiết kế mẫu**: `QuotationExportColumns.cs:8-20` bỏ qua `ColumnsConfigJson` và không in `ProductCode` hay `Notes`; `QuotationPdfRenderer.cs:225-240` bỏ qua `CustomCss`, thiếu chữ ký bên khách hàng và logo; `QuotationHtmlExportService.cs:242,334-340` luôn in khung ngân hàng kể cả khi trống và lọc `CustomCss` sơ sài (chỉ xóa `<`/`>`).
   - **UX trang tạo/chi tiết báo giá**:
     - `CreateQuotationPage.jsx` không cho thêm dòng tự do (`productId = null`), không cho sửa mô tả/ghi chú từng dòng, khi sửa Draft không tải sản phẩm ngừng bán (`includeInactive`) và khóa không cho đổi mẫu.
     - `QuotationDetailPage.jsx`: đổi VAT preview gọi API liên tục từng phím không debounce; lỗi preview khóa luôn nút tải các file PDF/HTML đã xuất từ trước (`line 322`).
     - `ProductCatalogPage.jsx:170-206`: nếu upload ảnh thành công mà lưu sản phẩm lỗi, file ảnh bị mồ côi trên storage.
     - `CustomerListPage.jsx` & `ProductCatalogPage.jsx` tải toàn bộ bảng về FE tự phân trang (sẽ chậm khi dữ liệu lớn); khách hàng bị hardcode `isActive: true` không cho khóa/mở lại.
     - Vẫn còn text thương hiệu cứng `"CHUỖI ĂN VẶT"` ở nhiều file BE/FE (`QuotationTemplateContent.cs:20`, `QuotingSeeder.cs:123`, `LoginPage.jsx`, `ContactPage.jsx`, `AppLoading.jsx`).
3. **Chức năng còn thiếu & Test**:
   - Thiếu: **Nhân bản báo giá (Duplicate)**, **Tạo phiên bản chỉnh sửa (Revision)** sau khi đã gửi/bị từ chối, **Tự động cảnh báo hết hạn (`ValidUntil < now`)**, **Gửi email báo giá** & **Link chia sẻ công khai cho khách xem/xác nhận online**, **Import/Export Excel/CSV** khách hàng & sản phẩm, **Trang theo dõi ticket hỗ trợ của người dùng** (ngoài Kanban Admin), và xóa thành viên trong `WorkspaceMembers.jsx`.
   - Test gaps: Thiếu unit test cho `ProductGroupPage.jsx` và thiếu integration test kiểm tra phân quyền chéo user trên `QuotationApi`/`QuotingCustomerApi` và lọc trạng thái của `QuotationSummaryService`.

---

### 3.4 Photo Print (`FE_PhotoPrint` + BE `PhotoPrint/*`)
1. **Đối chiếu BE–FE**:
   - **Lỗi URL upload theo tenant (`UploadPhotoCommandHandler.cs:33`)**: Trả về `"/api/v1/photoprint/uploads/" + name` **thiếu `/t/{tenantKey}`**. Truy cập trực tiếp sẽ rơi vào `photoprint-default` (`TenantRoutingMiddleware.cs:47`), và khi lưu URL tương đối `/t/{key}/api/...` vào sản phẩm/mẫu 3D rồi load ở FE cross-origin Vercel, `photoAssetUrl` (`photoUploadApi.js:8-11`) không nối `VITE_API_BASE_URL`.
   - **Lỗi phân trang danh sách thành viên (`AdminWorkspacePage.jsx:51,53`)**: Kiểm tra `rows.length === 100` trong khi BE `GetTenantMembersQuery` cố định `PageSize = 20` -> thành viên từ thứ 21 trở đi không bao giờ xem được.
   - `PhotoContactInput` có `FbCustomerChatEnabled` & `FbAppId` nhưng không có UI chỉnh ở `AdminContactSettingsPage.jsx`; `PhotoCategoryInput` có `SortOrder` & `IconName` nhưng không sửa được ở `AdminCatalogPage.jsx`; `PhotoProductInput` có `MaxPhotosPerBatch` không sửa được ở FE; `SaveDemoAsync` chỉ trả `{ id }` thay vì DTO đầy đủ; `OrderView` có `deliveryMethod` & `paymentMethod` nhưng modal chi tiết đơn Admin không hiển thị.
2. **Lỗi & Điểm làm chưa tới**:
   - **Rủi ro cạn dung lượng & bảo mật file upload**: `POST /uploads/photos` mở `AllowAnonymous` (tối đa 15 MB/file, 180 req/phút) nhưng **`IPhotoFileStorage` không có `DeleteAsync` và không có cơ chế dọn file mồ côi** (ảnh bỏ giỏ hàng, hủy gửi hỗ trợ, thay ảnh mẫu bị giữ vĩnh viễn). `GET /uploads/{fileName}` cũng `AllowAnonymous`, không có thumbnail (render nguyên file 15 MB trong giỏ hàng/admin), và tải file gốc trả tên UUID thay vì `OriginalFileName`.
   - **Trạng thái đơn hàng & Thanh toán bị hở**:
     - `SetOrderStatusAsync` (`PhotoPrintStore.Orders.cs:106-118`) **không kiểm tra state machine** -> Admin có thể chuyển ngược `Completed -> Pending` hoặc `Cancelled -> Printing`.
     - **Đơn `Cash` (Tiền mặt) và `Deposit` (Đặt cọc) không bao giờ chuyển thành `Paid` được** vì `SetOrderStatusAsync` không cập nhật `PaymentStatus`, còn `VerifyPhotoPaymentCommand` chỉ xử lý giao dịch `VietQr`.
     - `FE_PhotoPrint/src/utils/vietQr.js:8` có trạng thái `Refunded`, nhưng BE không có luồng hoàn tiền hay tự xử lý khi hủy đơn đã thanh toán.
     - `CreateOrderAsync` không kiểm tra `VietQrEnabled` trong cấu hình cửa hàng; `SaveContactConfigAsync` nhận cả số tài khoản `"0000000000"`; `ConfirmVietQrPayment` nếu gửi song song có thể văng 409 thay vì trả receipt idempotent; `VerifyPhotoPaymentInput` thiếu trường mã giao dịch ngân hàng (`ProviderTransId`).
   - **Tính giá & Studio 3D**:
     - Tùy chọn `photobook_open` (`pageCount`, `coverType`) được lưu vào DB nhưng **tính giá = 0đ tác động** ở cả FE và BE.
     - `DemoStudioPage.jsx:138-139` lưu `widthCm`/`heightCm` dạng string vào `PhotoDraftContext`, làm hỏng so sánh `===` khi chuyển sang `ServiceDetailPage.jsx`; `basePrice = 0` không bị chặn ở FE/BE.
     - `photoCanvas.js:68` đặt `crossOrigin = 'anonymous'` cho ảnh 3D, dễ hỏng texture nếu nguồn ảnh ngoài không cấp CORS; `demoCatalog.js`/`demoTransport.js` lệch nhiều quy tắc với BE thật.
     - BE tin tưởng `WidthPx`/`HeightPx` client gửi lên để tính DPI mà không đọc metadata kích thước ảnh thực tế từ file vừa upload.
3. **Chức năng còn thiếu & Test**:
   - Thiếu: **Khách hàng tự hủy đơn** (khi đang `Pending`), **Cổng thanh toán tự động/Webhook** (hiện đối soát VietQR 100% thủ công), **Chỉnh sửa nâng cao trong `PhotoCropModal`** (xoay ảnh, zoom, chặn ảnh quá mờ dưới ngưỡng DPI), **Xóa file rác định kỳ**, **Thống kê doanh thu/đơn hàng chi tiết trên `AdminDashboardPage`**.
   - Test gaps: BE chưa có unit test cho `PhotoPricingCalculator` & CRUD catalog/contact/demo; FE mới test 2 file (13 cases), chưa test `ServiceDetailPage`, `BatchPhotoUploader`, `PhotoCropModal`, `DemoStudioPage`, `CartPage`, `OrderTrackingPage`, `SupportPage` và hầu hết các trang Admin.

---

### 3.5 VirtualFit Store (`FE_VirtualFit` + BE `VirtualFit/*`)
1. **Đối chiếu BE–FE**:
   - BE–FE API nghiệp vụ khớp route/DTO, nhưng **`FE_VirtualFit` thiếu hoàn toàn UI/flow Đăng ký (`/register`), Chuyển workspace (`WorkspaceOptions`), Quản lý thành viên (`WorkspaceMembers`), và Cài đặt cho phép tự đăng ký**.
   - `format.js:21` khai báo trạng thái hóa đơn `Draft` (hiển thị trong bộ lọc `AdminBillsPage.jsx`) trong khi BE `VfitBill` chỉ có `Issued` và `Voided`.
   - `vietQr.js:8` cho nhập STK 1–19 số còn BE đòi 6–19 số; `AdminPaymentsPage.jsx:97-100` cho đổi `bankCode` nhưng không tự đồng bộ `bankName` dẫn tới hiển thị sai tên ngân hàng trên modal QR.
   - `CatalogEditors.jsx:74` không tự viết hoa `code` sản phẩm trong khi BE bắt buộc uppercase regex; form tạo mới sản phẩm (`row && ...` dòng 82) không cho tải ảnh ngay lúc tạo và không có UI quản lý bộ sưu tập nhiều ảnh (gallery).
2. **Lỗi & Điểm làm chưa tới**:
   - **Thử đồ "Virtual Try-On" thực chất chỉ là hiệu ứng ảnh tĩnh**: `ScanRevealModel.jsx` và `SpatialTryOnStage.jsx` dùng CSS `clipPath` quét qua 2 sprite sheet cứng (`model-sheet.webp` và `garment-sheet.webp`), chỉ hỗ trợ **5 mẫu áo seeded sẵn**. Sản phẩm mới do Admin tạo ra không thể lên mẫu thử đồ, khách không thể tải ảnh cá nhân hay nhập số đo để gợi ý size.
   - **Hủy đơn đã xác nhận không hủy Hóa đơn (`VirtualFitStore.Orders.cs:174-210`)**: Khi đơn `Confirmed` -> `Cancelled`, hóa đơn `Issued` trước đó vẫn còn hiệu lực và tra cứu được ở `/bills/track`! Ngoài ra `VatRate`, `VatAmount`, `DiscountAmount` của hóa đơn đều luôn bằng `0` và không có xuất PDF hóa đơn từ server (chỉ `window.print()`).
   - **Tồn kho bị giữ vĩnh viễn khi bỏ dở thanh toán**: Đơn `MoMo`/`BankVietQr` giữ `ReservedQty` ngay lúc checkout nhưng **không có TTL tự nhả tồn kho khi quá hạn**, và **không có API cho khách tự hủy đơn** khi còn `Pending`. Cũng không hỗ trợ hoàn trả hàng sau `Delivered`.
   - **Ảnh sản phẩm bị rò rỉ quota (`VirtualFitStore.Images.cs:13-26`)**: Mỗi sản phẩm giới hạn 24 ảnh `bytea` trong DB nhưng **không có endpoint liệt kê hoặc xóa ảnh** -> mỗi lần Admin thay thumbnail là mất 1 slot vĩnh viễn.
   - **Lỗi stale filter URL (`AdminControls.jsx:7`)**: `AdminOrdersPage`, `AdminPaymentsPage`, `AdminInventoryPage` chỉ đọc `useSearchParams()` 1 lần khi mount -> bấm từ KPI Dashboard rồi bấm menu sidebar không reset bộ lọc.
   - `CartContext.jsx` thiếu đồng bộ đa tab (`storage` event).
3. **Chức năng còn thiếu & Test**:
   - Thiếu: **Try-On thật** (tải ảnh người dùng + AI/canvas overlay hoặc 3D model, tư vấn size theo chiều cao/cân nặng), **Tích hợp cổng MoMo/VietQR webhook tự động** (hiện đối soát 100% tay), **Hết hạn đơn chưa trả tiền tự nhả giữ kho**, **Luồng Đổi/Trả & Hoàn tiền (`Refunded`)**, **Xuất PDF hóa đơn & vận đơn**, **Quản lý thành viên workspace trong app**.
   - Test gaps: BE chưa có unit test; thiếu integration test cho upload/limit 24 ảnh, điều chỉnh/hủy phiếu kho, hủy hóa đơn (`VoidBill`), MoMo confirm & từ chối thanh toán; FE chỉ có 5 test cơ bản, chưa test các trang Checkout, Tracking, Bill, Login và toàn bộ 6 trang Admin.

---

### 3.6 Restaurant (`FE_Restaurant` + BE `Restaurant/*`)
1. **Đối chiếu BE–FE & Auth**:
   - Đã có **100% parity 21/21 endpoints** (`RestaurantGuestApi`, `RestaurantCatalogApi`, `RestaurantReservationsApi`, `RestaurantStockApi`). Login và check role được nhúng trực tiếp trong `AdminLayout.jsx:19-74` (không tách `LoginPage.jsx`).
   - **Thiếu bảo mật/UX ở Admin Auth**: Không có tự động đăng xuất/xóa token khi gặp `401` (token hết hạn bị kẹt ở màn lỗi tới khi bấm Đăng xuất tay); không có UI quản lý thành viên `/members` hay chuyển workspace; tiêu đề `Bếp Than` bị hardcode trong `AdminLayout.jsx:33,62` và `RestaurantFoundationSeed.cs:19` (không dùng `tenantName`).
2. **Lỗi & Điểm làm chưa tới**:
   - **Thiếu PostgreSQL RLS (`20261128092450_AddRestaurantModuleSchema.cs`)**: Khác với `travel` và `hrm`, schema `restaurant` chưa chạy `REVOKE ALL FROM PUBLIC` và `ENABLE ROW LEVEL SECURITY`.
   - **Đặt bàn công khai không kiểm tra sức chứa thực tế của khung giờ (`RestaurantStore.Reservations.cs:99-100`)**: Chỉ kiểm tra xem nhà hàng có bàn đủ số ghế (`Seats >= Guests`) hay không, không kiểm tra bàn có còn trống vào giờ đó không -> khách vẫn gửi được yêu cầu `Pending` cho khung giờ đã kín bàn.
   - **Quản trị đặt bàn còn thiếu thao tác nghiệp vụ**: Không tìm kiếm theo tên/SĐT/mã `BN-...` (`GetReservationsQuery` chỉ lọc theo ngày & trạng thái); Admin không tạo được đặt bàn giúp khách vãng lai/gọi điện; không dời giờ/đổi số khách của đơn đặt; khách tra cứu không thể tự hủy/đổi giờ.
   - **POS / Bán hàng chưa phải luồng phục vụ nhà hàng hoàn chỉnh (`SalesPage.jsx`, `RestaurantStore.Stock.cs`)**: Trừ kho theo công thức (`RecipeLine`) và hoàn kho (`SaleReversal`) làm rất chuẩn, nhưng mới dừng ở mức **ghi sổ bán một lần**, chưa có: quản lý **order mở theo bàn (table tab)**, cập nhật thêm/bớt món, trạng thái bếp (KDS), gắn với `TableReservation`, phương thức thanh toán/tính tiền thừa, giảm giá/VAT, hay in hóa đơn tạm/thanh toán.
   - **Thiếu thông tin trong `DocumentHistory.jsx:35-61`**: Modal chi tiết phiếu không hiển thị `tableCode`, `reference` hay `total`; danh sách ở `SalesPage.jsx` lọc cứng `Sale` nên ẩn luôn các phiếu `SaleReversal`.
   - **Quản lý món/nguyên liệu**: Không có upload ảnh món ăn (chỉ nhập URL/path thủ công); `CatalogPage.jsx` không khóa ô `unit` khi sửa nguyên liệu đang dùng (submit mới bị BE báo lỗi); không có tìm kiếm/phân trang nguyên liệu hay thông tin nhà cung cấp/giá vốn nhập kho.
3. **Chức năng còn thiếu & Test**:
   - Thiếu: **Sơ đồ bàn trực quan theo trạng thái (Trống / Đã đặt / Đang phục vụ)**, **POS Order theo bàn & Thanh toán + In bill**, **Khách tự hủy/đổi giờ đặt bàn**, **Admin tạo đặt bàn walk-in**, **Upload ảnh món & ảnh không gian nhà hàng** (hiện ảnh hero `PublicPage.jsx:45,86` hardcode), **Giá vốn (COGS) & Báo cáo doanh thu/lãi gộp**.
   - Test gaps: FE mới có **2 unit test** cho model/path (chưa test component/API/E2E); BE integration test chưa phủ CRUD profile/danh mục/bàn/nguyên liệu và các chuyển trạng thái `Seated`/`Completed`/`NoShow`/`Rejected`/`Cancelled`.

---

### 3.7 Travel (`FE_Travel` + BE `Travel/*` + `TravelPaymentGateway`)
1. **Đối chiếu BE–FE & Auth**:
   - Parity **100%** các endpoints Travel. Login nhúng trong `Operations.jsx:19-92` (`StaffLogin`).
   - **Lỗi cấu hình & Auth**:
     - **Mất CORS cổng `5179`**: Như mục 2.1, gọi trực tiếp API/Gateway từ `localhost:5179` bị chặn CORS.
     - `FE_Travel/src/api/client.js:26-30` không đọc mảng `errors[]` từ FluentValidation -> lỗi validate form đăng nhập chỉ hiện `"Validation Error"` chung chung.
     - Không tự động xóa token khi `401`, không có quản lý thành viên `/members` trong app, hardcode nhãn `Krung Travel` ở `Operations.jsx:83`.
     - **Chưa tự tạo tenant mẫu `krung-travel`**: `FE_Travel` mặc định trỏ `krung-travel`, nhưng không có auto-create trong migration hay `SeedData` (`Program.cs`), khiến app báo 404 cho tới khi `PlatformAdmin` tự tạo tenant thủ công ở `FE_Tenant`.
2. **Lỗi & Điểm làm chưa tới**:
   - **Lỗi khóa cổng thanh toán khi gọi Gateway lỗi (`TravelStore.Payments.cs:18-41`, `Booking.jsx:123,129`)**: `StartPaymentAsync` lưu bản ghi `TravelPayment` (`Pending`, `CheckoutUrl = null`) ở transaction 1 *trước* khi gọi MoMo/payOS. Nếu cổng thanh toán lỗi (`503`), bản ghi `Pending` vẫn tồn tại và khóa cứng `Provider` đó -> khách không đổi được sang cổng khác và không bấm được `"Hủy giữ chỗ"`.
   - **Thanh toán payOS thiếu tiền bị treo ở `Pending` (`TravelStore.Payments.cs:85-92`)**: Nếu payOS gửi webhook với `ReceivedAmount < ExpectedAmount` khi đơn vẫn `Held`, không nhánh `if`/`else if` nào khớp -> giao dịch không chuyển sang `NeedsReview`.
   - **Chỉ nhận kết quả qua Webhook, thiếu chủ động truy vấn lại cổng thanh toán**: Nếu webhook từ MoMo/payOS bị trễ hoặc rớt mạng, FE chỉ poll `/bookings/track` mỗi 8s mà BE không có endpoint/job query trạng thái giao dịch từ MoMo/payOS.
   - **Lỗi phân trang lệch 1 ở `use-operations.js:12`**: BE `GetOperationsAsync` trả tối đa 30 dòng không có cờ `hasMore`, FE dùng `data.length === 30` để bật nút Trang sau -> chia hết cho 30 sẽ bấm sang trang trắng.
   - **Browse mặc định hiện cả tour hết chỗ (`TravelStore.Catalog.cs:26`)**: Khi không lọc ngày/số khách (`guests = 1`), BE bỏ qua `SearchableDepartures` -> trang chủ/Explore vẫn hiện tour đã hết chỗ hoặc quá hạn khởi hành.
   - **Hành vi Admin còn hạn chế**:
     - Tab `Bookings` trong `AdminQueue.jsx:25-31` hoàn toàn **chỉ đọc** (Admin không hủy hộ, xác nhận tay, đổi HDV cho booking, hay duyệt thủ công giao dịch `NeedsReview`).
     - Tab `Payments` ẩn nút thao tác với đơn `Paid`/`Refunded` (`AdminQueue.jsx:56`) nên không xem lại được mã đối chiếu/ghi chú.
     - `AdminCatalog.jsx`: không có tìm kiếm/lọc, không xóa được tour/HDV/chuyến, không sửa/đóng được chuyến quá khứ (`SaveDepartureAsync:103`), ô `datetime-local` phụ thuộc múi giờ trình duyệt, không nhắc bắt buộc chọn HDV khi mở chuyến ghép đoàn, ảnh tour chỉ nhập URL 1 ảnh duy nhất.
     - Không có trang cấu hình key MoMo/payOS trên UI (phải sửa config env BE `Travel:Merchants:<tenantKey>:*`).
     - `Credits.jsx:8-14` thiếu trạng thái loading khi tải `credits.json`.
3. **Chức năng còn thiếu & Test**:
   - Thiếu: **Khôi phục tra cứu booking/ticket qua Email/OTP** (hiện mất `sessionStorage` là mất token 64-hex bí mật), **Gửi email xác nhận vé & hóa đơn**, **Nhập danh sách thông tin từng hành khách**, **Giá theo độ tuổi (Người lớn/Trẻ em) & Mã giảm giá/Phụ thu**, **Quản lý hình ảnh tour nhiều ảnh & upload lên Storage**, **Job tự động dọn giữ chỗ hết hạn & đối soát thanh toán**.
   - Test gaps: FE mới có **3 unit test** cho helper (zero component/page/E2E test); BE integration test chưa test CRUD Tour/Guide/GuideBlock/Settings, `CancelBooking`, `ReviewPayment(Refunded)` và phân trang Operations.

---

### 3.8 HRM & Payroll (`FE_Hrm` + BE `Hrm/*`)
1. **Đối chiếu BE–FE & Liên kết Nhân viên (`UserId`)**:
   - Đã map đủ **88/88 endpoints** từ 9 API files sang `hrm-api.js`.
   - **Lỗi/hạn chế liên kết User–Employee (`HrmStore.Organization.cs:25-29, 154-165`, `EmployeesPages.jsx:25`)**:
     - Dropdown chọn tài khoản trả cả các user **đã gắn với nhân viên khác** -> chọn nhầm văng `409 Conflict`.
     - **Không thể gỡ liên kết (`Unlink`) hoặc chuyển tài khoản** cho nhân viên đã gắn `UserId` (kể cả nhân viên đã nghỉ việc `Terminated`), dù UI vẫn để `<select>` mở khóa.
     - **Không tạo được tài khoản đăng nhập mới ngay từ HRM** (kể cả khi tuyển ứng viên `HireCandidateAsync` -> nhân viên mới có `UserId = null`, phải sang `FE_Tenant` tạo user rồi quay lại gắn).
   - **Trải nghiệm `/me/*` không nhất quán khi user chưa liên kết `HrmEmployee`**: `/me/overview`, `/me/schedule`, `POST /me/punches`, `POST /me/requests` trả `404`; trong khi `/me/requests` (GET), `/me/timesheets`, `/me/payslips`, `/me/insurance`, `/me/appraisals` trả `200 OK []` -> nhân viên nhập xong cả đơn xin nghỉ bấm gửi mới báo lỗi `404`.
   - `SelfPayslipsPage` luôn tải list và mở modal từ dòng list, không dùng endpoint chi tiết `GET /me/payslips/{id}`.
   - `PayrollPage.jsx` thiếu nút **"Tính lại"** trực tiếp trên kỳ lương đang ở trạng thái `Calculated`.
2. **Lỗi & Điểm làm chưa tới theo từng phân hệ**:
   - **Tổ chức & Nhân sự**: Không có `DELETE` bất kỳ entity nào; **Người phụ thuộc (`HrmEmployeeDependent`) tạo xong không sửa/xóa được** (`HrmOrganizationApi` thiếu `PUT/DELETE`); `EmployeeEditor` đổi chi nhánh/phòng ban không reset `departmentId`/`positionId` cũ; các dropdown nhân viên cắt cứng `pageSize: 50` hoặc `100` (công ty >100 người bị mất lựa chọn); `EmployeeDetailPage` không hiện chức danh, quản lý, tài khoản liên kết; thiếu thông tin tài khoản ngân hàng nhân viên.
   - **Hợp đồng (`HrmContractsApi`, `ContractsPage.jsx`)**:
     - **Không thể chấm dứt sớm hoặc gia hạn hợp đồng `Active`**: `SaveContractAsync` (`HrmStore.Contracts.cs:52-53`) cấm sửa mọi HĐ không phải `Draft`, còn `Addendum` chỉ đổi lương/mô tả -> không đổi được `EffectiveTo` hay chuyển sang `Terminated`.
     - **Lỗi sinh HĐ từ Tuyển dụng**: `HireCandidateAsync` (`HrmStore.Recruitment.cs:121-123`) tạo HĐ `Probation` với `EffectiveTo = null` và `InsuranceSalary = 0`, trái ngược với rule của `SaveContractAsync` (bắt buộc `EffectiveTo` cho `Probation`).
     - Chưa có đính kèm file scan hợp đồng, xuất PDF từ server, hay mục `/me/contracts` cho nhân viên tự xem hợp đồng của mình.
   - **Chấm công & Ca làm (`HrmAttendanceApi`, `AttendancePage.jsx`, `HrmStore.Timesheets.cs`)**:
     - Import công (`AttendancePage.jsx:56-101`) chỉ nhận CSV/JSON (chưa hỗ trợ Excel `.xlsx`), file > 150 KB bị **bỏ qua âm thầm không báo lỗi**, và import 1 dòng sai làm fail cả batch.
     - `CalculateAttendanceAsync` chỉ duyệt qua `HrmShiftAssignments`: nhân viên không xếp ca sẽ không có bảng công dù có quẹt GPS/đơn từ; ngày lễ chỉ được tính công nếu đã gán ca; quẹt giữa ngày nhiều lượt (`In-Out-In-Out`) bị bỏ qua do chỉ lấy `Min(In)` và `Max(Out)`; không có loại nghỉ không lương; **khóa kỳ công không có mở lại (Unlock)**.
   - **Đơn từ & Quỹ phép (`HrmRequestsApi`, `HrmStore.Requests.cs`)**:
     - Duyệt đơn chỉ 1 cấp `AdminOnly`, **không sử dụng `ManagerId`** (trưởng bộ phận không duyệt đơn cho team).
     - Quỹ phép phải nhập tay từng người/từng năm (không tự cộng dồn hàng tháng hay chuyển phép tồn sang năm mới; `HrmDemoSeed` cũng không seed quỹ phép nên test duyệt phép demo bị lỗi thiếu phép).
     - **Đơn bù công (`Correction`) & `Overtime` lỗi ca đêm**: Bắt buộc `StartTime < EndTime` trong cùng ngày nên không gửi được cho ca qua đêm (`22:00–06:00`), và duyệt `Correction` chỉ chèn nếu chưa có punch `In`/`Out`, **không sửa được giờ punch đã quẹt sai**.
   - **Tính lương & Bảo hiểm (`HrmPayrollApi`, `HrmInsuranceApi`, `HrmStore.Payroll.cs`)**:
     - **Lỗi nghiệp vụ nghiêm trọng**: `CalculatePayrollAsync` **không kiểm tra `HrmInsuranceProfile.Status`** -> nhân viên để trạng thái `NotEnrolled`/`Suspended`/`Stopped` vẫn bị trừ BHXH/BHYT/BHTN đầy đủ!
     - Một nhân viên bị thiếu hợp đồng bao phủ đủ kỳ, có phụ lục đổi lương giữa kỳ, hoặc đổi ca khác thời lượng khi có OT sẽ **chặn không cho tính lương toàn bộ công ty** (`409`).
     - Chốt lương (`Calculated -> Approved -> Paid -> Locked`) là **một chiều không mở lại được**.
     - `PayslipView` & `PayslipDialog` không hiển thị chi tiết tách riêng BHXH/BHYT/BHTN và phần công ty đóng; `exportPayroll` mới xuất 4 cột cơ bản, chưa có file chuyển khoản ngân hàng hay mẫu báo cáo BHXH (D02-LT, TK1-TS).
   - **Đánh giá & Tuyển dụng & Dashboard**:
     - Đánh giá năng lực (`Appraisal`) chỉ có 1 điểm số 0–100 (không có bộ tiêu chí/KPI, nhân viên không nhập được nhận xét tự đánh giá, trưởng bộ phận không chấm được — chỉ HR Admin).
     - Tuyển dụng: `ResumeUrl` chỉ nhận link HTTPS (chưa cho ứng viên upload file CV); `CandidateEditor` hiện cả vị trí thuộc phòng ban khác dễ gây lỗi `400` khi nhận việc.
     - Dashboard: Thông báo (`Announcement`) và Sự kiện (`ScheduleEvent`) chỉ tạo được, **không xem hết/sửa/xóa được**, và **nhân viên ở `/me` không thấy thông báo/sự kiện**.
3. **Validation & Test**:
   - Toàn bộ 88 API HRM không có FluentValidation validator nào (validate thủ công trong `HrmStore*.cs`).
   - Test gaps: FE mới có **7 tests** (chưa test `CheckInPage`, `AttendancePage.parsePunchFile`, `PayrollPage` estimator/export, `SelfPages`, `Employees`, `Contracts`, `Operations`, `Talent`, `Careers`); BE chưa có unit test cho `HrmStore*.cs` và integration test chưa phủ quỹ phép, OT cap, `Correction`, `Welfare`, `Insurance`, `Appraisals`, `Addendums`, `Dependents`.

---

## 4. Đề xuất Phát triển Thêm & Lộ trình Hoàn thiện (P0 -> P3)

### P0 — Sửa ngay (Lỗi nghiêm trọng, Bảo mật, Deploy & Flow đứt gãy)
1. **Bảo mật & Cách ly dữ liệu**:
   - Sửa `AdminOverviewRepository.cs:12` chỉ đếm thành viên thuộc tenant/app hiện tại (tách tổng user toàn hệ thống sang API `PlatformAdmin`).
   - Siết phân quyền `QuotationApi.cs` và `QuotingCustomerApi.cs` (yêu cầu `AdminOnly` hoặc kiểm tra quyền sở hữu `CreatedByUserId` + chỉ Admin mới được đổi trạng thái `Approved`/`Rejected` nếu cần).
   - Bổ sung PostgreSQL `REVOKE ALL FROM PUBLIC` + `ENABLE ROW LEVEL SECURITY` cho schema `restaurant`, và thêm rule cô lập `Restaurant`/`Travel` vào `TenantArchitectureTests.cs`.
   - Sửa `UserRepository.ExistsByEmailAsync`, `TenantStore.SetWorkspaceMembershipAsync`, `CategoryRepository.ExistsBySlugAsync`, `TemplateRepository.ExistsBySlugAsync` dùng `.IgnoreQueryFilters()` (hoặc đổi unique index thành filtered `WHERE "IsDeleted" = false`) để hết lỗi `500` khi tái sử dụng email/slug đã xóa mềm.
   - Bổ sung `Content-Security-Policy: frame-ancestors` cho `FE_TemplateLandingPage/vercel.json` và `FE_Quoting/vercel.json`; chuẩn hóa cấu hình domain Portal qua build/deploy config thay vì hardcode 1 domain duy nhất.
2. **Sửa cấu hình Gateway, CORS & Portal**:
   - Thêm `http://localhost:5179` (`FE_Travel`) vào mọi `Cors:AllowedOrigins`; mở rộng `render*.yaml` đủ slot cho 9 FE; thêm cấu hình cluster `virtualfit` (`Destinations__monolith__Address`) và `Supabase__Bucket` / `Quoting__Images__Bucket` trong `render.yaml`.
   - Bật `UseForwardedHeaders()` trong `Gateway/Program.cs` và `API/Program.cs` để rate limit tính đúng IP người dùng thật.
   - Sửa `FE_Portal`: cấp `allow-popups` cho `PlatformApp` iframe để nút `"Mở quản trị"` hoạt động; cho phép mở các route workspace đã đăng nhập (`/me`, `/quotations`, `/customize`) bên trong Portal thay vì redirect văng ra ngoài.
3. **Sửa các luồng nghiệp vụ đang gãy ngay trong từng app**:
   - **Auth FE (`Landing`, `Quoting`)**: Gọi `/auth/me` hoặc `/context` ngay sau `login()` để cập nhật đúng `role = Admin`.
   - **Landing**: Truyền `isActiveOnly=false` / `includeInactive=true` tại 4 trang Admin; sửa `extractPersonsList` không tự bịa nhân vật; sửa `htmlExporter.js` hỗ trợ URL `/t/{tenantKey}/...`.
   - **Quoting**: Loại `Cancelled`/`Rejected` khỏi tổng doanh thu `QuotationSummaryService`; sửa tab lịch sử phiên bản ở `TemplateListPage.jsx`.
   - **PhotoPrint**: Trả URL upload kèm `/t/{tenantKey}` (hoặc chuẩn hóa helper phía FE/BE); sửa lỗi `PageSize = 20` vs `100` ở `AdminWorkspacePage`; bổ sung state machine chuyển trạng thái đơn và cho phép cập nhật thanh toán Tiền mặt/Cọc.
   - **VirtualFit**: Tự động `Void` hóa đơn `Issued` khi hủy đơn hàng; bổ sung xóa/liệt kê `VfitProductImage`; sửa lỗi `useSearchParams` không sync bộ lọc Admin.
   - **Travel**: Sửa `StartPaymentAsync` không khóa chết `Provider` khi gọi cổng thanh toán lỗi; xử lý đơn payOS thiếu tiền sang `NeedsReview`; sửa pagination `hasMore`; thêm `krung-travel` seed/khởi tạo mượt hơn cho dev.
   - **HRM**: Sửa `CalculatePayrollAsync` tôn trọng `HrmInsuranceProfile.Status`; sửa `HireCandidateAsync` tạo HĐ `Probation` có `EffectiveTo` hợp lệ; cho phép gỡ/đổi liên kết `UserId` và lọc user chưa liên kết; sửa `Correction` và `Overtime` hỗ trợ ca đêm & ghi đè punch lỗi.

### P1 — Hoàn thiện các chức năng "làm chưa tới"
1. **Đồng bộ Auth, Member & Validation toàn hệ thống**:
   - Đưa `TenantApi.Respond<T>` trả đầy đủ `errors[]`; bổ sung FluentValidation cho Tenancy, Restaurant, Travel, HRM và `UpdateQuotationTemplateCommand`.
   - Trang bị đủ UI quản lý thành viên `/members` (kèm xóa thành viên `DELETE /api/v1/members/{userId}`) và bộ chuyển workspace cho cả 4 app còn thiếu (`VirtualFit`, `Restaurant`, `Travel`, `HRM`) + hoàn thiện cho `Landing`.
   - Tự động xóa session khi nhận `401` ở `FE_Restaurant` và `FE_Travel`; hiển thị `tenantName` từ `/api/v1/context`.
2. **Quản lý vòng đời tài nguyên & Storage**:
   - Cơ chế dọn file/ảnh mồ côi + sinh thumbnail cho `PhotoPrint` và `Quoting` (Product images); upload ảnh thật cho `Landing` và `Restaurant`/`Travel` thay cho nhập URL tay.
   - Thêm trạng thái hết hạn/nhả giữ kho tự động (`TTL` background job hoặc lazy-expire) cho `VirtualFit` (`ReservedQty`) và `Travel` (`Held` bookings).
   - Bổ sung thao tác Admin còn thiếu:
     - **Landing**: Thêm/xóa item trong `servicesGrid`/`featureCardsGrid`, cấu hình `booking`/`perks`/`sectionOrder`.
     - **Quoting**: Gọi `PUT /templates/{id}`, thêm editor cấu hình cột/CSS/chữ ký/logo cho PDF & HTML.
     - **HRM**: Sửa/xóa người phụ thuộc, chấm dứt/gia hạn HĐ `Active`, mở khóa kỳ công/kỳ lương (`Unlock`), nút Tính lại lương, xem/sửa/xóa Thông báo & Sự kiện và hiển thị lên `/me`.
     - **Travel**: Admin hủy/xác nhận/đổi HDV cho booking, duyệt tay `NeedsReview`, lọc tour mặc định chỉ hiện tour còn chỗ mở bán, nút tra cứu lại trạng thái giao dịch từ MoMo/payOS.
     - **Restaurant**: Check bàn trống theo khung giờ thực tế khi khách đặt bàn, tìm kiếm đặt bàn theo tên/SĐT/mã, Admin tạo đặt bàn walk-in, hiển thị đủ `tableCode`/`reference`/`total` trên lịch sử phiếu.

### P2 — Bổ sung các chức năng cốt lõi còn thiếu để app hoàn chỉnh vận hành thật
1. **Vòng đời tài khoản nền tảng**: Quên/Đặt lại mật khẩu qua email, Đổi mật khẩu cá nhân, Sửa hồ sơ & Avatar, Refresh Token + Thu hồi token khi đăng xuất/đổi mật khẩu, Xác thực email, và quản lý **Global Users** trên `FE_Tenant`.
2. **Thanh toán & Đối soát**:
   - Đưa webhook/cổng thanh toán tự động (như `Travel`) hoặc đối soát ngân hàng tự động cho `PhotoPrint` và `VirtualFit`, hoàn thiện luồng **Hoàn tiền (`Refunded`)** và **Đổi/Trả hàng** ở cả 3 app thương mại/dịch vụ.
3. **Tính năng nghiệp vụ sâu cho từng app**:
   - **Landing**: Bảng quản trị & xuất CSV cho **RSVP & Guestbook**; gắn custom domain, SEO/OG tags và thống kê lượt xem.
   - **Quoting**: **Nhân bản báo giá**, tạo **Revision**, **Gửi email & link duyệt báo giá online cho khách**, Import/Export Excel sản phẩm & khách hàng, bỏ hardcode thương hiệu `"CHUỖI ĂN VẶT"`.
   - **PhotoPrint**: Giá động theo số trang/loại bìa Photobook, kiểm tra DPI thực từ file ảnh upload, khách tự hủy đơn `Pending`.
   - **VirtualFit**: Cho khách **upload ảnh cá nhân hoặc nhập số đo** (AI/Canvas try-on & gợi ý size) cho mọi sản phẩm thay vì 5 sprite mẫu cố định; xuất PDF hóa đơn + áp thuế/chiết khấu thật.
   - **Restaurant**: Nâng cấp POS từ ghi sổ 1 lần thành **Quản lý Order theo bàn (mở bàn, thêm/bớt món, báo bếp, tách/gộp bàn, thanh toán & in bill)** + sơ đồ bàn trực quan + tính giá vốn (COGS) & doanh thu.
   - **Travel**: Tra cứu lại booking bằng Email/OTP, gửi email xác nhận vé, nhập thông tin hành khách theo từng người, cấu hình giá người lớn/trẻ em & mã giảm giá, UI cấu hình kênh MoMo/payOS theo từng tenant.
   - **HRM**: Phân quyền duyệt đơn theo **Quản lý trực tiếp (`ManagerId`)**, **tự động cộng dồn/chuyển phép năm**, upload file CV ứng viên, KPI/mục tiêu đánh giá và nhận xét tự đánh giá của nhân viên, phụ cấp/thưởng/phạt linh hoạt trên bảng lương, xuất **file chuyển khoản ngân hàng & mẫu báo cáo BHXH**, và gửi/xuất PDF phiếu lương.

### P3 — Tối ưu Trải nghiệm, Vận hành & Phủ Test Đồng đều
1. **Giám sát nền tảng**: Audit Log toàn hệ thống, Dashboard KPI nền tảng ở `FE_Tenant`, lưu chi tiết lỗi provisioning thay cho chuỗi cố định.
2. **Code splitting & Thống nhất UI**: Tách chunk cho `FE_TemplateLandingPage` (1.73 MB) và `FE_Quoting` (1.05 MB); thống nhất dùng `@oneportal/uiverse-ui` (hoặc quy chuẩn rõ giữa Astryx và Uiverse) thay vì lặp lại các component `Field`/`Pagination`/`Modal` ở từng FE.
3. **Lấp khoảng trống kiểm thử tự động**:
   - Nâng cấp độ phủ FE test cho **5 app đang quá mỏng**: `FE_Restaurant` (2), `FE_Travel` (3), `FE_Portal` (3), `FE_VirtualFit` (5), `FE_Hrm` (7), `FE_PhotoPrint` (13).
   - Bổ sung BE unit/integration tests cho phân quyền chéo user trong `Quoting`, khóa tài khoản/tái đăng ký user đã xóa mềm, `PhotoPricingCalculator`, luồng `VirtualFit` images/bills/void, `HrmStore` leave/OT/correction/insurance, và Playwright E2E xuyên suốt từ `FE_Portal` vào các app con.
