"""Condense GDD sections 4–11 while retaining the approved Word layout."""
from pathlib import Path
from docx import Document

root = Path(__file__).resolve().parents[1]
source = root / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_BIEN_TAP_KY_THUAT.docx'
target = source.with_name('GDD_KY_THUAT_NGAN_GON.docx')
doc = Document(source)
p = doc.paragraphs
assert p[35].text.startswith('4. LUẬT') and p[124].text.startswith('11. ĐIỀU KIỆN')
changes = {
37: 'Ghép trận: Photon Fusion 2; hai người/phòng; cùng phiên bản luật; chênh tối đa 200 Elo. Không tìm được đối thủ: tiếp tục tìm và báo trạng thái.',
38: 'Xác nhận trong 12 giây. Từ chối hoặc hết hạn: hủy lượt ghép. Phòng riêng: mã năm chữ số, cả hai chọn Sẵn sàng, không tính Elo.',
42: 'Trận 1 đấu 1 đối xứng. Mỗi bên: 20 máu căn cứ, sáu điểm xây, hai tuyến quân. Vàng dùng xây/nâng tháp; năng lượng dùng gửi quân. Quân tới đích gây sát thương. Tháp chỉ bắn quân đã qua nửa đường, hết cảnh báo và trong tầm.',
46: 'Kết thúc khi căn cứ về 0 máu, có người đầu hàng hoặc hết 420 giây. Hết giờ: so máu căn cứ; bằng máu là hòa. Màn kết quả hiển thị chỉ số hai bên và nút Về sảnh.',
48: 'Ban đầu mỗi bên: 120 vàng, 40/60 năng lượng. Cộng 12 vàng/10 giây; hồi 5 năng lượng/giây, từ giây 270 hồi 7. Xây trại một lần: 80 vàng, giới hạn năng lượng tăng lên 80.',
51: 'Mỗi điểm xây chứa một tháp, tối đa cấp 3. Nâng cấp 1 → 2: 40 vàng; 2 → 3: 60 vàng; mỗi cấp tăng 5 sát thương. Thiếu vàng hoặc điểm xây đã dùng: từ chối lệnh.',
55: 'Hết thời gian chuẩn bị, chọn một trong hai tuyến để gửi quân. Quân mới cảnh báo 2 giây. Đổi tuyến tối đa một lần trước điểm rẽ: tốn 8 năng lượng, cảnh báo 1,5 giây.',
57: 'Mô phỏng: 10 nhịp/giây. Chủ phòng kiểm tra quyền, trạng thái trận, mục tiêu và tài nguyên trước khi nhận lệnh. Lệnh sai: từ chối, trạng thái không đổi.',
60: 'Chu kỳ bắn: cung 0,7 giây; phép 1,1 giây; đá 1,6 giây. Đá gây sát thương vùng. Quân đầu chết: số quân trong nhóm giảm một. Quân còn sống tới đích gây sát thương căn cứ.',
62: 'Elo mặc định: 1.000 điểm/người. Xác suất thắng dự kiến của A:',
64: 'Kết quả A: thắng = 1; hòa = 0,5; thua = 0. ΔElo A = làm tròn[24 × (kết quả − xác suất dự kiến)]; ΔElo B = −ΔElo A. Phòng riêng không đổi Elo.',
65: 'Ví dụ: hai người cùng 1.000 Elo. Thắng/thua: +12/−12 điểm; hòa: 0. Chỉ ghi điểm sau khi chốt trận.',
72: 'Chiến dịch: chọn màn → xây/nâng tháp → chặn các đợt quái. Thắng khi hết đợt và căn cứ còn máu; thua khi căn cứ bị phá.',
82: 'Tháp cung đánh mục tiêu thường; phép khắc chế giáp; đá gây sát thương vùng. Chỉ số tháp và quái cấu hình theo màn.',
84: 'Cửa hàng có ba nhóm: hình quái, hình tháp, vật phẩm. Mỗi sản phẩm có giá, trạng thái sở hữu và trang bị. Hình trang trí không đổi chỉ số đấu hạng.',
93: 'Nút mua hiển thị giá và mở xác nhận. Dấu cộng ở ví mở nạp thử hoặc thông báo. Chưa có thanh toán tiền thật.',
95: 'Hồ sơ gồm tên, hình đại diện, Elo. Đổi tên cần xác nhận; mỗi lần cách nhau ít nhất 30 ngày. Hình đại diện chọn từ bộ biểu tượng game.',
100: 'Tấn công là nút chính; tài khoản và tài nguyên ở mép trên; chức năng phụ ở vùng riêng. Dùng thống nhất phông chữ, khung gỗ và viền kim loại. Nội dung tràn khung phải cuộn.',
105: 'Đăng ký: email, tên, mật khẩu, xác nhận mật khẩu. Đặt lại mật khẩu: email → mã xác minh → mật khẩu mới → đăng nhập lại. Báo lỗi tại trường nhập. Tài khoản thử: admin / 123456.',
107: 'Bạn bè và trò chuyện thế giới có trạng thái thu gọn. Bấm để mở rộng và đưa lên lớp trên; bấm ra ngoài để thu gọn. Bấm biểu tượng trò chuyện cạnh bạn bè để mở hội thoại riêng.',
114: 'Mỹ thuật: 2D nhìn từ trên xuống; nét viền rõ, tông ấm. Giao diện dùng gỗ và góc kim loại. Cam: hành động chính; xanh/tím: loại tinh thể. Hình mới phải khớp nét, sáng tối và tỷ lệ hiện có.',
118: 'Âm thanh: nhạc nền theo ngữ cảnh; hiệu ứng cho thao tác, đòn đánh, cảnh báo và kết quả. Cài đặt tách âm lượng nhạc và hiệu ứng.',
121: 'Photon Fusion 2 quản lý phòng và đồng bộ trận. Lệnh: xây/nâng tháp, gửi quân, đổi tuyến, đầu hàng. Kết quả chỉ ghi một lần. Giao diện báo trạng thái chờ và mất/kết nối lại.',
123: 'Supabase quản lý xác thực và hồ sơ: mã người chơi, tên, hình đại diện, Elo, vật phẩm sở hữu, lịch sử thay đổi. Mật khẩu do dịch vụ xác thực xử lý; game không lưu dạng rõ.',
}
for index, value in changes.items():
    assert p[index].style.name == 'Normal' and p[index].text.strip(), index
    p[index].text = value
assert len(doc.inline_shapes) == 14 and len(doc.tables) == 12
doc.save(target)
print(target)
