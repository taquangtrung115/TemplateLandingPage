# OnePortal

Nền tảng nhiều công ty/workspace, dùng chung backend .NET và PostgreSQL.

| Source | Trách nhiệm | Dev port |
| --- | --- | --- |
| `FE_TemplateLandingPage` | Template, customizer, bản nháp, xuất bản | 5173 |
| `FE_Quoting` | Danh mục, báo giá, PDF | 5174 |
| `FE_Tenant` | PlatformAdmin quản lý tenant, ứng dụng, thành viên | 5175 |
| `FE_Portal` | Portal quản trị, chọn workspace và mở app đã cài | 5176 |
| `FE_PhotoPrint` | Tiệm in ảnh, kiểm tra DPI, đặt in và Studio 3D | 5177 |
| `FE_VirtualFit` | Thử đồ, giỏ hàng, tồn kho và đơn hàng | 5178 |
| `FE_Travel` | Tour, lịch khởi hành, hướng dẫn viên và đặt chỗ | 5179 |
| `FE_Restaurant` | Thực đơn, đặt bàn, kho và bán hàng | 5180 |
| `FE_Hrm` | Nhân sự, chấm công, tuyển dụng và tiền lương | 5181 |
| `FE_Reelmark` | Website TVS, danh mục công khai từ Quoting và yêu cầu liên hệ | 5182 |
| `BE/src/Gateway` | YARP public entry point, xác thực JWT, routing, rate limit | 54612 |
| `BE/src/API` | OnePortal API dùng chung | 54611 |

Mỗi frontend build và deploy độc lập. Khách mở website của từng app. Quản trị viên vào `FE_Portal` để chọn workspace và mở app đã cài. Các frontend dùng chung control React từ `@oneportal/uiverse-ui`. Đọc [kiến trúc và hướng dẫn vận hành](_Docs/ONEPORTAL_MULTI_TENANCY.md) để cấu hình DB, RSA, Portal, Vercel và Render.

```powershell
dotnet restore BE/OnePortal.sln
dotnet build BE/OnePortal.sln
dotnet run --project BE/src/API -- --initialize-database
dotnet run --project BE/src/API
dotnet run --project BE/src/Gateway
```

Trong từng thư mục frontend, chạy `npm ci` và `npm.cmd run dev -- --host 127.0.0.1 --strictPort` trên PowerShell. Mở `http://127.0.0.1:5176`, nhập mã workspace hoặc mở thẳng `/t/<tenant-key>/<app-key>`. Cấu hình DB và JWT qua biến môi trường hoặc user secrets trước khi chạy.

Chạy `npm run dev:demo` tại `FE_PhotoPrint` để xem dữ liệu mẫu cục bộ. Chạy `npm run dev` để kết nối Gateway và PostgreSQL.

Reelmark đọc sản phẩm của Quoting trong cùng workspace. Xem [cấu hình và cách chạy Reelmark](FE_Reelmark/README.md).

## Chạy kiểm thử

Mỗi app có project BE tại `BE/test/<App>/OnePortal.Tests.<App>.csproj`. Tên app dùng trong lệnh là `Landing`, `Quoting`, `Tenancy`, `Portal`, `PhotoPrint`, `VirtualFit`, `Travel`, `Restaurant` và `Hrm`. Project `Platform` kiểm tra Auth, Users và cấu hình chung. `Architecture.Tests` kiểm tra cấu trúc và phụ thuộc giữa các layer.

Trong từng project, `Unit/<Layer>` theo cấu trúc của layer được kiểm tra. Handler và validator nằm trong `Unit/Application/UseCases/V1/Commands` hoặc `Queries`, rồi đến UseCase. `Integration/Api/<UseCase>` kiểm tra HTTP và nghiệp vụ trên PostgreSQL. Test migration hoặc ràng buộc DB nằm trong `Integration/Persistence/<UseCase>`. Fixture PostgreSQL dùng chung nằm trong `BE/test/Fixtures`.

```powershell
# Các lệnh BE và FE chạy từ thư mục gốc
dotnet test BE/test/PhotoPrint/OnePortal.Tests.PhotoPrint.csproj
dotnet test BE/test/PhotoPrint/OnePortal.Tests.PhotoPrint.csproj --filter 'FullyQualifiedName~.Unit.'
dotnet test BE/test/PhotoPrint/OnePortal.Tests.PhotoPrint.csproj --filter 'FullyQualifiedName~Application.UseCases.V1'
dotnet test BE/OnePortal.sln -m:1
npm --prefix FE_PhotoPrint test
node scripts/verify-frontend-architecture.mjs
```

Integration test dùng PostgreSQL thử nghiệm qua `TEMPLATE_TEST_PGHOST`, `TEMPLATE_TEST_PGPORT`, `TEMPLATE_TEST_PGUSER` và `TEMPLATE_TEST_PGPASSWORD`. Fixture tạo và dọn một database riêng cho từng project test trong mỗi lần chạy. Với FE, unit test và component test nằm trong `FE_*/test/<UseCase>`. Mỗi frontend chạy `npm test` và `npm run build` độc lập.

Playwright chạy qua Gateway và PostgreSQL thật trên desktop và mobile. Spec nằm trong `FE_Tenant/e2e/apps/<App>/<UseCase>`. Trên Windows, chuẩn bị PostgreSQL thử nghiệm cục bộ và cài dependencies của các frontend cần chạy. Từ thư mục gốc chạy `./scripts/initialize-oneportal-verification.ps1` để tạo lại database thử nghiệm `oneportal_e2e`, rồi chạy `./scripts/start-oneportal-verification.ps1`.

```powershell
cd FE_Tenant
npx playwright install chromium
npm run test:e2e:app -- PhotoPrint
npm run test:e2e
```

Khi chạy riêng Portal, Playwright khởi động thêm HRM để kiểm tra app nhúng. Dừng Gateway và API bằng `./scripts/start-oneportal-verification.ps1 -Stop` từ thư mục gốc.
