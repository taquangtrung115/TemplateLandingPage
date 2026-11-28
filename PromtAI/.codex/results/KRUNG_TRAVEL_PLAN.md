# Kế hoạch Krung Travel trên OnePortal

## Phạm vi đã chốt

Mỗi tenant quản lý catalog, nhân sự, lịch, đơn đặt chỗ, cấu hình thanh toán và kênh hỗ trợ riêng. Travel là ứng dụng cài theo tenant. Khách mở storefront độc lập. Điều hành truy cập qua FE_Portal bằng quyền quản trị Travel của tenant.

Tour ghép bán theo chuyến cố định, sức chứa và HDV đã phân công. Tour riêng dùng khung ngày khởi hành đã mở và cho phép chọn một HDV đủ điều kiện. Thanh toán toàn bộ bằng MoMo hoặc VietQR qua payOS, dùng VND. Khách có thể đặt không cần tài khoản và giữ mã tra cứu bí mật. Hỗ trợ qua liên kết Zalo OA, Facebook Page hoặc Messenger, hotline/email và ticket nội bộ.

## Giao diện và hành trình khách

- Sản phẩm giúp du khách xem chuyến đi, chọn lịch và nhận xác nhận thanh toán, đồng thời giúp hãng tour quản lý lịch HDV và chỗ.
- Hình ảnh mang màu nắng cuối ngày và sắc đào Bangkok từ prompt. Giữ ảnh tràn khung, ba khung mở đầu, chuyển cảnh nhẹ, nút chọn slide và tìm kiếm điểm đến/ngày/số người.
- Tìm kiếm theo tên, điểm đến, nội địa/quốc tế và loại chuyến. Thẻ tour có ảnh thật, số ngày, loại tour và giá.
- Chi tiết tour hiển thị điểm tập trung, ngày/giờ địa phương, số chỗ, HDV và lịch trình theo ngày. Phần khách sạn trong prompt trở thành nội dung bao gồm của tour khi phù hợp.
- Bước đặt hiển thị lại lịch trình và tổng tiền, hiển thị hạn giữ chỗ, chọn cổng, quay về trang tra cứu. Khách có thể kiểm tra trạng thái và gửi ticket.
- Điều hành có catalog, chuyến khởi hành, hồ sơ HDV, lịch bận và lịch đã nhận, booking, thanh toán, ticket và cấu hình liên hệ. Trang vận hành ưu tiên đọc được trạng thái và thao tác bàn phím. Hoạt ảnh storefront tôn trọng reduced motion.

## Nhóm triển khai BE

| Nhóm | Mô hình và hợp đồng |
| --- | --- |
| Catalog | TravelTour lưu miền, giá VND, ảnh, múi giờ, loại hình, số ngày và danh sách hoạt động có ngày/giờ địa phương. Search phân trang và chỉ trả tour/chuyến có thể hiển thị. |
| Điều hành lịch | TravelDeparture lưu UTC, sức chứa, HDV đã phân công nếu là tour ghép. TravelGuide có thông tin công khai và danh sách tour đủ điều kiện. TravelGuideBlock lưu khoảng không nhận lịch. Lịch riêng của HDV chỉ hiển thị cho điều hành. |
| Giữ chỗ | TravelBooking lưu mã, hash mã tra cứu, số khách, HDV, tổng tiền và snapshot lịch trình. Mỗi booking giữ 15 phút. Tour ghép đếm sức chứa đang giữ/đã xác nhận. Tour riêng dùng cả chuyến và một HDV. |
| Thanh toán | TravelPayment lưu provider, mã yêu cầu, link nếu có, trạng thái và mã giao dịch. Khởi tạo lưu tham chiếu DB trước khi gọi provider. Webhook xác thực chữ ký và đối chiếu đúng tenant, giao dịch, số tiền. Khoản đến sau hạn vào hàng chờ điều hành. |
| Hỗ trợ | TravelSettings lưu liên kết công khai có kiểm tra host. TravelTicket lưu nội dung khách, trạng thái và phản hồi. |
| Multi-tenant | Dùng middleware OnePortal, ApplicationDbContext, global filters, khóa ngoại có TenantId, Minimal APIs chuyển MediatR. Migration EF trong schema travel, bật RLS cho bảng Travel để giới hạn Data API. |

