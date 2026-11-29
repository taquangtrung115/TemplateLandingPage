# Lịch tạo dữ liệu kiểm thử

Mở **Quản trị nền tảng → Lịch chạy tự động**. Mỗi job có trạng thái bật/tắt, giờ Việt Nam, số ngày giữa hai lần chạy hoặc ngày trong tháng nếu áp dụng, và số bản ghi với job tạo dữ liệu. Bấm **Lưu cấu hình** để áp dụng. Có thể xem lần chạy tiếp theo và năm lần chạy gần nhất.

Các kịch bản áp dụng cho workspace `personal` và chỉ chạy khi ứng dụng liên quan đang bật và sẵn sàng. Supabase Cron kiểm tra job đến hạn mỗi năm phút. Job dùng khóa và mã nguồn dữ liệu xác định theo ngày để chạy lại mà tránh sinh trùng. Khi bỏ lỡ cả ngày, job bỏ qua lượt đó và lên lịch tiếp theo.

- HRM ghi nhận giờ vào/ra theo ca HC cho nhân viên có cờ demo. Bảng công ngày và công tháng chỉ tổng hợp dữ liệu demo. Job lương tạo bảng lương kiểm thử ở trạng thái Calculated với kịch bản lương cơ bản dưới mức giảm trừ, không tự chốt công, duyệt lương hay thanh toán.
- Quoting tạo bốn báo giá nháp mỗi ngày và một khách hàng cùng một sản phẩm mỗi ba ngày.
- Landing tạo bản nháp và phiên bản đầu. PhotoPrint tạo đơn in và yêu cầu hỗ trợ. Restaurant tạo đặt bàn và phiếu nhập nguyên liệu demo. Travel mở lịch khởi hành mẫu và tạo booking đã hết hạn. Virtual Fit tạo đơn đã hủy và phiếu nhập nháp.
- Lịch nghỉ và tham số pháp định có thêm bộ dữ liệu lịch sử gắn nhãn DEMO. Các quy tắc hiệu lực gần nhất vẫn được giữ nguyên.

## Cài đặt trên Supabase

Áp dụng sau migration EF, theo thứ tự `BE/deployment-automation-schema.sql`, `BE/deployment-automation-hrm.sql`, `BE/deployment-automation-scenarios.sql`, `BE/deployment-automation-jobs.sql`, `BE/deployment-automation-hrm-fixtures.sql`. Triển khai API và FE_Tenant rồi chạy `BE/deployment-automation-activate.sql` để bật lịch lần đầu.
