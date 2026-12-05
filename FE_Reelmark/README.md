# Reelmark · TVS Foods

Source được nhập từ Reelmarkv2 tại commit `6a07a8f`. Website tập trung vào danh mục sản phẩm và tư vấn nhượng quyền TVS Fast Food. Danh mục, nhóm, chi tiết và ảnh mặc định lấy từ sản phẩm đang hoạt động trong Quoting của cùng workspace. Trang chi tiết dùng ID sản phẩm để URL ổn định khi đổi tên hoặc mã. Các URL bài viết cũ chuyển về danh mục. API công khai trả trường cần hiển thị và bỏ giá nội bộ.

Form gửi bảy trường hiện có tới OnePortal. PostgreSQL lưu các yêu cầu mới tại `reelmark."Inquiries"`. Tên sản phẩm được lưu theo thời điểm gửi để lịch sử vẫn đọc được sau khi đổi tên hoặc gỡ sản phẩm. Quản trị viên của Reelmark xem yêu cầu tại `/t/<workspace>/admin`. Dữ liệu lịch sử trong Google Sheets vẫn nằm ở nguồn cũ.

## Chạy local

1. Chạy API và Gateway với PostgreSQL local theo README gốc. Áp dụng migration `AddReelmarkModule` bằng lệnh khởi tạo database của OnePortal.
2. Trong `FE_Tenant`, bật **Reelmark** và **Quoting** trên cùng một workspace. Thêm sản phẩm đang hoạt động và ảnh vào Quoting, rồi cấp vai trò Admin của Reelmark cho người nhận yêu cầu.
3. Tại `FE_Reelmark`, chạy `npm ci`, `npm test` và `npm run dev`. Mở `http://127.0.0.1:5182/t/<workspace>/`. Trang quản trị ở `http://127.0.0.1:5182/t/<workspace>/admin`.

Lần đầu bật Reelmark, OnePortal seed ba bài viết và ba mục hợp tác từ hai JSON gốc được đóng gói trong `BE/src/Persistence/Data/Reelmark`. Trang quản trị có các mục **Bài viết**, **Hợp tác**, **Ảnh sản phẩm** và **Yêu cầu**. Dùng **Ảnh từ Quoting** để kế thừa ảnh danh mục hoặc **Ảnh Reelmark tự thêm** và nhập URL ảnh để đặt riêng cho website. Mỗi workspace có nội dung và cấu hình ảnh riêng.

Trang nhượng quyền hiển thị phần mô tả và danh sách nội dung từ mục **Vận hành chuỗi**. Form công khai cho khách chọn tư vấn sản phẩm hoặc tư vấn nhượng quyền. Các yêu cầu trước đây vẫn hiển thị theo chủ đề đã ghi nhận trong hộp thư quản trị.

Trong **Quản trị Reelmark → Kênh liên hệ**, nhập link Zalo, URL HTTPS trực tiếp của ảnh QR Zalo hoặc URL trang Facebook. Trang khách hiện nút ở góc dưới cho từng kênh đã cấu hình. Nút Zalo ưu tiên mở link, hoặc hiện mã để quét khi chỉ có ảnh QR. Điền cả link và ảnh nếu muốn khách vừa mở Zalo trực tiếp vừa quét mã trên trang **Liên hệ**. Xóa giá trị rồi lưu để ẩn kênh tương ứng. Áp dụng migration `AddReelmarkContactChannels` trước khi chạy backend mới.

Vite mặc định chuyển request API tới Gateway ở `http://127.0.0.1:54612`. Có thể đặt `ONEPORTAL_API_PROXY_TARGET` cho Vite khi Gateway chạy ở cổng khác.

## Cấu hình môi trường triển khai

| Nơi khai báo | Biến | Giá trị |
| --- | --- | --- |
| Vercel project có root `FE_Reelmark` | `VITE_API_BASE_URL` | Origin HTTPS của OnePortal Gateway |
| Vercel project có root `FE_Reelmark` | `VITE_REELMARK_TENANT_KEY` | Mã workspace nếu trang khách mở trực tiếp tại `/`. URL `/t/<workspace>/` lấy workspace từ đường dẫn |
| Vercel project có root `FE_Portal` | `VITE_REELMARK_ORIGIN` | Origin HTTPS của Reelmark |
| Gateway hoặc API public trên Render khi dùng domain Reelmark khác | `Cors__AdditionalOrigins__0` | Origin HTTPS của Reelmark. Production mặc định cho phép `https://oneportal-reelmark.vercel.app` |

Workflow thực hiện theo thứ tự migration, bật app trong workspace, sau đó build FE với biến môi trường của từng project. Nếu Portal dùng domain riêng, thêm origin đó vào `frame-ancestors` của `FE_Reelmark/vercel.json`.
