# Lịch tạo dữ liệu kiểm thử

Mở **Quản trị nền tảng → Lịch chạy tự động**. Mỗi job có trạng thái bật/tắt, giờ Việt Nam, số ngày giữa hai lần chạy hoặc ngày trong tháng nếu áp dụng, và số bản ghi với job tạo dữ liệu. Bấm **Lưu cấu hình** để áp dụng. Có thể xem lần chạy tiếp theo và năm lần chạy gần nhất.

Các kịch bản áp dụng cho workspace `personal` và chỉ chạy khi ứng dụng liên quan đang bật và sẵn sàng. Supabase Cron kiểm tra job đến hạn mỗi năm phút. Job dùng khóa và mã nguồn dữ liệu xác định theo ngày để chạy lại mà tránh sinh trùng. Khi bỏ lỡ cả ngày, job bỏ qua lượt đó và lên lịch tiếp theo.

Để chạy bù, chọn ngày nghiệp vụ trong 90 ngày gần đây rồi bấm **Xếp lịch chạy lại**. Một job bật chỉ nhận một yêu cầu đang chờ và lượt chạy bù giữ nguyên lịch định kỳ. Lượt định kỳ lỗi được thử lại sau 15 phút, tối đa ba lần trong cùng ngày nghiệp vụ. Lịch sử trên màn hình ghi trạng thái lần chạy và số bản ghi đã xử lý.

- HRM ghi nhận giờ vào/ra theo ca HC cho nhân viên có cờ demo. Bảng công ngày và công tháng chỉ tổng hợp dữ liệu demo. Job lương tạo bảng lương kiểm thử ở trạng thái Calculated với kịch bản lương cơ bản dưới mức giảm trừ, không tự chốt công, duyệt lương hay thanh toán.
- Job đầu năm bổ sung 12 kỳ công và kỳ lương nháp. Job quỹ phép kiểm tra mỗi ngày theo chính sách ở **HRM → Nghỉ phép → Chính sách & duyệt**. HR có thể đặt ngày reset, số ngày mặc định, trần chuyển phép và quyền đăng ký hộ. Phép bù bắt đầu từ 0 và có quỹ riêng. Đơn ốm dùng luồng BHXH hiện có và không trừ quỹ phép.
- Quoting tạo bốn báo giá nháp mỗi ngày và một khách hàng cùng một sản phẩm mỗi ba ngày.
- Landing tạo bản nháp và phiên bản đầu. PhotoPrint tạo đơn in và yêu cầu hỗ trợ. Restaurant tạo đặt bàn và phiếu nhập nguyên liệu demo. Travel mở lịch khởi hành mẫu và tạo booking đã hết hạn. Virtual Fit tạo đơn đã hủy và phiếu nhập nháp.
- Lịch nghỉ và tham số pháp định có thêm bộ dữ liệu lịch sử gắn nhãn DEMO. Các quy tắc hiệu lực gần nhất vẫn được giữ nguyên.

## Cài đặt trên Supabase

Áp dụng sau migration EF, theo thứ tự `BE/deployment-automation-schema.sql`, `BE/deployment-automation-hrm.sql`, `BE/deployment-automation-scenarios.sql`, `BE/deployment-automation-jobs.sql`, `BE/deployment-automation-hrm-fixtures.sql`, `BE/deployment-automation-hrm-policy.sql`. Triển khai API, FE_Hrm và FE_Tenant rồi chạy `BE/deployment-automation-activate.sql` để bật lịch lần đầu.

## Kịch bản vận hành HRM

| Vai trò | Thao tác | Kiểm tra |
| --- | --- | --- |
| HR tuyển dụng | Tạo tin, chuyển ứng viên qua các vòng, nhận việc | Hồ sơ ứng viên liên kết đúng nhân viên khi nhận việc |
| HR phụ trách nhân sự | Liên kết tài khoản, đặt quản lý trực tiếp, lập hợp đồng và phân ca | Nhân viên chỉ thấy hồ sơ của mình. TagPicker phân biệt người trùng tên theo mã nhân viên |
| Nhân viên và HR | Tạo đơn tự phục vụ hoặc đăng ký hộ | Đăng ký hộ chỉ cho HR khi chính sách bật. Nhân viên nghỉ việc không nhận đơn mới |
| Quản lý và người duyệt | Xử lý đơn được giao, xem lịch sử từng cấp | Sai người không duyệt được. Đổi chính sách sau khi gửi không đổi cấp của đơn đang chờ |
| HR duyệt cuối | Duyệt hoặc từ chối phép năm, phép bù, đơn BHXH | Chỉ trừ đúng quỹ khi duyệt cuối. Đơn ốm tính mức hưởng theo dữ liệu BHXH đã đối soát |
| HR chấm công | Tổng hợp theo ca và chốt kỳ | Kiểm tra ngày lễ, đơn đã duyệt, thời gian làm việc và đơn còn chờ |
| HR tiền lương | Tính từ kỳ công đã chốt, đối chiếu hợp đồng, BHXH và phúc lợi | Phiếu lương chỉ hiện với nhân viên sau khi duyệt. Job demo không tự duyệt hay chi |
| HR chuyển năm | Chạy lại khởi tạo kỳ công, kỳ lương và kiểm tra quỹ | Tạo phần còn thiếu. Chuyển số phép năm còn lại trong giới hạn. Không ghi đè số dư hiện có |
