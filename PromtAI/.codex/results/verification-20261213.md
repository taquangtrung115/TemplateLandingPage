# OnePortal • Đối chiếu sau sửa ngày 13/12/2026

Bản kiểm tra ban đầu [evaluate.md](evaluate.md) áp dụng cho `d0f9f90`. Các thay đổi dưới đây nằm trong [commit 1a2c6ea](https://github.com/taquangtrung115/TemplateLandingPage/commit/1a2c6ea6bd2ea76e529d969115f5b377cabc646e) trên `master`. Kiểm thử ghi dữ liệu chạy với tài khoản giả, kho file thử và PostgreSQL cục bộ.

## Kiểm thử trước phát hành

- Backend qua 1.066 test, gồm 23 kiểm tra kiến trúc. Build không có lỗi hay cảnh báo. EF xác nhận model khớp migration. Đã chạy hai migration `ProductionSafeguards` và `TravelRefundAmount` trên PostgreSQL thử, chạy lại bộ khởi tạo Release không còn migration chờ.
- Cả 10 frontend build thành công, qua 568 test và kiểm tra kiến trúc. Landing Page qua cài sạch và npm audit thư viện runtime với 0 cảnh báo.
- Playwright qua 26 kịch bản desktop và mobile. Kiểm tra thêm Portal với phản hồi HTML rỗng và tải lại trên cả hai kích thước. Reelmark gửi yêu cầu có sản phẩm đúng tại chiều rộng 390 và 1.440 px.
- [Kết quả backend](fixes-20261213/test3.log) · [Trình duyệt](fixes-20261213/e2e.log) · [Khôi phục iframe](fixes-20261213/portaltest.log)

## Đối chiếu nghiệp vụ

| Phạm vi | Kết quả và cách nghiệm thu |
|---|---|
| HRM | 23h–1h của hai ngày thường trong ví dụ audit cho 4 giờ quy đổi và cộng 400.000 đồng. Tách ngày lễ và ngày nghỉ lúc 0h. Quy giờ vào kỳ bắt đầu. Chặn duyệt hoặc chi nếu khoản tăng ca âm. |
| VirtualFit | Hai phương thức trả trước bị chặn giao khi chưa xác nhận thu tiền. COD giữ luồng riêng. Mặc định giữ hàng 60 phút cho đơn trả trước mới, quét mỗi phút khi API đang chạy. Có thể đặt `VirtualFit__HoldMinutes` từ 1 đến 10.080 phút. Chờ xác minh thì tạm dừng hết hạn. Báo đã chuyển tiền sau khi hết hạn dẫn đến đối soát và chờ hoàn sau khi xác minh, không mở lại đơn. |
| Gateway và tra cứu | Kiểm tra thành công và sai số điện thoại trên PhotoPrint, VirtualFit. Log Gateway và hai API cục bộ không có cặp thông tin thử. Chuyển tra cứu sang POST và giảm log chuyển tiếp. |
| PhotoPrint | Lưu kích thước ảnh từ tệp theo workspace, kiểm tra tồn tại trước khi đặt. Ảnh 1×1 gửi kèm kích thước giả bị giữ kiểm tra. Hai yêu cầu đồng thời cùng mã đặt trả cùng một đơn. |
| Quoting | Hai bản cùng đọc giá 25.000. Lưu 48.000 ở A, B gửi bản cũ bị từ chối HTTP 409. Đọc lại vẫn 48.000. |
| Tenant | Sau đặt lại mật khẩu, phiên cũ bị từ chối và đăng nhập mới thành công. |
| Restaurant và VirtualFit | Tạo mới với cấu hình mặc định có hồ sơ nhà hàng, không có lịch đặt bàn hoặc sản phẩm, đơn và thanh toán VirtualFit mẫu. |
| Travel | Hủy trước khởi hành theo quyền, ghi phí và lý do, trả chỗ, kiểm tra danh sách khách và đối soát. Thử webhook trùng và khoản phát sinh sau hoàn. |
| Landing Page | Chủ site hoặc admin có thể ẩn và hiện lời chúc. Khách không xem được lời bị ẩn, người ngoài không sửa được. Giới hạn gửi theo workspace và địa chỉ kết nối. |
| Portal | Chỉ xác nhận khi có phản hồi đúng cửa sổ, nguồn và mã kiểm tra. Sau 10 giây có thể thử lại hoặc mở trực tiếp. |
| Reelmark | Có thể lọc, nhận, trả, đóng và mở lại yêu cầu. Lượt nhận với phiên bản cũ bị từ chối. Danh mục tải từng trang, giữ dữ liệu khi tải trang sau gặp lỗi. |

## Giới hạn vận hành

- Nghiệp vụ hoàn tiền ở Travel và VirtualFit ghi nhận giao dịch ngoài hệ thống. Không có lệnh chuyển tiền tự động. Phí hủy Travel do quản trị viên nhập theo chính sách thực tế.
- Không tự sửa bảng lương cũ, xóa dữ liệu mẫu cũ hoặc đặt lại hạn cho đơn cũ. Ảnh trong giỏ PhotoPrint tải trước khi có metadata có thể cần tải lại. Nên tải mới tab trước khi thử các API đã đổi.
- Chưa đối soát giao dịch ngân hàng thật, kiểm toán lại log lịch sử, xác nhận quy định tính lương của từng đơn vị hay diễn tập khôi phục dữ liệu production. Cần kiểm tra các mục này trước khi sử dụng dữ liệu thật.

## Kiểm tra production lúc 12h38, giờ Việt Nam

- Git xác nhận `master` trên origin và bản cục bộ đều là `1a2c6ea`. Render báo `live` cho lần triển khai `dep-dcf2sn7b9u1s73c83mpg`. Log ghi nhận hai migration và tiến trình API đã khởi động. [Readiness](https://templatelandingpage.onrender.com/health/ready) trả 200 trong Chromium. Truy vấn PowerShell trực tiếp nhận trang xác minh Cloudflare 403. Cấu hình health check của dịch vụ Render hiện hữu chưa đặt đường dẫn riêng, thay đổi trong render.yaml dành cho Gateway.
- Cả 10 deployment Vercel cho cùng commit đều READY. Chromium mở các trang công khai với HTTP 200, nhận bundle mới và giao diện hiển thị, không phát hiện lỗi JavaScript trong thời gian kiểm tra. [Portal nhúng Tenant](https://oneportal-workspace.vercel.app/platform) phản hồi sau khi tải. [Nhóm 1](fixes-20261213/prod-first.log) · [Nhóm 2](fixes-20261213/prod-last.log).
- Các thao tác đăng nhập, ghi đơn, thay đổi quyền và thanh toán chỉ được kiểm thử ở môi trường cục bộ. Khi triển khai, log có một số yêu cầu bị hủy trước khi phiên bản mới khởi động. Chưa xác định nguyên nhân từng yêu cầu.

[oneportal-travel](https://oneportal-travel.vercel.app/) · [oneportal-hrm](https://oneportal-hrm.vercel.app/) · [template-landing-page](https://template-landing-page-pied.vercel.app/) · [oneportal-reelmark](https://oneportal-reelmark.vercel.app/) · [photoprint-oneportal](https://photoprint-oneportal.vercel.app/) · [oneportal-workspace](https://oneportal-workspace.vercel.app/) · [virtual-fit](https://virtual-fit-rosy.vercel.app/) · [oneportal-restaurant](https://oneportal-restaurant.vercel.app/) · [quoting](https://quoting-beta.vercel.app/) · [tenant](https://tenant-seven-beta.vercel.app/)
