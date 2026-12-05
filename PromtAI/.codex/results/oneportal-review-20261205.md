# Review OnePortal ngày 05/12/2026

Đợt review dựa trên backlog lần trước và được cập nhật theo `master` tại `85f3516`. Phạm vi gồm backend .NET dùng chung, lớp định tuyến Portal/Gateway, chín frontend hiện có và frontend Reelmark mới.

## Những thay đổi trong đợt này

| App | Kết quả |
| --- | --- |
| HRM | Nhân viên gửi đơn tăng ca và giải trình qua nửa đêm. Giải trình qua ngày cần ca đêm đã phân. Khi duyệt, HRM dùng cặp giờ đã hiệu chỉnh cho lịch, bảng công và dashboard, đồng thời giữ lượt chấm gốc và lịch sử duyệt. Giờ tăng ca lên kỳ công theo ngày bắt đầu, giới hạn tháng/năm tính theo phần giờ thuộc từng tháng/năm. Các đơn có khoảng giờ chồng nhau bị từ chối. |
| Restaurant | Quản trị tìm đặt bàn theo tên, số điện thoại hoặc mã. Bộ lọc tìm kiếm kết hợp với ngày và trạng thái, truy vấn và phân trang tại PostgreSQL. Khi gửi đặt bàn, backend kiểm tra bàn đủ chỗ theo khung đã xác nhận hoặc đã đón khách. Đơn chờ vẫn đi qua quy trình gán bàn hiện có. |
| Quoting | Quản trị sửa tên và mô tả mẫu bằng API hiện có. Backend kiểm tra dữ liệu trước khi ghi. Nội dung và lịch sử phiên bản, kể cả phần đang nhập trên form, được giữ lại khi lưu thông tin mẫu. |
| Landing Page | Customizer thêm/xóa mục dịch vụ và thẻ tính năng, sửa tiêu đề, mô tả, nút, đường dẫn và trạng thái hiển thị của khối đặt lịch. Phần xem trước mở bằng cấu hình của bản nháp đã khôi phục ngay lần render đầu. Dữ liệu đi qua luồng lưu bản nháp và xuất bản hiện có. |
| Reelmark | Chuyển storefront TVS Foods vào `FE_Reelmark`. Giữ bố cục, hình ảnh biên tập và các URL bài viết. Hai JSON gốc gồm 3 bài viết và 3 mục hợp tác được seed vào PostgreSQL. Danh mục thay bằng sản phẩm Quoting đang hoạt động trong cùng workspace. Admin quản lý nội dung, thứ tự, URL ảnh riêng và hộp thư liên hệ. Form mới lưu trong schema `reelmark`. |

## Kiểm tra frontend

| App | Số test đạt | Build |
| --- | ---: | --- |
| HRM | 12 test tập trung sau khi cập nhật master | Đạt |
| Landing Page | 180 | Đạt |
| Photo Print | 13 | Đạt |
| Portal | 5 | Đạt |
| Quoting | 239 | Đạt |
| Restaurant | 2 | Đạt |
| Tenant | 14 | Đạt |
| Travel | 3 | Đạt |
| VirtualFit | 5 | Đạt |
| Reelmark | 84 | Đạt |

Kiểm tra kiến trúc frontend và `git diff --check` đạt. Chromium 1440 px và WebKit 390 px chạy qua luồng Reelmark với API giả lập, gồm mở bài viết theo URL gốc, sửa nội dung, đổi sang ảnh riêng, quay lại ảnh Quoting và gửi form. PostgreSQL kiểm tra seed, quyền quản trị, cách ly workspace, xung đột revision và địa chỉ ảnh thực từ API. Hai seed JSON khớp SHA-256 với Reelmarkv2. Bộ test Quoting lấy lại trạng thái hợp lệ trong ca kiểm tra bản ghi hỗ trợ không tồn tại và đạt khi chạy lại sau khi cập nhật fixture. Build vẫn cảnh báo bundle lớn ở Photo Print, Quoting và Landing Page.

## Hạng mục tiếp theo theo app

