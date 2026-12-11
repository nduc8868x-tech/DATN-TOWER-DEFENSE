# Chat và Bạn bè — CommandCamp

Prefab: Assets/_GAME/Prefabs/UI/CommandCamp/CampSocial.prefab
Dòng bạn bè: CampFriendRow.prefab
Instance: Command Camp Screen / Camp Layout / Camp Social

Chỉ thay Welcome và Friends 0/1/2 bằng giao diện đã duyệt. Các GameObject cũ được giữ, chỉ tắt. Toàn bộ217component ngoài phạm vi đối chiếu serialized trước/sau giống nhau, gồm nền, prefab doanh trại, cụm bên phải, tiền tệ, avatar chính và Tấn công.

- Khung Bạn bè nhỏ, nền mờ, mở rộng khi bấm; khung nhỏ được ẩn khi mở.
- Bấm ngoài hoặc X để thu gọn và trả lại hai thanh nhỏ.
- Danh sách8bạn mẫu, có avatar từ asset game, trạng thái, cuộn và icon chat.
- Ba tab: Thế giới, Bạn bè (danh sách), Tin riêng.
- Icon chat chuyển sang đúng người nhận. Mỗi người có danh sách tin riêng; không trộn với Thế giới.
- Gửi thử bằng nút hoặc Enter, kiểm tra nội dung rỗng, tối đa180ký tự. Chỉ giữ trong phiên, chưa kết nối máy chủ chat/bạn bè thực.
- UI được author sẵn trong prefab. Start nối sự kiện và dữ liệu; không build lại hoặc chỉnh vị trí/kích thước các phần khác.

Kiểm thử: Docs/Validation/camp-social-tests.txt
Bảo toàn: Docs/Validation/camp-social-preservation.txt
Ảnh: camp-social-collapsed.png, camp-social-friends.png, camp-social-direct.png trong Docs/Validation.
