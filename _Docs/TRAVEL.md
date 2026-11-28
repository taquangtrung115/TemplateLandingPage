# Vận hành Krung Travel

## Bật ứng dụng

Travel dùng `FE_Travel` và BE OnePortal. Migration `AddTravelModuleSchema` tạo schema `travel`, bật RLS và đăng ký app. Chạy theo quy trình migration EF của OnePortal với connection dành cho migration. Cấu hình hiện tại sử dụng role backend sở hữu các bảng Travel. Hạ tầng dùng role runtime riêng cần cấp quyền và policy RLS riêng cho role đó. Giữ schema Travel ngoài danh sách schema của Supabase Data API.

1. Sau khi áp dụng migration, mở FE_Tenant bằng tài khoản Platform Admin và bật ứng dụng **Travel** cho tenant. Gán thành viên vai trò **Admin** trong workspace Travel.
2. Tenant có key `krung-travel` nhận catalog minh họa gồm 8 tour, 16 chuyến, 6 HDV, một khoảng nghỉ và dữ liệu mẫu cho booking, thanh toán, ticket. Các tenant khác nhận cấu hình liên hệ ban đầu. Dùng tên tenant khác cho hãng thật.
3. Mở trang bán tour ở `/t/{tenantKey}/` trên origin FE_Travel. Quản trị trực tiếp ở `/t/{tenantKey}/admin` hoặc trong FE_Portal ở `/t/{tenantKey}/travel/admin`.
4. Seed ngày chạy tương đối với ngày khởi tạo. Điều hành thêm các chuyến mới trong màn **Chuyến khởi hành** khi lịch mẫu đã qua.

## Chạy frontend

```powershell
cd FE_Travel
npm ci
npm run dev
```

Vite mặc định dùng cổng `5179` và proxy qua Gateway `http://127.0.0.1:54612`. Có thể đặt `ONEPORTAL_API_PROXY_TARGET` khi chạy Gateway trên cổng khác. Dùng `npm run build` và `npm test` để xác thực bản frontend.

Khi triển khai, cấu hình root `FE_Travel`, output `dist`, đặt `VITE_API_BASE_URL=https://<gateway>/api/v1` và `VITE_PORTAL_ORIGIN=https://<portal>`. Trong FE_Portal, đặt `VITE_TRAVEL_ORIGIN=https://<travel>`. Thêm origin Travel vào danh sách CORS của Gateway và cập nhật `frame-ancestors` trong `FE_Travel/vercel.json` nếu Portal dùng domain khác. FE build chỉ nhận cấu hình công khai.

## MoMo và VietQR qua payOS

Mỗi hãng dùng một bộ tài khoản merchant riêng. Đặt các cấu hình dưới đây trên **BE**, thay `<tenantKey>` bằng key chính xác trong OnePortal.

| Biến môi trường BE | Giá trị |
| --- | --- |
| `Travel__Merchants__<tenantKey>__FrontendOrigin` | Origin FE Travel. Ví dụ `https://travel.example.vn`. |
| `Travel__Merchants__<tenantKey>__GatewayOrigin` | Origin Gateway có HTTPS nhận callback. |
| `Travel__Merchants__<tenantKey>__momo__PartnerCode` | Mã đối tác trên MoMo Business hoặc thông tin merchant sandbox. |
| `Travel__Merchants__<tenantKey>__momo__AccessKey` | Access key của hồ sơ tích hợp MoMo. |
| `Travel__Merchants__<tenantKey>__momo__SecretKey` | Secret dùng ký yêu cầu và xác thực IPN. |
| `Travel__Merchants__<tenantKey>__momo__Sandbox` | Mặc định `true`. Chuyển `false` sau khi nghiệm thu cổng thật. |
| `Travel__Merchants__<tenantKey>__payos__ClientId` | Client ID tại **Kênh thanh toán** trong dashboard payOS. |
| `Travel__Merchants__<tenantKey>__payos__ApiKey` | API key của kênh tiền vào. |
| `Travel__Merchants__<tenantKey>__payos__ChecksumKey` | Checksum key của kênh tiền vào. |

MoMo nhận ipnUrl khi tạo giao dịch. Với payOS, đăng ký URL `https://<gateway>/t/<tenantKey>/api/v1/travel/payments/webhooks/payos` tại dashboard của kênh. Booking lưu tham chiếu trước khi mở checkout. Trang quay về đọc trạng thái từ BE. Một lần giữ chỗ mở được một giao dịch theo một cổng. MoMo hiển thị cho khoản từ 1.000 đến 50.000.000 VND theo giới hạn của MoMo Wallet API. Thời gian giữ chỗ là 15 phút, hoặc đến lúc khởi hành nếu chuyến gần hơn. Trước khi gỡ ứng dụng hoặc thay thông tin merchant, xử lý các giao dịch đang chờ bằng bảng quản trị và dashboard của cổng thanh toán.

Bảng quản trị thanh toán hiển thị mã để đối chiếu trên portal nhà cung cấp. Giao dịch đến muộn, thiếu tiền đã hết hạn hoặc nhận quá số tiền được điều hành xử lý. Chức năng ghi nhận hoàn tiền lưu lại kết quả đối soát của điều hành. Thao tác chuyển tiền hoàn diễn ra trên kênh merchant. Đối soát tự động định kỳ và thử thanh toán bằng tài khoản merchant cần thực hiện trước khi mở bán thật.

- [MoMo Wallet API](https://developers.momo.vn/v3/vi/docs/payment/api/wallet/onetime/)
- [MoMo IPN](https://developers.momo.vn/v3/docs/payment/api/result-handling/notification/)
- [payOS API](https://payos.vn/docs/api/)

## Liên hệ và hỗ trợ

Trong **Điều hành Travel → Cài đặt**, nhập liên kết Zalo OA, Facebook Page, Messenger, email, hotline và giờ hỗ trợ của từng hãng. Các nút công khai xuất hiện theo thông tin đã cấu hình. Khách có thể gửi ticket từ trang hỗ trợ hoặc từ booking. Điều hành đổi trạng thái và điền phản hồi. Khách dùng mã ticket và mã tra cứu bí mật để đọc phản hồi.

## Ảnh tour

Ảnh WebP nằm ở `FE_Travel/public/travel`, kèm `credits.json` ghi tác giả, URL trang ảnh và giấy phép. Khách có thể truy cập trang **Nguồn ảnh** trên storefront. `scripts/download-travel-media.py` tạo lại bộ ảnh từ các file ảnh đã chọn. Script dùng Python với `requests` và `Pillow`.
