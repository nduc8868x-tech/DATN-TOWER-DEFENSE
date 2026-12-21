"""Tighten sections 3–11 of the user-edited GDD without rebuilding its layout."""
from pathlib import Path
from docx import Document

ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD.docx'
OUT=SRC.with_name('GDD_BIEN_TAP_KY_THUAT.docx')
d=Document(SRC)
p=d.paragraphs
assert p[21].text.startswith('3. CẤU TRÚC') and p[33].text.startswith('4. LUẬT')

revisions={
23:'Luồng chính: Màn hình chính → Doanh trại → Tấn công → Chọn chế độ. Chiến dịch: chọn màn, phòng thủ, xem kết quả. Đấu hạng: tìm hoặc tạo phòng, xác nhận, thi đấu, xem kết quả. Hồ sơ, cửa hàng, tin tức và cài đặt được mở từ Doanh trại.',
35:'Tìm trận kết nối Photon Fusion 2 và ghép hai người cùng phiên bản luật, chênh tối đa 200 điểm xếp hạng. Phòng có tối đa hai người. Nếu chưa có đối thủ phù hợp hoặc mất kết nối, hệ thống hiển thị trạng thái và tiếp tục tìm.',
36:'Hai người phải xác nhận trong 12 giây. Từ chối hoặc hết hạn sẽ hủy lượt ghép; người còn lại trở về hàng chờ. Hủy trận lặp lại có thể kích hoạt giới hạn ghép trận theo quy tắc xử phạt. Phòng riêng dùng mã năm chữ số; trận chỉ bắt đầu khi cả hai chọn Sẵn sàng và không tính điểm xếp hạng.',
40:'Trận 1 đấu 1 dùng sân đối xứng. Mỗi bên có 20 máu căn cứ, sáu điểm xây tháp và hai tuyến gửi quân. Vàng dùng để xây, nâng tháp; năng lượng dùng để gửi quân. Quân còn sống tới cuối đường gây sát thương căn cứ. Tháp chỉ bắn quân địch đã qua nửa đường, hết cảnh báo và nằm trong tầm bắn.',
44:'Kết thúc ngay khi một căn cứ về 0 máu hoặc có người đầu hàng. Hết 420 giây, bên còn nhiều máu hơn thắng; bằng máu là hòa. Điểm xếp hạng được tính theo công thức ở mục 4.7. Màn kết quả hiển thị chỉ số hai bên và nút Về sảnh; không có nút Trận mới.',
46:'Trạng thái đầu trận mỗi bên: 120 vàng, 40 năng lượng, giới hạn năng lượng 60. Cứ 10 giây cộng 12 vàng; mỗi giây hồi 5 năng lượng, từ giây 270 hồi 7. Xây trại một lần tốn 80 vàng, nâng giới hạn năng lượng lên 80.',
49:'Mỗi điểm xây chứa tối đa một tháp; mỗi tháp có ba cấp. Nâng cấp 1 → 2 tốn 40 vàng, cấp 2 → 3 tốn 60 vàng; mỗi cấp tăng 5 sát thương. Chỉ xây hoặc nâng cấp khi điểm xây và vàng hợp lệ.',
53:'Gửi quân tới một trong hai tuyến sau giai đoạn chuẩn bị. Nhóm mới có cảnh báo 2 giây trước khi di chuyển. Có thể đổi tuyến một lần trước điểm rẽ, tốn 8 năng lượng và tạo cảnh báo 1,5 giây.',
55:'Mô phỏng chạy ở 10 nhịp/giây. Chủ phòng kiểm tra quyền điều khiển, trạng thái trận, điểm xây/tuyến và tài nguyên trước khi áp dụng lệnh. Lệnh sai bị từ chối; trạng thái trận không đổi và giao diện hiển thị thông báo.',
58:'Chu kỳ bắn: cung 0,7 giây; phép 1,1 giây; đá 1,6 giây. Tháp đá gây sát thương vùng quanh mục tiêu. Mỗi nhóm quân lưu số quân và máu quân đi đầu. Khi quân đi đầu chết, số quân giảm một; chỉ số quân còn sống gây sát thương căn cứ.',
60:'Trận xếp hạng dùng Elo, mặc định 1.000 điểm/người. Xác suất thắng dự kiến của người A:',
62:'Kết quả thực tế của A: thắng = 1, hòa = 0,5, thua = 0. Thay đổi Elo của A = làm tròn[24 × (kết quả thực tế − xác suất dự kiến)]; thay đổi của B ngược dấu. Phòng riêng không đổi Elo.',
63:'Ví dụ: hai người cùng 1.000 Elo, xác suất thắng mỗi bên là 0,5. Thắng cộng 12 điểm, thua trừ 12 điểm, hòa không đổi. Chỉ cập nhật Elo sau khi chốt kết quả.',
70:'Chiến dịch gồm các màn phòng thủ theo đợt. Người chơi chọn màn, xây và nâng tháp tại điểm cho phép để chặn quái đi theo tuyến định sẵn. Qua màn khi hết đợt và căn cứ còn máu; thua khi căn cứ bị phá.',
80:'Tháp cung ưu tiên mục tiêu thường; tháp phép hiệu quả với mục tiêu có giáp; tháp đá gây sát thương vùng. Thông số tháp và quái của chiến dịch được cấu hình theo từng màn.',
82:'Cửa hàng gồm skin quái, skin tháp và vật phẩm. Giao diện quản lý giá, quyền sở hữu và trang bị. Skin đổi hình thức và hiệu ứng tương ứng, không thay đổi chỉ số đấu hạng.',
91:'Giá hiển thị trên nút mua; thao tác mua yêu cầu xác nhận. Dấu cộng ở ví mở giao diện nạp thử hoặc thông báo. Bản hiện tại chưa xử lý thanh toán tiền thật.',
93:'Hồ sơ lưu tên, hình đại diện và điểm hạng. Đổi tên yêu cầu xác nhận và cách lần đổi trước ít nhất 30 ngày. Hình đại diện chọn từ bộ biểu tượng của game. Tài khoản thử phục vụ kiểm tra giao diện.',
98:'Ưu tiên thị giác: Tấn công là nút chính; tài khoản và tài nguyên ở vùng trên; các chức năng phụ tách khỏi nút chính. Nút dùng cùng phông chữ, khung gỗ và viền kim loại. Nội dung vượt khung phải cuộn; chữ và nút không được chồng lấp.',
103:'Đăng ký yêu cầu email, tên tài khoản, mật khẩu và xác nhận mật khẩu. Khôi phục mật khẩu: nhập email → nhận mã → xác minh → đặt mật khẩu mới → đăng nhập lại. Lỗi hiển thị cạnh trường nhập. Tài khoản thử: admin / 123456.',
105:'Bạn bè và chat thế giới luôn có vùng thu gọn trong Doanh trại. Bấm vào một vùng để mở rộng và đưa lên lớp trên; bấm ra ngoài để thu gọn. Danh sách bạn bè hiển thị avatar, tên, trạng thái và nút chat. Bấm chat chuyển sang hội thoại riêng với người được chọn.',
112:'Mỹ thuật 2D nhìn từ trên xuống, nét viền rõ và tông ấm. Giao diện dùng nền gỗ, góc bọc kim loại; bản đồ dùng cỏ, đất và công trình doanh trại. Cam đánh dấu hành động chính; xanh và tím phân biệt tinh thể. Tài nguyên mới phải khớp nét vẽ, ánh sáng và tỷ lệ sprite hiện có.',
116:'Âm thanh gồm nhạc nền theo màn và hiệu ứng thao tác, chiến đấu, cảnh báo, kết quả. Nhạc trận tăng nhịp ở giai đoạn cuối. Cài đặt cho phép chỉnh riêng âm lượng nhạc và hiệu ứng.',
119:'Photon Fusion 2 quản lý phiên đấu, ghép người chơi và đồng bộ trạng thái. Lệnh mạng: xây/nâng tháp, gửi quân, đổi tuyến, đầu hàng. Kết quả chỉ được ghi một lần. Giao diện phải báo trạng thái chờ, rời phòng, mất kết nối và kết nối lại.',
121:'Supabase quản lý xác thực và hồ sơ. Dữ liệu lưu gồm mã người chơi, tên, avatar, Elo, vật phẩm sở hữu và lịch sử thay đổi. Mật khẩu do dịch vụ xác thực xử lý; game không lưu mật khẩu dạng rõ. Trạng thái trận được tính từ cùng một bộ luật cho hai người chơi.',
}
for i,new in revisions.items():
    assert p[i].style.name=='Normal' and p[i].text.strip(),i
    p[i].text=new

