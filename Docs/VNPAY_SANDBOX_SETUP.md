# Bật thanh toán VNPAY Sandbox

Unity hiện gửi yêu cầu tới Edge Function `vnpay-topup` khi đã đăng nhập Supabase. Năm gói 20.000 / 50.000 / 100.000 / 200.000 / 500.000 đ lần lượt cấp 100 / 250 / 500 / 1.000 / 2.500 kim cương. QR mở trang thanh toán VNPAY Sandbox của đơn trên điện thoại. Có thể dùng nút **Mở trang thanh toán** để thử trên cùng máy. [Đặc tả VNPAY PAY](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html)

## Cài trên Supabase hiện có

1. Đăng ký [VNPAY Merchant Sandbox](https://sandbox.vnpayment.vn/devreg) và lấy `vnp_TmnCode` cùng `vnp_HashSecret` từ thông tin tích hợp. Bản này dùng endpoint Sandbox cố định.
2. Áp dụng [migration thanh toán](../supabase/migrations/202612140003_vnpay_topups.sql) một lần trên project Supabase đã có `wallets` và `wallet_ledger`. Với project đã chạy migration cũ qua SQL Editor, mở và chạy đúng file migration thanh toán, hoặc đồng bộ lịch sử migration trước khi dùng CLI để áp dụng migration.
3. Trong Supabase Edge Function Secrets của đúng project, lưu `VNPAY_TMN_CODE` và `VNPAY_HASH_SECRET`. `SUPABASE_URL`, `SUPABASE_ANON_KEY`, `SUPABASE_SERVICE_ROLE_KEY` được cấp cho Edge Function trên Supabase. Unity sử dụng phiên người chơi và publishable key đã cấu hình trong project. [Supabase Edge Function Secrets](https://supabase.com/docs/guides/functions/secrets)
4. Deploy từ thư mục dự án bằng `supabase functions deploy vnpay-topup --project-ref <PROJECT_REF>`. [Cấu hình function](../supabase/config.toml) cho phép VNPAY gọi callback công khai. Backend xác minh JWT cho `create` và `status`, chữ ký VNPAY cho `ipn` và `return`.
5. Đăng ký **IPN URL** của merchant Sandbox là `https://<PROJECT_REF>.supabase.co/functions/v1/vnpay-topup/ipn`. **Return URL** được backend ký theo đơn và trỏ tới `https://<PROJECT_REF>.supabase.co/functions/v1/vnpay-topup/return`. Trong cấu hình merchant, cho phép Return URL này nếu merchant yêu cầu đăng ký trước. Kiểm tra IPN có thể nhận GET qua HTTPS từ VNPAY. [Hướng dẫn cài đặt IPN](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html)

## Chạy thử trong Unity

1. Vào **MainMenu**, đăng nhập Supabase với tài khoản test rồi mở **Shop → `+`**. Chọn gói, đối chiếu số tiền và kim cương trên màn hình xác nhận, sau đó xác nhận để hiện QR.
2. Quét QR bằng camera điện thoại để mở đơn VNPAY Sandbox, hoặc mở trang ngay trên máy. Dùng phương thức và [thẻ kiểm thử VNPAY](https://sandbox.vnpayment.vn/apis/vnpay-demo/) nếu được hỗ trợ trong merchant. Bấm **Kiểm tra thanh toán** để kiểm tra ngay hoặc để Shop tự hỏi trạng thái trong lúc chờ.
3. Áp dụng [migration thời hạn QR](../supabase/migrations/202612140004_vnpay_qr_two_minutes.sql) để các đơn mới hết hạn sau 2 phút. Unity hiển thị thời gian còn lại theo hạn của đơn và có nút **Lưu ảnh QR**. Nếu thanh toán hợp lệ được VNPAY xác nhận, đơn thành `credited`, số dư `wallets.gems` tăng đúng số lượng gói và `wallet_ledger` có đúng một dòng `vnpay_sandbox_topup` gắn với ID đơn.
4. Thử gửi lại IPN của chính giao dịch Sandbox và đối chiếu ledger. IPN lặp sẽ phản hồi đã xử lý. Thử đóng game trước khi hoàn tất giao dịch, rồi đăng nhập lại để kiểm tra ví. Trang VNPAY chuyển hướng người chơi quay về chỉ hiển thị trạng thái đã xác nhận. Việc ghi ví diễn ra theo IPN hoặc kết quả `querydr` đã được xác minh. [API tra cứu `querydr`](https://sandbox.vnpayment.vn/apis/docs/truy-van-hoan-tien/querydr%26refund.html)

Backend ưu tiên IPN để hoàn tất đơn ngay cả khi Unity đã đóng. Nếu IPN trễ, lần kiểm tra trạng thái của tài khoản sở hữu đơn có thể truy vấn `querydr` với giới hạn tần suất. Các ca cần đối soát giữ mã đơn để tra trong `vnpay_topup_orders`. Luồng này chưa bật lịch `querydr` nền cho các đơn đã đóng game và đồng thời mất IPN.
