PHÁN QUYẾT: CHẶN

# OnePortal · Kiểm tra trước khi mở cho người dùng thật

Ngày 13/12/2026 · master · d0f9f90 · 10 frontend, Gateway, API và PostgreSQL

**Chưa nên mở đồng loạt.** Ưu tiên ngăn sai tiền lương, giao hàng khi chưa thanh toán và lộ thông tin tra cứu trong log. Phán quyết áp dụng cho bản hiện tại. Có thể kiểm thử nội bộ từng app với dữ liệu giả trong lúc sửa. Mức ưu tiên là đề xuất kỹ thuật, dựa trên hậu quả có thể xảy ra khi xử lý dữ liệu thật.

| Mức | Phạm vi | Quyết định đề xuất |
|---|---|---|
| P0 | HRM | Dừng duyệt và chi lương tự động cho kỳ có tăng ca qua đêm. Kiểm tra lại các kỳ đã tính nếu đã sử dụng. |
| P0 | VirtualFit | Chặn xuất kho và hoàn tất đơn trả trước chưa xác minh. |
| P1 | Gateway, Tenant | Xử lý log chứa thông tin tra cứu và việc thu hồi phiên sau khi đặt lại mật khẩu trước khi dùng dữ liệu thật. |
| P1 | PhotoPrint, Quoting, Restaurant, VirtualFit, Travel | Sửa lỗi đơn in, mất thay đổi, dữ liệu mẫu và các tình huống hoàn tiền, giữ chỗ, giữ kho trước khi vận hành luồng tương ứng. |
| P2 | Landing, Portal, Reelmark và vận hành | Cập nhật thư viện, kiểm duyệt, nhận biết lỗi tải app và quản lý yêu cầu. Kiểm tra độ sẵn sàng của API. |

## Các lỗi có bằng chứng chạy thử

### 1. P0 · HRM tính tiền tăng ca qua đêm thành số âm

Hàm tính lương trừ giờ kết thúc cho giờ bắt đầu theo phút trong cùng một ngày. Khi ca đi qua nửa đêm, số phút ban đêm âm. Ca 23h–1h ngày thường trả về **−44 giờ quy đổi**. Chạy trực tiếp DLL đã build với lương cơ bản 17.600.000 đồng, 22 ngày đủ công, 8 giờ/ngày cho kết quả tiền tăng ca **−4.400.000 đồng**, tổng lương 13.200.000 đồng. Điều kiện chặn thực nhận âm không phát hiện trường hợp này. Đây là kết quả của hàm tính trên dữ liệu giả, chưa phát hành phiếu lương.