| App | Hiện trạng trong source | Hạng mục đề xuất | Điều kiện nghiệm thu |
| --- | --- | --- | --- |
| Portal | Có danh sách app theo tenant và chuyển route trong iframe. | Kiểm thử tích hợp từ Portal sang từng app với tài khoản có và thiếu quyền. Sau đó thêm trạng thái lỗi tải và nút thử lại ngay tại app đang mở. | Đổi tenant, Back/Forward, deep link, hết phiên, app bị gỡ và màn hình 390 px đều có kết quả kiểm thử. [Routes](../../../FE_Portal/src/routes/portal-routes.js) · [Iframe](../../../FE_Portal/src/components/ApplicationFrame.jsx) |
| Tenant | PlatformAdmin có API xóa quyền thành viên theo app. Quản trị viên app có API xem, tạo và cập nhật qua `/members`. Quoting dùng cập nhật để khóa/mở quyền. | Hoàn thiện thao tác gỡ thành viên cấp app và thống nhất khả năng quản lý thành viên trong các ứng dụng còn thiếu màn hình. Ghi lịch sử ai thực hiện và thời điểm. | App Admin chỉ thao tác trên app và tenant của mình. Kiểm tra phiên đã mở, người quản trị cuối cùng và quyền của tài khoản ở các app khác. [Tenant API](../../../BE/src/Presentation/APIs/Tenancy/TenantApi.cs) · [Thành viên Quoting](../../../FE_Quoting/src/components/WorkspaceMembers.jsx) |
| Landing Page | API đã nhận và đọc RSVP/Guestbook. Customizer có sẵn các phần dịch vụ, tính năng và đặt lịch. | Hộp thư RSVP/Guestbook theo site, lọc theo phiên bản đã xuất bản và xuất CSV. Bổ sung thứ tự section và quyền lợi gói trong Customizer. | Dữ liệu quản trị đi đúng site/tenant, bộ lọc và CSV có cùng phạm vi. Bản cũ xem lại đúng cấu hình của phiên bản. [Interaction API](../../../BE/src/Presentation/APIs/Interactions/InteractionApi.cs) · [Customizer](../../../FE_TemplateLandingPage/src/components/customizer/CustomizerSidebar.jsx) |
| Quoting | Mẫu có phiên bản và báo giá có bản xuất PDF/HTML. | Nhân bản báo giá thành bản nháp, sau đó bổ sung revision và link để khách duyệt. | Bản nháp mới có mã riêng, giữ ảnh và cấu hình cột theo snapshot. Mỗi lần gửi gắn với đúng revision, thu hồi link được và có lịch sử phản hồi. [Màn mẫu](../../../FE_Quoting/src/pages/templates/TemplateListPage.jsx) · [API mẫu](../../../BE/src/Presentation/APIs/Quoting/QuotationTemplateApi.cs) |
| Photo Print | Có luồng xuống xưởng theo trạng thái và bảng đối soát do quản trị xử lý. Backend tính DPI từ kích thước gửi kèm đơn. | Tính giá Photobook theo số trang và bìa, lấy kích thước trực tiếp từ ảnh đã tải lên khi đánh giá chất lượng in, sau đó chuẩn hóa đối soát chuyển khoản. | Giá khi checkout và tổng đơn đã lưu khớp. Cảnh báo chất lượng theo đúng khổ in. Ghi nhận lại cùng giao dịch chỉ thay đổi sổ một lần. [Đơn in](../../../BE/src/Persistence/Repositories/PhotoPrint/PhotoPrintStore.Orders.cs) · [Thanh toán](../../../BE/src/Presentation/APIs/PhotoPrint/PhotoPaymentsApi.cs) |
| VirtualFit | Giữ tồn khi tạo đơn và nhả tồn khi hủy thủ công. | Hết hạn giữ tồn tự động cho đơn chưa trả tiền. Ưu tiên bảo toàn đơn đang chờ đối soát trước khi mở rộng thử đồ hoặc PDF hóa đơn. | Thanh toán trễ, đối soát đang chờ, hủy và hết hạn đồng thời đều có test. Điểm giữ tồn và nhả tồn được ghi đúng một lần. [Kho và đơn](../../../BE/src/Persistence/Repositories/VirtualFit/VirtualFitStore.Orders.cs) · [Thanh toán](../../../BE/src/Presentation/APIs/VirtualFit/VirtualFitPaymentsApi.cs) |
| Travel | Giữ chỗ hết hiệu lực theo thời gian khi tính sức chứa. Có bảng điều hành và API duyệt thanh toán. | Thao tác điều hành xác nhận, đổi hướng dẫn viên hoặc hủy booking theo trạng thái. Thêm tra cứu lại thanh toán từ cổng và thông tin từng hành khách. | Xác nhận không vượt sức chứa. Đổi hướng dẫn viên kiểm tra lịch trùng. Tra cứu lại trả kết quả nhất quán với webhook đến muộn. [Giữ chỗ](../../../BE/src/Persistence/Repositories/Travel/TravelStore.Bookings.cs) · [Điều hành](../../../BE/src/Presentation/APIs/Travel/TravelOperationsApi.cs) |
| Restaurant | Có đặt bàn, gán bàn, bán hàng và điều chỉnh kho theo định lượng. | Đặt bàn walk-in dùng cùng quy tắc kiểm tra chỗ. Sau đó mở POS theo bàn và chuyển món đến bếp. | Hai nhân viên thao tác trùng bàn được báo xung đột. Đóng bill ghi doanh thu và trừ kho đúng một lần. [Đặt bàn](../../../BE/src/Persistence/Repositories/Restaurant/RestaurantStore.Reservations.cs) |
| HRM | Có tính, chốt công và bảng lương theo kỳ. | Thêm quy trình mở lại kỳ đã chốt và tái tính với lý do, phân quyền và lưu lịch sử. Duyệt theo quản lý trực tiếp sau khi chốt quy tắc thay quyền. | Phiếu đã phát hành hoặc đã trả được giữ theo lịch sử. Thay đổi sau chốt hiển thị được ai sửa, sửa gì và thời điểm. [Kỳ công](../../../BE/src/Persistence/Repositories/Hrm/HrmStore.Timesheets.cs) · [Bảng lương](../../../BE/src/Persistence/Repositories/Hrm/HrmStore.Payroll.cs) |
| Reelmark | Có editor nội dung DB, nguồn ảnh riêng theo sản phẩm và hộp thư yêu cầu liên hệ. | Thêm xem trước bản nháp trước khi xuất bản, tải ảnh lên kho lưu trữ chung và trạng thái xử lý yêu cầu. | Chỉ bản đã xuất bản hiển thị công khai. Quản trị khôi phục được bản trước và tìm được yêu cầu mới theo trạng thái. [Tài liệu Reelmark](../../../FE_Reelmark/README.md) |

## Thứ tự triển khai đề xuất

1. Củng cố quyền truy cập và kiểm thử xuyên Portal trước. Làm thu hồi quyền thành viên theo app và kiểm tra hết phiên. Đây là điểm dùng chung của mọi workspace.
2. Ưu tiên các luồng ảnh hưởng tiền, tồn và sức chứa. Làm timeout của VirtualFit, lịch điều hành và đối soát Travel, tiếp theo là đối soát Photo Print. Chốt riêng thời hạn giữ tồn và hướng xử lý giao dịch đến sau hạn với người vận hành.
3. Làm các tính năng quản trị có thể bàn giao độc lập. Nhân bản báo giá, RSVP/Guestbook, walk-in Restaurant và lịch sử điều chỉnh HRM đều có thể phát hành theo app.

Trường hợp đáng ưu tiên nhất để kiểm tra là hai thao tác đến gần như đồng thời. Ví dụ, một đơn VirtualFit vừa hết hạn thì giao dịch ngân hàng đến. Trạng thái cuối, tồn kho và sổ thanh toán phải khớp dù hệ thống nhận hai sự kiện theo thứ tự nào.