Mọi thao tác thay đổi lịch, sức chứa và booking khóa theo tenant trong transaction PostgreSQL, đọc lại trạng thái rồi ghi. Khoảng thời gian nửa mở [bắt đầu, kết thúc), có thể áp dụng buffer giữa hai chuyến. Hướng dẫn viên của chuyến ghép đã phân công được giữ xuyên suốt chuyến. Chặn giao lịch với tour ghép khác, lịch nghỉ và các booking tour riêng còn hiệu lực. Preview chỉ có giá trị đọc, giữ chỗ mới xác nhận khả năng đặt. Sau khi booking có khách, chỉnh sửa lịch phải giữ được các điều kiện đã cam kết. Quy mô lớn có thể phân tách khóa theo HDV/chuyến và giữ thứ tự lấy khóa cố định.

Luồng trạng thái khách gồm giữ chỗ, đã xác nhận, hết hạn và đã hủy. Luồng tiền có chờ, đã nhận và cần đối soát. Return URL chỉ mở lại trạng thái. MoMo IPN và payOS webhook là đường xác nhận chính. Cần xác thực trên sandbox/merchant, chạy đối soát định kỳ, hỗ trợ hoàn tiền và cảnh báo lỗi trước khi mở bán thật. Hoãn điều chỉnh đặt cọc, đa tiền tệ và đồng bộ hội thoại cho đến khi có chính sách và quyền của nhà cung cấp.

## Seed và media

- Seed theo phiên bản và tenant. Seed mặc định tạo cấu hình hãng. Catalog minh họa chỉ cấp tenant demo `krung-travel`, gồm tour Việt Nam, Thái Lan, Nhật Bản, Singapore và Indonesia.
- Bao phủ tour trong ngày/nhiều ngày, tour ghép/tour riêng, lịch trống/đã kín, phân công cố định, lịch nghỉ và lịch giao nhau. Dữ liệu tài chính, hồ sơ HDV và ticket mẫu dùng thông tin giả.
- Tải ảnh có quyền tái sử dụng từ Wikimedia Commons. Tạo bản WebP kích thước phù hợp, gắn nguồn/tác giả/giấy phép và đánh dấu resize/crop. Không dùng ảnh làm minh chứng cho dịch vụ cụ thể chưa kiểm chứng.
- Seed demo ghi mốc lịch tương đối và công cụ tạo lại khi cần chạy demo mới. Cơ sở dữ liệu thật chỉ nhận catalog do hãng duyệt.

## Các bước giao hàng và tiêu chí kiểm tra

1. App registry, routing Gateway/API, model/schema, quyền quản trị, seed và nguồn ảnh. Kiểm tra cài Travel cho hai tenant, chạy lại seed và xem tenant A không đọc được dữ liệu tenant B.
2. Storefront, tìm kiếm, tour detail và lịch trình; trang điều hành catalog/chuyến/HDV. Kiểm tra ảnh và nội dung tại màn hình điện thoại, deep link và lịch địa phương.
3. Lịch HDV, giữ chỗ có idempotency, snapshot và hết hạn. Kiểm tra hai khách tranh cùng ghế cuối hoặc cùng HDV, xung đột biên giờ, sự kiện hết hạn và giá thay đổi.
4. Tạo link MoMo/payOS, xử lý callback, đối soát trạng thái và ticket/liên hệ. Kiểm tra chữ ký sai, sai tiền, webhook trùng, thanh toán đến sau hạn và redirect khi chưa nhận webhook.
5. Build solution, kiểm tra architecture và EF model, chạy test FE/BE, chạy browser từ storefront đến booking, xác minh bằng PostgreSQL riêng. Sau đó chạy giao dịch sandbox theo từng tenant trước khi cấu hình production.

Nhìn từ góc độ thiết kế hệ thống, phần quyết định chất lượng là giữ đồng nhất giữa chỗ, lịch HDV và khoản tiền khi các sự kiện đến trùng hoặc sai thứ tự. Mọi màn hình availability và checkout dùng chung quy tắc phía BE. Khi tiền về sau hạn, điều hành thấy khoản đã nhận và có đường xử lý riêng, tránh xác nhận một chuyến đã giao cho khách khác.

## Tài liệu tích hợp

- [MoMo captureWallet](https://developers.momo.vn/v3/vi/docs/payment/api/wallet/onetime/) và [MoMo IPN](https://developers.momo.vn/v3/docs/payment/api/result-handling/notification/)
- [payOS API](https://payos.vn/docs/api/) và [chữ ký webhook payOS](https://payos.vn/docs/tich-hop-webhook/kiem-tra-du-lieu-voi-signature/)
- [Zalo Official Account](https://developers.zalo.me/docs) và [Meta Messenger](https://developers.facebook.com/docs/messenger-platform/marketing-messages)
- [PostgreSQL explicit locking](https://www.postgresql.org/docs/current/explicit-locking.html) và [Supabase Data API security](https://supabase.com/docs/guides/api/securing-your-api)