- [HrmPayrollCalculator.cs, dòng 14–18 và 37–45](../../../BE/src/Application/Services/Hrm/HrmPayrollCalculator.cs#L37) · [HrmStore.Payroll.cs, dòng 90–92 và 125–151](../../../BE/src/Persistence/Repositories/Hrm/HrmStore.Payroll.cs#L125) · [chạy lại phép tính](audit-20261213/payroll.ps1).
- [Test tích hợp hiện có, dòng 64–78](../../../BE/test/Hrm/Integration/Api/Payroll/PayrollPrivacyIntegrationTests.cs#L64) xác nhận bảng công có 2 giờ nhưng dừng trước bước tính tiền. Đây là lý do cần bổ sung test xuyên suốt đến phiếu lương.
- Sửa bằng cách giữ cả ngày bắt đầu và kết thúc, tách khoảng theo ngày, giờ đêm, ngày nghỉ và lịch lễ. Từ chối lưu giờ quy đổi hoặc khoản tăng ca âm. Với cùng hệ số đêm 2,0 của mã hiện tại, ví dụ trên phải ra 4 giờ quy đổi, cộng 400.000 đồng. Thử thêm ca kết thúc đúng 0h, qua tháng và qua ngày lễ. Kế toán cần xác nhận quy tắc áp dụng trước khi chi.

### 2. P0 · VirtualFit có thể giao đơn MoMo chưa thu tiền

Trên workspace thử, sau khi lưu cấu hình để isDemo=false, API chấp nhận lần lượt Confirmed → Packing → Shipping → Delivered, toàn bộ vẫn Unpaid. Khi sang Shipping, hệ thống đã trừ kho. Thao tác cần quyền quản trị. Không có giao dịch tiền thật.

- [VirtualFitStore.Orders.cs, dòng 157–225](../../../BE/src/Persistence/Repositories/VirtualFit/VirtualFitStore.Orders.cs#L157) · [AdminOrdersPage.jsx, dòng 12–36](../../../FE_VirtualFit/src/pages/admin/AdminOrdersPage.jsx#L12) · [kịch bản](audit-20261213/workflows.mjs).
- Nếu MoMo và chuyển khoản là phương thức trả trước, API phải từ chối xuất kho khi chưa Paid. Nếu cho phép bán chịu, cần quyền riêng, lý do và sổ công nợ. Giữ luồng COD độc lập. Kiểm tra Unpaid, PendingVerify, Failed, Paid và xác nhận lặp. Khi từ chối, tồn, lịch sử giao và hóa đơn phải giữ nguyên.

### 3. P1 · Gateway ghi cả mã tra cứu và điện thoại khách

Log YARP cục bộ có cả hai trường trong một URL khi tra cứu đơn PhotoPrint và VirtualFit. Hai trường này cũng là điều kiện xác nhận tra cứu của API. Mẫu cấu hình Production trong repo chỉ thêm CORS, chưa thấy ghi đè mức log này. Chưa kiểm tra log hay cấu hình thực tế của dịch vụ đã triển khai.

- [Các tên trường đã che giá trị](audit-20261213/log-fields.txt) · [Gateway appsettings, dòng 2–6](../../../BE/src/Gateway/appsettings.json#L2) · [cấu hình Production](../../../BE/src/Gateway/appsettings.Production.json) · [PhotoPrint, dòng 55–62](../../../BE/src/Persistence/Repositories/PhotoPrint/PhotoPrintStore.Orders.cs#L55) · [VirtualFit, dòng 29–35](../../../BE/src/Persistence/Repositories/VirtualFit/VirtualFitStore.Orders.cs#L29).
- Ngừng ghi query nhạy cảm ở proxy và hệ thống giám sát. Chuyển tra cứu sang POST với nội dung được loại khỏi log, kiểm tra cả tra cứu hóa đơn và URL xem trước ảnh. Giữ mã truy vết. Thử thành công, thất bại và lỗi 5xx rồi xác nhận không có điện thoại, token hoặc cặp thông tin tra cứu trong log. Rà quyền đọc và thời hạn lưu log cũ theo [hướng dẫn OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html#data-to-exclude).

### 4. P1 · PhotoPrint duyệt được ảnh thiếu độ phân giải

[Test của repo, dòng 21–49 và 78–85](../../../BE/test/PhotoPrint/Integration/Api/Orders/PhotoOrdersIntegrationTests.cs#L21) tải PNG 1×1, gửi kích thước 3.000×4.000 rồi khẳng định API trả 677 DPI và cho sang Printing. Test này đã đạt. API tính lại DPI dựa trên kích thước do client gửi. Kiểm tra đường dẫn chỉ xác nhận định dạng và workspace.

- [PhotoPrintStore.Orders.cs, dòng 97–98 và 225–246](../../../BE/src/Persistence/Repositories/PhotoPrint/PhotoPrintStore.Orders.cs#L225).
- Đọc và lưu kích thước thực khi nhận file, gắn mã file với workspace và lượt tải. Khi đặt, xác nhận file tồn tại, dùng thông số máy chủ để tính DPI. Ảnh quá nhỏ phải vào hàng kiểm tra. Thay test hiện tại bằng hai ca ảnh đủ chuẩn và ảnh sai kích thước. Kiểm tra thêm file đã xóa, xoay EXIF và ảnh từ workspace khác.

### 5. P1 · PhotoPrint tạo hai đơn khi gửi lại cùng lần đặt

Gửi hai lần cùng nội dung đặt in, chọn gửi album sau, trả tại quầy. API tạo hai mã khác nhau. Nếu mạng ngắt sau khi server ghi đơn, khách có thể thử lại và tiệm in trùng. [CheckoutPage.jsx, dòng 29–44](../../../FE_PhotoPrint/src/pages/CheckoutPage.jsx#L29) chỉ xóa giỏ khi nhận được kết quả. [PhotoPrintStore.Orders.cs, dòng 68–116](../../../BE/src/Persistence/Repositories/PhotoPrint/PhotoPrintStore.Orders.cs#L68) cấp số mới mỗi lần. [Kịch bản](audit-20261213/photo-reel.mjs).

Sinh mã yêu cầu một lần cho mỗi lần đặt, giữ qua retry, đặt khóa duy nhất theo tenant và mã yêu cầu. Gửi lại cùng mã và nội dung phải trả cùng đơn. Cùng mã nhưng khác giỏ phải báo xung đột. Hai đơn chủ ý giống nhau với hai mã khác nhau vẫn hợp lệ.

### 6. P1 · Quoting lưu bản nháp cũ làm mất giá mới

Hai lượt đọc cùng nhận đơn giá 25.000. A lưu 48.000. B chỉ sửa ghi chú trên bản cũ, lưu thành công và giá trở về 25.000. Đã đọc lại từ API sau mỗi lần lưu. [Hợp đồng cập nhật, dòng 50–63](../../../BE/src/Contract/Services/V1/Quoting/Quotations/Command.cs#L50) thiếu phiên bản kỳ vọng. [Handler, dòng 31–89](../../../BE/src/Application/UseCases/V1/Commands/Quoting/Quotations/UpdateQuotationCommandHandler.cs#L31) thay cả danh sách dòng. [Kịch bản](audit-20261213/workflows.mjs).

Thêm revision hoặc ETag, kiểm tra nguyên tử khi ghi. Trả 409 hoặc 412 khi dữ liệu cũ, giữ phần người dùng đang sửa để đối chiếu. Chạy lại hai tab và tình huống một tab đã gửi báo giá. Giá phải giữ 48.000 cho tới khi người dùng xác nhận thay đổi.

## Những rủi ro và chức năng thiếu qua rà soát mã

Các mục dưới đây dựa trên mã và cấu hình tại commit đã nêu. Cần xác nhận quy trình vận hành từng app trước khi chốt cách sửa.

### 7. P1 · Tenant và Auth cần thu hồi phiên sau khi đặt lại mật khẩu

[Đặt lại mật khẩu, dòng 130–141](../../../BE/src/Persistence/Repositories/Tenancy/TenantStore.Memberships.cs#L130) thay hash và ghi audit. [JWT, dòng 26–38](../../../BE/src/Infrastructure/Services/JwtTokenGenerator.cs#L26) có mã phiên jti và mặc định [1.440 phút](../../../BE/src/API/appsettings.json#L45). [Middleware, dòng 14–54](../../../BE/src/API/Middlewares/TenantAccessMiddleware.cs#L14) đọc lại trạng thái tài khoản, workspace và quyền, nhưng chưa thấy kiểm tra phiên bản đăng nhập hay thời điểm đổi mật khẩu. Reset mật khẩu riêng lẻ vì vậy có thể để phiên cũ hoạt động đến khi hết hạn. Chưa thử trên tài khoản thật.

Đề xuất tăng phiên bản xác thực khi reset, kiểm tra phiên bản mỗi lần nhận JWT và bổ sung đăng xuất mọi thiết bị. Nghiệm thu bằng tài khoản kiểm thử trên hai trình duyệt, reset rồi kiểm tra hai phiên cũ đều trả 401, phiên mới đăng nhập được. Tách ca này khỏi thu hồi quyền từng app. Tham khảo [OWASP về kết thúc phiên sau khôi phục tài khoản](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html#user-resets-password).

### 8. P1 · Restaurant và VirtualFit đưa dữ liệu mẫu vào workspace mới

[Luồng cài app](../../../BE/src/Persistence/Repositories/Tenancy/TenantStore.cs#L108) chạy [các bước seed theo app và tenant, dòng 139–158](../../../BE/src/Persistence/Initialization/DatabaseInitializer.cs#L139). Hai bước sau chưa giới hạn vào tenant demo như [HRM](../../../BE/src/Persistence/Initialization/HrmDemoSeed.cs#L10).

- **Restaurant** tạo hồ sơ Bếp Than, lịch đặt đã xác nhận bàn A03 vào 18h30 ngày hôm sau, chứng từ nhập, xuất, kiểm kê và bán mẫu, đồng thời thay đổi tồn. [Seed, dòng 15–17 và 68–114](../../../BE/src/Persistence/Initialization/RestaurantFoundationSeed.cs#L68). [Kiểm tra trùng, dòng 183–186](../../../BE/src/Persistence/Repositories/Restaurant/RestaurantStore.Reservations.cs#L183) tính cả dòng Confirmed mẫu. Bàn có thể bị coi là đã đặt khi chưa nhận khách thật.
- **VirtualFit** bật kênh mẫu, tạo tồn, đơn, hóa đơn và giao dịch. [Seed, dòng 24–32 và 90–151](../../../BE/src/Persistence/Initialization/VirtualFitFoundationSeed.cs#L24). [Test cài app](../../../BE/test/VirtualFit/Integration/Api/Provisioning/StoreProvisioningIntegrationTests.cs#L14) xác nhận có giao dịch chờ. Giao diện có cảnh báo và không tạo QR thật ở chế độ demo. Cần tách cả dữ liệu kho.
- Tách cài đặt nền tảng khỏi nạp mẫu, yêu cầu xác nhận thông tin cửa hàng, hàng tồn và kênh thanh toán trước khi mở. Tenant mới phải có 0 đơn, 0 chứng từ kinh doanh, 0 giao dịch chờ và 0 bàn mẫu đã giữ. Với tenant đã dùng, lập danh sách đối soát và sao lưu trước khi điều chỉnh. Không tự xóa các chứng từ đã liên kết.

### 9. P1 · VirtualFit thiếu quy trình xử lý đơn bỏ dở và hủy sau thanh toán

[Tạo đơn giữ hàng ngay, dòng 146](../../../BE/src/Persistence/Repositories/VirtualFit/VirtualFitStore.Orders.cs#L146). [Xuất hoặc trả hàng, dòng 174–216](../../../BE/src/Persistence/Repositories/VirtualFit/VirtualFitStore.Orders.cs#L174) phụ thuộc chuyển trạng thái. Chưa thấy tác vụ hết hạn giữ hàng cho đơn chưa trả tiền. Hủy đơn xử lý PendingVerify nhưng chưa có bước hoàn tiền cho đơn Paid. [Dashboard, dòng 69–73](../../../BE/src/Persistence/Repositories/VirtualFit/VirtualFitStore.Orders.cs#L69) cộng khoản Paid theo ngày thu. Cần phân biệt tiền đã thu với doanh thu sau hoàn.

Chốt thời hạn riêng cho từng kênh. Chạy thử hết hạn đồng thời với xác nhận tiền, hủy sau khi thu tiền và yêu cầu hoàn lặp. Mỗi đơn chỉ nhả tồn một lần. Giao dịch đến muộn phải vào hàng đối soát, có người chịu trách nhiệm.

### 10. P1 · Travel chưa khép kín quy trình hủy tour đã xác nhận

[Khách hủy, dòng 68–82](../../../BE/src/Persistence/Repositories/Travel/TravelStore.Bookings.cs#L68) chuyển khách đã Confirmed sang hỗ trợ. [API điều hành](../../../BE/src/Presentation/APIs/Travel/TravelOperationsApi.cs#L20) có phản hồi ticket và đối soát, chưa thấy thao tác hủy booking Confirmed. [Đối soát, dòng 108–121](../../../BE/src/Persistence/Repositories/Travel/TravelStore.Payments.cs#L108) chặn đánh dấu hoàn cho booking Confirmed. Việc trả lời hỗ trợ không trả lại chỗ.

Nếu nhận tiền thật, cần có quy trình hủy được phân quyền, lưu phí và lý do, liên kết khoản hoàn, trả sức chứa và cập nhật danh sách hành khách. Thử webhook đến sau khi hủy và webhook lặp. Nếu không cho hủy theo chính sách tour, công bố điều kiện trước khi khách thanh toán và có quy trình xử lý ngoại lệ.

### 11. P2 · Landing Page cần cập nhật thư viện và kiểm duyệt lời chúc

- npm audit --omit=dev báo **3 mục High**, gồm follow-redirects 1.16.0, react-router 7.18.4 và react-router-dom 7.18.4. Mục cuối kế thừa cảnh báo từ router. [Lockfile của thư viện redirect](../../../FE_TemplateLandingPage/package-lock.json#L2449) và [router](../../../FE_TemplateLandingPage/package-lock.json#L3392). [Ứng dụng dùng BrowserRouter](../../../FE_TemplateLandingPage/src/main.jsx#L10). Các cảnh báo liên quan [SSR](https://github.com/advisories/GHSA-2rq8-3rm6-2w8f), [Framework Mode](https://github.com/advisories/GHSA-qhgm-jj2j-75wj) và [xử lý redirect của Node](https://github.com/advisories/GHSA-mrwp-f3q8-3g9p). Chưa xác nhận đường chạy bị ảnh hưởng trên SPA. Đề xuất nâng router và router-dom lên ít nhất 7.18.5, follow-redirects lên ít nhất 1.16.2, cài sạch và chạy lại audit, test, build và deep link.
- [Guestbook API, dòng 65–98](../../../BE/src/Presentation/APIs/Interactions/InteractionApi.cs#L65) có gửi và đọc. [Repository, dòng 21–32](../../../BE/src/Persistence/Repositories/GuestbookRepository.cs#L21) lọc theo phiên bản. Chưa thấy thao tác ẩn riêng một lời chúc sai nội dung. Thêm quyền ẩn/khôi phục cho chủ site, giới hạn gửi theo site, lưu lịch sử. Kiểm tra người ngoài không xem được nội dung đã ẩn hay sửa site khác.

### 12. P2 · Portal có thể báo tải xong dù app nhúng bị lỗi

[ApplicationFrame.jsx, dòng 10–14 và 45–49](../../../FE_Portal/src/components/ApplicationFrame.jsx#L45) xóa lỗi khi iframe phát load. Theo [MDN về sự kiện iframe](https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/iframe#error_and_load_event_behavior), trình duyệt vẫn có thể phát load khi tải thất bại. Giữ thời gian chờ đến khi nhận tín hiệu sẵn sàng từ đúng origin và cửa sổ con. Kiểm tra app ngừng chạy, chặn nhúng, hết phiên, đổi workspace và quay lại. Khi lỗi, người dùng phải còn nút Thử lại hoặc Mở trực tiếp.

### 13. P2 · Reelmark cần quản lý yêu cầu và tải dần danh mục

- [Hộp thư, dòng 104–119](../../../FE_Reelmark/src/pages/AdminInquiriesPage.jsx#L104) có phân trang nhưng chưa thấy trạng thái xử lý, người phụ trách, lọc yêu cầu mới hoặc lịch sử liên hệ. Thêm trạng thái mới, đang xử lý, đã đóng và chống hai nhân viên nhận cùng yêu cầu.
- [CatalogProvider.jsx, dòng 15–29](../../../FE_Reelmark/src/components/CatalogProvider.jsx#L15) đợi toàn bộ [các trang 100 sản phẩm](../../../BE/src/Persistence/Repositories/Reelmark/ReelmarkStore.cs#L17) trước khi hiển thị. Lỗi ở một trang sau xóa cả kết quả đã tải. Hiển thị trang đầu sớm, giữ danh sách khi lỗi và cho tải lại trang còn thiếu. Thử 201 sản phẩm và làm trang 3 chậm hoặc lỗi.

### 14. P2 · Kiểm tra vận hành trước khi mở

- [render.yaml, dòng 40](../../../render.yaml#L40) kiểm tra [Gateway live](../../../BE/src/Gateway/Program.cs#L77), có thể xanh khi backend mất kết nối. Theo dõi thêm [ready xuyên qua Gateway](../../../BE/src/Gateway/appsettings.json#L10) tới [DB](../../../BE/src/API/Program.cs#L283). Bản [render-free](../../../render-free.yaml#L8) đã dùng ready.
- Đo trên thiết bị và mạng thật. Bundle JS chính Landing khoảng 1.743 kB trước gzip, Quoting 1.051 kB. Khối ThreeStageCanvas của PhotoPrint 530 kB. Đây là cảnh báo kích thước, chưa đo tốc độ trên máy khách thật.
- Trước khi dùng dữ liệu thật, diễn tập khôi phục DB và file, kiểm tra bucket ảnh riêng tư, thời hạn lưu ảnh bỏ dở, CORS của từng domain, HTTPS, cảnh báo lỗi và thanh toán sandbox. Xác nhận người trực xử lý đơn lỗi và quyền dừng từng app.

## Bằng chứng và giới hạn

Build solution đạt với 0 lỗi và 0 cảnh báo. **1.063 test .NET đạt**, gồm 963 test ngoài nhóm Integration (có 23 test kiến trúc) và 100 test tích hợp trên PostgreSQL 19 cục bộ. Kiểm tra kiến trúc frontend đạt. **568 test frontend và 10 build đạt.** NuGet không báo gói có vấn đề trong các nguồn đã kiểm tra, gồm dependency gián tiếp. npm audit chỉ kiểm tra dependency chạy thật. Chín app còn lại trả 0 cảnh báo trong phạm vi đó.

| App | Test FE đạt | Luồng đã chạy bằng Chromium |
|---|---:|---|
| HRM | 12 | Nộp hồ sơ tuyển dụng và kiểm tra hàng đợi |
| PhotoPrint | 15 | Đặt in, gửi album sau và tra cứu |
| Portal | 6 | Mở HRM đúng workspace |
| Quoting | 240 | Đăng ký, phân quyền, đổi công ty, xuất và tải PDF qua hai API |
| Reelmark | 86 | Chọn sản phẩm Quoting, gửi tư vấn, kiểm tra lại bằng API hộp thư |
| Restaurant | 3 | Đặt bàn và tra cứu sau xác nhận |
| Landing Page | 181 | Giữ bản nháp khách và tiếp tục sau đăng nhập |
| Tenant | 15 | Tạo workspace và thành viên |
| Travel | 4 | Giữ và hủy chỗ chưa thanh toán |
| VirtualFit | 6 | Đặt COD và tải lại trang tra cứu |

Playwright của repo đạt 26/26 trên hai cấu hình Chromium desktop và mobile, bao gồm Gateway. Reelmark được kiểm tra riêng ở 1440 và 390 px. Mobile là mô phỏng Chromium. Chưa chạy trên Safari hoặc điện thoại thật. API chạy ở Development với hai replica, DB riêng và kho file giả lập. Không thực hiện thanh toán thật, không kiểm tra hệ thống đang triển khai, chưa chạy tải lớn hay khôi phục bản sao lưu. Node 24.17.0, SDK .NET 11.0.100, test nhắm net10.0. Reelmark khai báo Node 22.x nên cần xác nhận lại trên môi trường đích. Không sửa mã sản phẩm hoặc triển khai.

[Xem kết quả đã lọc](audit-20261213/verification.txt). Để tái hiện, chạy từ thư mục gốc sau khi build. Script payroll.ps1 dùng PowerShell 7.6 và DLL Debug. Hai script .mjs dùng Gateway kiểm thử tại 127.0.0.1 cổng 54622 với tài khoản giả của VerificationSeed, có tạo workspace và đơn thử. Chỉ chạy trên DB dùng một lần. Script photo-reel.mjs cần Chromium của FE_Tenant và cổng 5182 trống. Đây là kịch bản ghi nhận hành vi hiện tại. Khi sửa, chuyển các kết quả mong đợi ở trên thành kiểm thử hồi quy có assertion trong bộ test chính.

## Thứ tự nghiệm thu

1. Sửa HRM và VirtualFit. Chạy lại các ca âm, kiểm tra sổ kho, bảng công và phiếu lương. Không mở luồng chi lương hoặc giao đơn trả trước khi còn sai lệch.
2. Che log, thu hồi phiên, sửa PhotoPrint và Quoting, tách seed demo. Kiểm thử bằng hai tài khoản và hai workspace, mô phỏng mất mạng và thao tác đồng thời.
3. Chốt quy trình xử lý hủy và hoàn tiền với người vận hành. Chạy thử giới hạn từng app với dữ liệu đã duyệt, có người đối soát và phương án dừng. Mở rộng sau khi kiểm tra được các tiêu chí của app đó.
