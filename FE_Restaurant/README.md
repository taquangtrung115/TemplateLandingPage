# Bếp Than · OnePortal Restaurant

`FE_Restaurant` là app React/Vite độc lập. OnePortal gọi app bằng khóa `restaurant`. Mỗi tenant bật app có một quán và một kho riêng.

## Chạy cục bộ

1. Cấu hình API với PostgreSQL **cục bộ**, vật liệu ký JWT và Gateway theo [tài liệu đa tenant](../_Docs/ONEPORTAL_MULTI_TENANCY.md). Chạy migration với `--initialize-database` hoặc dùng `DatabaseInitialization__Mode=Startup` trong môi trường phát triển.
2. Bật **Nhà hàng** từ trang quản trị OnePortal và cấp quyền **Admin** cho tài khoản vận hành. Hoặc dùng môi trường `Development` với `SeedData__Enabled=true` và `SeedData__RestaurantDemo=true` để tạo workspace `bep-than` trên DB thử nghiệm. Tài khoản quản trị mẫu là tài khoản `admin@template.com` do bộ seed Development hiện có tạo. Giữ hai cờ seed tắt trên môi trường dùng dữ liệu thực.
3. Chạy `npm ci` và `npm run dev` trong thư mục này. Vite chạy cổng **5180**, mặc định proxy đến Gateway cổng **54612**. Có thể đặt `ONEPORTAL_API_PROXY_TARGET` để trỏ sang Gateway khác.
4. Mở trang khách tại `http://localhost:5180/t/<tenant-key>/` và trang quản lý tại `http://localhost:5180/t/<tenant-key>/admin`. Với workspace mẫu, `http://localhost:5180/` cũng mở trang khách.

Thêm `VITE_RESTAURANT_ORIGIN` vào cấu hình `FE_Portal` và đặt `VITE_API_BASE_URL` thành origin Gateway khi host FE riêng. Gateway cần cho phép origin FE qua CORS. `VITE_PORTAL_ORIGIN` điều khiển kết nối với shell. Cập nhật `frame-ancestors` trong [vercel.json](./vercel.json) khi dùng origin Portal khác.

## Luồng vận hành

- Khách chọn ngày, khung giờ theo giờ Việt Nam và số người, rồi gửi yêu cầu. Mã tra cứu riêng hiển thị sau khi gửi thành công. Quán xác nhận và gán bàn; khách dùng mã để kiểm tra trạng thái.
- Nhân viên quản lý nhóm món, món, bàn, khu vực, nguyên liệu, định lượng và giờ hoạt động. Tắt sử dụng để ẩn danh mục trong khi lưu lại các chứng từ đã phát sinh.
- Kho có phiếu nhập, xuất và kiểm kê. Phiếu kiểm kê nhập **tồn thực tế**, hệ thống ghi phần chênh lệch. Sổ kho lưu từng dòng, đơn vị, biến động và tồn sau khi ghi, kèm bộ lọc loại phiếu và nguyên liệu.
- Khi chốt bán, API lấy giá và định lượng hiện hành, gộp nguyên liệu trùng và kiểm tra tồn. Hủy đơn tạo phiếu hoàn kho theo đúng lượng đã xuất của đơn gốc. Các phiếu đã ghi có lịch sử riêng.
- Seed theo tenant gồm hồ sơ quán, 4 nhóm món, 8 món, 6 bàn, 10 nguyên liệu, định lượng, tồn đầu và các phiếu, đơn bán, lượt đặt mẫu. Provision chạy lại giữ dữ liệu đã sửa.

Ảnh món và không gian dùng để minh họa dữ liệu mẫu. [Nguồn ảnh](./public/restaurant/credits.txt) ghi rõ từng ảnh. Tên quán, giá và dữ liệu seed là nội dung demo.

## Kiểm tra

- FE trong thư mục này `npm test` và `npm run build`.
- Kiến trúc app từ repo root `node scripts/verify-frontend-architecture.mjs`.
- Chạy `dotnet test BE/test/Restaurant/OnePortal.Tests.Restaurant.csproj` từ thư mục gốc với các biến `TEMPLATE_TEST_PG*` trỏ đến PostgreSQL kiểm thử.
- Chạy `npm run test:e2e:app -- Restaurant` trong `FE_Tenant` sau khi khởi động môi trường kiểm thử mô tả trong [README OnePortal](../README.md#chạy-kiểm-thử).
