# Kế hoạch tích hợp VNPAY Sandbox cho Shop

Phạm vi bản đồ án Unity PC là **một gói 100 kim cương giá 20.000 ₫**, mở bằng nút `+` cạnh số kim cương trong Shop. Khi VNPAY Sandbox xác nhận giao dịch hợp lệ, backend tự cộng 100 vào ví `gems` của tài khoản đã tạo đơn, kể cả khi người chơi đã đóng game. Giao diện ghi rõ **VNPAY Sandbox · Giao dịch thử nghiệm**. Bản này dùng thẻ test của VNPAY. [Đăng ký Merchant test](https://sandbox.vnpayment.vn/devreg) · [Thông tin thẻ test](https://sandbox.vnpayment.vn/apis/vnpay-demo/)

## Điểm tích hợp trong dự án

- [ShopScreenUi.cs](../Assets/_GAME/Scripts/UI/ShopScreenUi.cs) đã nối nút `+` vào `ShowTopup()`. Dùng popup đó để hiển thị một gói. Nút nạp khi thiếu kim cương và lối vào từ Doanh trại dùng chung luồng. Bấm `+` chỉ mở popup. Đơn được tạo khi bấm **Thanh toán qua VNPAY Sandbox**. Người chơi chưa đăng nhập thấy yêu cầu đăng nhập.
- [SupabaseAuthClient.cs](../Assets/_GAME/Scripts/UI/SupabaseAuthClient.cs) cung cấp phiên Supabase cho yêu cầu tạo đơn và tra cứu đơn. [ShopProgress.cs](../Assets/_GAME/Scripts/UI/ShopProgress.cs) đã có `RefreshCloud()` để đọc lại ví và cập nhật Shop sau khi đơn được xác nhận. Khi quay lại game, mở Shop hoặc đăng nhập lại, game lấy trạng thái đơn và số dư từ backend.
- [Migration game data](../supabase/migrations/202612120002_game_data.sql) đã có `wallets`, `wallet_ledger` và RLS. Thêm một migration thanh toán mới để lưu đơn và cộng vào ví hiện tại. Luồng online đi qua backend kể từ lúc tạo đơn đến lúc cập nhật ví.

## Luồng triển khai

1. **Tạo đơn.** Unity gửi mã gói và UUID của lần xác nhận tới Edge Function có xác thực. Server lấy `user_id` từ JWT đã xác thực. Server xác định giá 20.000 ₫ và 100 kim cương theo mã gói, rồi lưu các giá trị đó vào đơn. Dùng khóa duy nhất `(user_id, request_id)` để gửi lại cùng yêu cầu vẫn nhận đơn cũ. Với một tài khoản, hai lần bấm hoặc hai cửa sổ cùng mở ưu tiên dùng lại một đơn đang chờ còn hạn cho gói này. Bảo đảm quy tắc này ở DB trong thao tác tạo hoặc lấy đơn.
2. **Mở trang thanh toán.** Edge Function tạo URL HTTPS đã ký cho VNPAY Sandbox 2.1.0. Lưu `vnp_TxnRef`, thời điểm tạo gửi VNPAY và hạn hiệu lực. Truyền `vnp_Amount=2000000` theo quy tắc nhân 100 của VNPAY. Unity mở URL trong trình duyệt sau khi kiểm tra đúng host Sandbox. Popup hiển thị mã đơn, trạng thái, **Mở lại trang thanh toán** và **Kiểm tra trạng thái**. Chỉ cho mở lại khi đơn còn hiệu lực. [Đặc tả tạo URL VNPAY](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html)
3. **Nhận kết quả.** VNPAY gọi `GET` tới IPN công khai qua HTTPS. IPN xác minh chữ ký HMAC-SHA512 theo quy tắc VNPAY, `vnp_TmnCode`, mã đơn, số tiền, mã giao dịch và xem cả `vnp_ResponseCode` lẫn `vnp_TransactionStatus`. Chỉ nhánh thành công hợp lệ mới được gọi hàm cộng ví. `ReturnUrl` phục vụ trang kết quả trên trình duyệt. Trang có thể hướng dẫn quay lại game và hiển thị trạng thái đã được backend xác nhận nếu triển khai tra cứu an toàn. Unity chỉ hiện **Đã cộng 100 kim cương** khi đọc được trạng thái đã ghi nhận. [Đặc tả IPN VNPAY](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html) · [Cấu hình Edge Functions theo endpoint](https://supabase.com/docs/guides/functions/function-configuration)
4. **Cộng kim cương trong một transaction.** Hàm SQL chỉ cấp quyền thực thi cho backend. Khóa bản ghi đơn, đọc chủ đơn và số kim cương đã lưu, kiểm tra trùng theo đơn và mã giao dịch VNPAY, cập nhật `wallets` bằng phép cộng và ghi `wallet_ledger` với `delta=100`, `reason=vnpay_topup`, `reference_id` và `idempotency_key` gắn với UUID đơn. Đánh dấu `credited` trong cùng transaction. Khóa duy nhất cho mã giao dịch thành công theo môi trường và merchant chặn dùng cùng một giao dịch cho hai đơn. IPN phản hồi đã ghi nhận sau khi commit. Callback lặp trả mã đã xử lý theo đặc tả. Lỗi tạm thời trả mã cho phép VNPAY thử lại.
5. **Tra cứu và đối soát.** Unity đọc đơn qua API có đăng nhập, theo chủ đơn. Trong lúc popup mở, kiểm tra trạng thái theo chu kỳ ngắn trong thời gian hữu hạn. Kiểm tra lại khi game lấy lại tiêu điểm, mở Shop hoặc đăng nhập lại. Nếu IPN trễ hoặc mất, backend dùng `querydr` với giới hạn tần suất, theo lịch đối soát các đơn chưa chốt và khi người chơi yêu cầu kiểm tra lại theo thời gian chờ của server. Xác thực chữ ký phản hồi, đối chiếu đơn và số tiền, kiểm tra trạng thái thanh toán trước khi gọi cùng hàm cộng ví. Thành công của lời gọi `querydr` chỉ cho biết truy vấn thành công. Khi đó vẫn phải kiểm tra trạng thái giao dịch. [API truy vấn giao dịch VNPAY](https://sandbox.vnpayment.vn/apis/docs/truy-van-hoan-tien/querydr%26refund.html)

### Dữ liệu đơn và trạng thái

Đề xuất bảng `payment_orders` gồm UUID đơn, `user_id`, `request_id`, mã gói, số kim cương, số tiền VND, môi trường, mã merchant, `vnp_TxnRef`, mã giao dịch VNPAY, thời điểm tạo/hết hạn/cộng ví, trạng thái và lần đối soát gần nhất. Người chơi chỉ đọc thông tin cần thiết của đơn thuộc tài khoản mình. Các thao tác ghi đơn, xác nhận và sửa số dư dành cho backend. `vnp_HashSecret` và khóa đặc quyền Supabase nằm trong secrets của Edge Functions.

| Trạng thái | Ý nghĩa và hiển thị |
| --- | --- |
| `pending` | Đã tạo đơn, đang chờ thanh toán hoặc chờ VNPAY xác nhận. |
| `cancelled` / `failed` | VNPAY xác nhận hủy hoặc thất bại. Người chơi có thể tạo đơn mới. Đóng tab chỉ để đơn ở `pending`. |
| `expired` | Hết hạn mở link. Backend tiếp tục đối soát các đơn chưa chốt trong thời gian theo dõi. |
| `credited` | Đối soát hợp lệ và ví cùng lịch sử đã được ghi. Đây là trạng thái thành công của Shop. |
| `review` | Có mâu thuẫn về số tiền, mã giao dịch hoặc kết quả cần kiểm tra. Hiển thị mã đơn để tra cứu. |

Đề xuất hết hạn checkout sau **15 phút**, thử lại trạng thái trong game mỗi **3–5 giây** tối đa **1 phút** khi popup còn mở, và đối soát nền các đơn chưa chốt trong **24 giờ** với tần suất do backend kiểm soát. Xác minh các giá trị này với Sandbox khi triển khai. Hết thời gian chờ trên UI chỉ dừng việc kiểm tra liên tục. IPN hợp lệ gửi đến muộn vẫn được xử lý. Nếu VNPAY xác nhận khoản thanh toán hợp lệ thực hiện trong hạn sau khi giao diện đã báo hết hạn, vẫn cộng vào ví. Nếu chứng từ cho thấy giao dịch phát sinh ngoài hạn hoặc có dữ liệu mâu thuẫn, đưa vào `review`. Sự kiện thất bại đến sau `credited` được ghi nhận để đối soát, không làm lùi trạng thái.

## Tình huống thực tế và kết quả cần kiểm thử

| # | Tình huống | Kết quả mong đợi |
| --- | --- | --- |
| 1 | Bấm `+` xem gói rồi đóng popup | Chưa có đơn. Ví giữ nguyên. |
| 2 | Bấm thanh toán, mở VNPAY rồi bỏ ngang hoặc đóng tab | Đơn chờ đến hết hạn. Ví giữ nguyên. Mở lại cùng đơn được nếu còn hạn. |
| 3 | Bấm nút Hủy ở VNPAY | Return chỉ giúp quay lại game. Khi IPN hoặc truy vấn xác nhận hủy, đơn chuyển `cancelled`. Ví giữ nguyên. |
| 4 | Bấm `+` khi chưa đăng nhập | Hiện yêu cầu đăng nhập. Backend từ chối tạo đơn thiếu phiên hợp lệ. |
| 5 | Bấm Thanh toán liên tục | Backend trả lại một đơn đang chờ. UI khóa nút trong lúc gửi yêu cầu. |
| 6 | Cùng tài khoản tạo đơn từ hai máy | Cả hai nhận cùng đơn còn hiệu lực cho gói này. |
| 7 | Mất mạng khi gửi yêu cầu hoặc lúc backend đã tạo nhưng Unity chưa nhận phản hồi | Thử lại cùng UUID yêu cầu và nhận đúng đơn. |
| 8 | Không mở được trình duyệt hoặc VNPAY tạm gián đoạn | Giữ mã đơn và cho mở lại trang khi kết nối phục hồi nếu đơn còn hạn. |
| 9 | Sai OTP, thẻ bị khóa, không đủ số dư | Khi VNPAY xác nhận thất bại, ví giữ nguyên. UI cho tạo đơn mới. |
| 10 | Bỏ qua màn OTP đến quá hạn | Hết hạn mở link. Ví giữ nguyên nếu VNPAY chưa ghi nhận thanh toán hợp lệ. |
| 11 | Thanh toán thành công bình thường | Đơn `credited`, ví tăng đúng 100, sổ ví thêm đúng một dòng nạp. |
| 12 | Thanh toán xong rồi tắt game hoặc không quay lại từ trình duyệt | Backend vẫn xử lý IPN. Đăng nhập lại vào đúng tài khoản sẽ thấy ví đã tăng. |
| 13 | Trình duyệt quay về trước khi IPN tới | Hiện đang chờ xác nhận. Cập nhật khi backend ghi nhận xong. |
| 14 | IPN đến trước khi trình duyệt quay về | Ví được cộng ngay. Lần kiểm tra trạng thái tiếp theo thấy thành công. |
| 15 | IPN không tới hoặc gửi trễ | Đối soát `querydr` có thể hoàn tất đơn. Nếu VNPAY chưa xác minh được kết quả, UI giữ trạng thái chờ hoặc hết hạn theo thời điểm. |
| 16 | IPN lặp nhiều lần hoặc đến cùng lúc với `querydr` | Một lần cộng, một dòng ledger, cùng kết quả cuối `credited`. |
| 17 | Refresh hoặc mở lại nhiều lần trang kết quả VNPAY | Chỉ đọc kết quả. Số dư và sổ ví giữ nguyên sau lần ghi nhận đầu tiên. |
| 18 | IPN gửi tới sau khi hết hạn UI, nhưng VNPAY xác nhận đã trả trong hạn | Đơn vẫn được ghi nhận một lần sau khi đối chiếu chứng từ. |
| 19 | VNPAY báo thành công ngoài hạn hoặc trả dữ liệu mâu thuẫn | Đưa vào `review` để tra theo mã đơn. Ví giữ nguyên tới khi xác minh. |
| 20 | IPN thiếu/sai chữ ký, sai merchant hoặc sai mã đơn | Từ chối theo đặc tả. Ví và ledger giữ nguyên. |
| 21 | Kết quả có chữ ký hợp lệ nhưng lệch 20.000 ₫ | Đơn cần đối soát. Ví và ledger giữ nguyên. |
| 22 | Kết quả có mã phản hồi `00` nhưng trạng thái giao dịch chưa thành công | Chờ hoặc ghi thất bại theo trạng thái VNPAY. Ví giữ nguyên. |
| 23 | Cùng mã giao dịch VNPAY xuất hiện cho hai đơn | Giao dịch đã dùng không thể cấp kim cương cho đơn thứ hai. Đơn thứ hai cần đối soát. |
| 24 | Backend lỗi giữa lúc cập nhật ví, ledger và đơn | Rollback cả ba. IPN gửi lại hoặc đối soát có thể hoàn tất đúng một lần. |
| 25 | DB đã commit nhưng VNPAY không nhận được phản hồi IPN | Lần gửi lại trả đã xử lý. Số dư giữ kết quả của lần cộng trước. |
| 26 | Người chơi mua skin đúng lúc đơn nạp được xác nhận | Cập nhật ví đồng thời, số dư cuối bằng số dư đầu cộng 100 trừ giá món đã mua thành công. |
| 27 | Đăng xuất, đổi tài khoản hoặc token hết hạn trong khi đang ở trang thanh toán | Đơn luôn thuộc người tạo ban đầu. Tài khoản khác không đọc đơn và không nhận kim cương. UI bỏ phản hồi cũ khi phiên đổi. |
| 28 | Gửi lại mã gói sai hoặc gửi kèm giá, số kim cương, ID người dùng do client tự đặt | Backend dùng cấu hình gói và người dùng từ phiên. Gói không tồn tại bị từ chối. |
| 29 | VNPAY đã xác nhận nhưng Unity lỗi khi tải lại ví | Hiện đã xác nhận và đang đồng bộ số dư. Thử lại tải ví mà không tạo đơn mới. |
| 30 | Cố ý mua lần thứ hai sau khi đơn trước đã kết thúc | Tạo đơn mới với mã tham chiếu riêng. Mỗi giao dịch đúng điều kiện cộng 100. |
| 31 | Thanh toán thành công rồi phát sinh tranh chấp hoặc yêu cầu hoàn tiền | Tra theo mã đơn và ledger. Xử lý hoàn tiền/thu hồi kim cương là hạng mục riêng ngoài MVP Sandbox. |

## Thứ tự triển khai và nghiệm thu

1. **Chuẩn bị Sandbox.** Đăng ký merchant test, lấy `vnp_TmnCode` và `vnp_HashSecret`, xác nhận phương thức thanh toán test, đăng ký IPN HTTPS công khai và thiết lập Return URL. Secrets nhập qua cấu hình Supabase. Dùng tài khoản Unity thử nghiệm và ví Supabase của tài khoản đó.
2. **Làm backend.** Thêm migration, API tạo/đọc đơn, IPN, Return URL và đối soát. Kiểm thử chữ ký, trạng thái, RLS, quyền gọi hàm cộng ví và hai luồng xác nhận đồng thời trước khi nối Unity. Log mã đơn, trạng thái từng lần xác nhận và mã phản hồi VNPAY để tra soát. Tránh ghi bí mật, token, thông tin thẻ hoặc URL đã ký đầy đủ vào log.
3. **Nối Unity.** Gắn một gói vào popup `ShowTopup()`, nối gọi Edge Function với phiên hiện tại, kiểm tra trạng thái và dùng `ShopProgress.RefreshCloud()` với kiểm tra tài khoản hiện hành. Xác nhận lối vào từ dấu `+` và nút nạp khi thiếu kim cương đều tới cùng popup.
4. **Chạy nghiệm thu.** Dùng VNPAY Sandbox chạy tối thiểu mua thành công, mở tab rồi bỏ, hủy, hết hạn, đóng game rồi đăng nhập lại và giao dịch lỗi theo thẻ test. Dùng kiểm thử backend để tái hiện IPN lặp, lỗi DB, IPN đến muộn và phản hồi sai dữ liệu. Với mỗi ca, đối chiếu UI, trạng thái đơn, chênh lệch `wallets.gems` và số dòng `wallet_ledger` bằng mã đơn. Tiêu chí đạt là mỗi đơn đủ điều kiện có đúng một dòng `+100` cho đúng tài khoản. Các đơn chưa xác nhận, hủy hoặc thất bại có 0 dòng cộng ví.

Tài liệu này là kế hoạch triển khai. Các bước tích hợp, deploy và giao dịch Sandbox sẽ được xác nhận ở lượt thực hiện.
