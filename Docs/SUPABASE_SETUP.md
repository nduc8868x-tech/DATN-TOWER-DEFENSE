# Nối Supabase với Unity

**Trạng thái:** Hai migration profile và game-data đã chạy trong Supabase ngày 12/12/2026. Auth/profile và phần lớn API game đã có trong repo; chưa xác nhận Unity Play Mode.

## 1. Cấu hình project

1. Mở Project Settings → API, lấy Project URL và Publishable key. Chỉ publishable/anon key được đóng gói trong Unity; không dùng secret/service-role key hoặc database password.
2. Điền URL và key vào `Assets/Resources/SupabaseProjectConfig.json`.
3. Migration `supabase/migrations/202612110001_profiles.sql` đã chạy. Dashboard trước đó trả `Success. No rows returned`.
4. Đã chạy `supabase/migrations/202612120002_game_data.sql` trong SQL Editor với **Run and enable RLS**; kết quả `Success. No rows returned` (12/12/2026). Không chạy lại migration thủ công trừ khi cần khôi phục project mới. Migration tạo shop, ví/kho, campaign, ranked schema, bạn bè/chat, presence và live content.
5. Bật Email confirmations. Chỉnh email template xác minh/khôi phục để gửi OTP `{{ .Token }}` thay vì chỉ link; cấu hình SMTP riêng trước khi phát hành.
6. Tạo tài khoản email thật để thử. Trigger sẽ tạo profile và ví khởi đầu cho tài khoản mới.

## Một phiên game trên mỗi tài khoản

Ngày 14/12/2026 đã áp dụng [migration khóa phiên game](../supabase/migrations/202612140006_single_game_session.sql) trên project DATN Tower Defense bằng Supabase SQL Editor và triển khai lại Edge Function `vnpay-topup`. Dùng bản Unity có kiểm tra phiên khi thử đăng nhập bằng email. Migration bật kiểm tra phiên trên Data API, nên bản Unity cũ không còn truy cập dữ liệu cloud sau khi cập nhật.

Khi đăng nhập bằng email, thiết bị đầu tiên giữ phiên. Thiết bị thứ hai được báo tài khoản đang sử dụng. Game kiểm tra lại phiên mỗi 20 giây. Đăng xuất giải phóng phiên ngay khi máy chủ nhận yêu cầu. Nếu tắt game đột ngột hoặc mất mạng, phiên hết hạn sau 90 giây kể từ lần xác nhận cuối. Tài khoản demo local nằm ngoài cơ chế này.

Sau khi triển khai, mở hai máy với cùng email và kiểm tra máy thứ hai bị từ chối. Đăng xuất trên máy đầu và thử đăng nhập lại trên máy thứ hai. Lặp lại bằng cách tắt máy đầu đột ngột rồi đợi phiên hết hạn. Kiểm tra luồng quên mật khẩu và mở Shop trên bản cập nhật.

## 2. Đã nối trong Unity

- Email đăng ký/xác minh, đăng nhập, khôi phục/đổi mật khẩu và đăng xuất qua Supabase Auth.
- Profile tải tên/avatar/cooldown từ DB; đổi tên và avatar catalog dùng RPC.
- Tiến trình PvE/history được tải khi đăng nhập; run mới được đồng bộ lên DB. Đây là client-reported save, không phải kết quả chống gian lận.
- Shop tải giá từ catalog cloud, tải ví/kho/trang bị và gọi RPC khi mua, dùng hoặc trang bị. Top-up online chưa cho cộng tiền; thanh toán chưa tích hợp.
- Doanh trại tải danh sách bạn bè và tin nhắn world/direct khi đăng nhập; gửi tin nhắn và mở direct chat qua RPC.
- `admin / 123456` chỉ là tài khoản preview local khi Supabase chưa được cấu hình. Nó không tạo tài khoản/seed DB.
- Access/refresh token chỉ nằm trong bộ nhớ đến khi đóng app; secure storage qua lần khởi động chưa làm.

## 3. Chưa hoàn tất / giới hạn

- UI quản lý lời mời kết bạn, tìm/thêm bạn, report và moderation chưa hoàn chỉnh dù các RPC nền đã có.
- Avatar tự tải lên chưa dùng Supabase Storage; chỉ avatar ID catalog được đồng bộ.
- `record_ranked_result` chỉ cấp quyền `service_role`. Unity client không thể gọi để sửa Elo; chưa có Edge Function/server authority xác minh Photon match, nên kết quả ranked/Elo online chưa bật.
- Chưa migrate số dư/vật phẩm local vào tài khoản. Ví demo hiện tại không được upload/cộng tự động.
- Cloud save chiến dịch do client báo; chỉ dùng đồng bộ cá nhân, không trao thưởng cạnh tranh.
- Cần cấu hình email OTP/SMTP, rồi thử Unity bằng hai tài khoản. Chưa chạy Play Mode/build trong lượt triển khai này.

## 4. Bảo mật

Publishable key là public và được giới hạn bằng RLS. Secret/service-role key chỉ ở môi trường server kín. Nếu đã dán secret hoặc mật khẩu DB vào chat/log, hãy rotate/revoke chúng trong Dashboard. RLS phải bật cho mọi bảng exposed. Xem [Supabase RLS](https://supabase.com/docs/guides/database/postgres/row-level-security) và [password-based Auth](https://supabase.com/docs/guides/auth/passwords).