# Condense explanatory table cells while retaining every row and numeric rule.
cell_edits={
    (3,1,1):'Hạ căn cứ đối thủ hoặc giữ nhiều máu hơn khi hết giờ.',
    (3,1,2):'Thắng/hòa/thua; tính Elo cho trận xếp hạng.',
    (3,2,1):'Giữ căn cứ qua các đợt quái của màn.',
    (3,2,2):'Hoàn thành màn và mở tiến trình chiến dịch.',
    (4,1,1):'Chuẩn bị; chưa gửi quân.',
    (4,2,1):'Mở gửi quân.',
    (4,3,1):'Hồi năng lượng tăng lên 7/giây.',
    (4,4,1):'Quân lọt căn cứ gây 2 sát thương/con.',
    (4,5,1):'So máu căn cứ và kết thúc trận.',
    (7,1,1):'Tăng thời gian; cấp vàng và hồi năng lượng.',
    (7,1,2):'Cập nhật tài nguyên.',
    (7,2,1):'Tháp đủ hồi chiêu tìm mục tiêu, gây sát thương.',
    (7,2,2):'Loại quân có máu bằng 0.',
    (7,3,1):'Giảm cảnh báo; nhóm hết cảnh báo di chuyển.',
    (7,3,2):'Cập nhật vị trí nhóm.',
    (7,4,1):'Nhóm tới đích gây sát thương theo quân còn sống.',
    (7,4,2):'Trừ máu căn cứ, tối thiểu 0.',
    (7,5,1):'Kiểm tra máu căn cứ và giới hạn 420 giây.',
    (7,5,2):'Chốt thắng/hòa/thua.',
    (9,1,1):'Trong trận', (9,1,2):'Xây/nâng tháp; xây trại.',
    (9,2,1):'Trong trận', (9,2,2):'Gửi quân; đổi tuyến.',
    (9,3,1):'Tài khoản', (9,3,2):'Mua sản phẩm cửa hàng.',
    (9,4,1):'Đấu hạng', (9,4,2):'Xếp hạng và ghép trận.',
}
for (ti,ri,ci),text in cell_edits.items():d.tables[ti].rows[ri].cells[ci].text=text

assert len(d.inline_shapes)==14 and len(d.tables)==12
d.save(OUT)
print(OUT)
