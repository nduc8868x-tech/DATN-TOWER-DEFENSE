"""Restore complete, concise sentences in sections 4–11 of the GDD."""
from pathlib import Path
from docx import Document

root = Path(__file__).resolve().parents[1]
source = root / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_KY_THUAT_NGAN_GON.docx'
target = source.with_name('GDD_BIEN_TAP_RO_RANG.docx')
doc = Document(source)
p = doc.paragraphs
assert p[35].text.startswith('4. LUẬT') and p[124].text.startswith('11. ĐIỀU KIỆN')
changes = {
37: 'Khi người chơi chọn tìm trận đấu hạng, Photon Fusion 2 tìm một đối thủ đang dùng cùng phiên bản luật và có điểm Elo chênh không quá 200. Mỗi phòng nhận đúng hai người. Nếu chưa có đối thủ phù hợp, màn hình tiếp tục hiển thị trạng thái tìm trận; nếu mất kết nối, hệ thống báo lỗi để người chơi thử lại.',
38: 'Sau khi ghép được hai người, cả hai phải xác nhận tham gia trong 12 giây. Nếu một người từ chối hoặc hết thời gian, lượt ghép bị hủy và người còn lại quay về hàng chờ. Với phòng riêng, chủ phòng tạo mã năm chữ số; trận bắt đầu khi cả hai chọn Sẵn sàng và kết quả không làm thay đổi Elo.',
42: 'Trận 1 đấu 1 dùng sân đối xứng. Mỗi người bắt đầu với căn cứ có 20 máu, sáu điểm xây tháp và hai tuyến gửi quân. Người chơi dùng vàng để xây hoặc nâng tháp, dùng năng lượng để gửi quân sang sân đối thủ. Quân sống sót đến cuối tuyến gây sát thương lên căn cứ. Tháp chỉ bắn quân địch đã qua nửa đường, hết thời gian cảnh báo và nằm trong tầm bắn.',
46: 'Trận kết thúc ngay khi một căn cứ hết máu hoặc có người đầu hàng. Nếu hết 420 giây, người còn nhiều máu căn cứ hơn thắng; bằng máu thì hòa. Sau khi chốt kết quả, màn hình hiển thị chỉ số hai bên và nút Về sảnh.',
48: 'Mỗi người bắt đầu với 120 vàng và 40 năng lượng trên giới hạn 60. Hệ thống cộng 12 vàng sau mỗi 10 giây; năng lượng hồi 5 điểm mỗi giây và tăng lên 7 điểm từ giây thứ 270. Người chơi có thể xây một trại với giá 80 vàng để nâng giới hạn năng lượng lên 80.',
51: 'Mỗi điểm xây chỉ đặt được một tháp. Tháp có ba cấp; nâng từ cấp 1 lên 2 tốn 40 vàng, từ cấp 2 lên 3 tốn 60 vàng. Mỗi lần nâng cấp tăng 5 sát thương. Hệ thống từ chối lệnh nếu thiếu vàng, điểm xây đã có tháp hoặc tháp đã đạt cấp tối đa.',
55: 'Sau giai đoạn chuẩn bị, người chơi chọn một trong hai tuyến để gửi nhóm quân. Nhóm quân mới xuất hiện sau 2 giây cảnh báo. Trước điểm rẽ, người chơi có thể đổi tuyến cho nhóm đó đúng một lần; thao tác tốn 8 năng lượng và tạo thêm 1,5 giây cảnh báo.',
57: 'Trận được mô phỏng ở 10 nhịp mỗi giây. Trước khi thực hiện lệnh, chủ phòng kiểm tra người gửi, trạng thái trận, mục tiêu được chọn và tài nguyên cần dùng. Lệnh không hợp lệ bị từ chối và không làm thay đổi trạng thái trận.',
60: 'Tháp cung bắn mỗi 0,7 giây, tháp phép mỗi 1,1 giây và tháp đá mỗi 1,6 giây. Tháp đá gây sát thương vùng. Khi quân đi đầu chết, số quân trong nhóm giảm một; số quân còn sống khi tới đích quyết định sát thương lên căn cứ.',
62: 'Mỗi người chơi bắt đầu với 1.000 điểm Elo. Hệ thống tính xác suất thắng dự kiến của người A theo công thức sau:',
64: 'Khi tính điểm, kết quả của A có giá trị 1 nếu thắng, 0,5 nếu hòa và 0 nếu thua. Điểm thay đổi của A bằng kết quả làm tròn của 24 × (kết quả thực tế − xác suất thắng dự kiến); điểm thay đổi của B có cùng độ lớn và ngược dấu. Trận phòng riêng không tính Elo.',
65: 'Ví dụ, hai người cùng 1.000 Elo có xác suất thắng dự kiến bằng nhau. Nếu A thắng, A được cộng 12 điểm và B bị trừ 12 điểm; nếu hòa, cả hai giữ nguyên điểm. Hệ thống chỉ ghi Elo sau khi kết quả trận được chốt.',
72: 'Trong chế độ chiến dịch, người chơi chọn màn, xây và nâng tháp tại các điểm được phép để chặn quái đi theo tuyến định sẵn. Người chơi thắng khi hết các đợt quái và căn cứ còn máu; căn cứ bị phá thì thua.',
82: 'Tháp cung xử lý mục tiêu thường, tháp phép khắc chế mục tiêu có giáp và tháp đá gây sát thương vùng. Chỉ số cụ thể của tháp và quái được cấu hình theo từng màn chiến dịch.',
84: 'Cửa hàng chia sản phẩm thành ba nhóm: hình quái, hình tháp và vật phẩm. Mỗi sản phẩm hiển thị giá, trạng thái sở hữu và trạng thái trang bị. Hình trang trí chỉ thay đổi diện mạo hoặc hiệu ứng, không làm thay đổi chỉ số trong đấu hạng.',
93: 'Giá được hiển thị ngay trên nút mua. Khi người chơi bấm nút, hệ thống mở cửa sổ xác nhận trước khi trừ tài nguyên. Dấu cộng cạnh số dư mở chức năng nạp thử hoặc thông báo tương ứng; phiên bản hiện tại chưa xử lý thanh toán tiền thật.',
95: 'Hồ sơ hiển thị tên, hình đại diện và điểm Elo của người chơi. Đổi tên phải được xác nhận và chỉ thực hiện được khi đã qua ít nhất 30 ngày từ lần đổi trước. Người chơi chọn hình đại diện trong bộ biểu tượng của game.',
100: 'Nút Tấn công là hành động chính của Doanh trại. Tài khoản và tài nguyên nằm ở mép trên, các chức năng phụ nằm trong vùng riêng. Các màn dùng thống nhất phông chữ, khung gỗ và viền kim loại; nội dung dài hơn khung được cuộn để người chơi đọc và bấm đầy đủ.',
105: 'Màn đăng ký yêu cầu email, tên tài khoản, mật khẩu và xác nhận mật khẩu. Khi quên mật khẩu, người chơi nhập email, điền mã xác minh, đặt mật khẩu mới rồi đăng nhập lại. Lỗi nhập liệu được báo tại trường tương ứng. Tài khoản admin / 123456 chỉ dùng để kiểm thử.',
107: 'Danh sách bạn bè và khung trò chuyện thế giới luôn hiện ở dạng thu gọn trong Doanh trại. Khi bấm vào một khung, khung đó mở rộng và được đưa lên trên; bấm ra ngoài để thu gọn. Trong danh sách bạn bè, bấm biểu tượng trò chuyện cạnh một người sẽ mở hội thoại riêng với người đó.',
114: 'Game dùng hình 2D nhìn từ trên xuống, nét viền rõ và tông màu ấm. Giao diện sử dụng nền gỗ và góc bọc kim loại; màu cam dành cho hành động chính, xanh và tím phân biệt hai loại tinh thể. Hình mới phải giữ cùng nét vẽ, độ sáng và tỷ lệ với tài nguyên hiện có.',
118: 'Mỗi màn có nhạc nền phù hợp ngữ cảnh. Hiệu ứng âm thanh phát khi thao tác, tấn công, cảnh báo và hiển thị kết quả. Trong Cài đặt, người chơi chỉnh riêng âm lượng nhạc nền và hiệu ứng.',
121: 'Photon Fusion 2 quản lý phòng và đồng bộ trạng thái trận giữa hai người. Các lệnh cần đồng bộ gồm xây hoặc nâng tháp, gửi quân, đổi tuyến và đầu hàng. Kết quả trận chỉ được ghi một lần; giao diện báo rõ khi đang chờ, mất kết nối hoặc kết nối lại.',
123: 'Supabase xử lý xác thực tài khoản và lưu hồ sơ gồm mã người chơi, tên, hình đại diện, Elo, vật phẩm sở hữu và lịch sử thay đổi. Mật khẩu do dịch vụ xác thực quản lý; game không lưu mật khẩu dưới dạng văn bản rõ.',
}
for index, value in changes.items():
    assert p[index].style.name == 'Normal' and p[index].text.strip(), index
    p[index].text = value
assert len(doc.inline_shapes) == 14 and len(doc.tables) == 12
doc.save(target)
print(target)
