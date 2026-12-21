"""Rebuild the supplied GDD as the requested section 3.2 outline."""
from copy import deepcopy
from io import BytesIO
from pathlib import Path

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path(r'C:\Users\User\Downloads\GDD_V2.docx')
OUT = ROOT / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_THEO_MUC_LUC_3_2.docx'
doc = Document(SOURCE)
old_paragraphs = [deepcopy(p._p) for p in doc.paragraphs]
old_tables = [deepcopy(t._tbl) for t in doc.tables]
assert len(old_paragraphs) == 130 and len(old_tables) == 12

body = doc.element.body
for child in list(body):
    if child is not body.sectPr:
        body.remove(child)

normal = doc.styles['Normal']
normal.font.name = 'Times New Roman'
normal.font.size = Pt(12)
normal.paragraph_format.space_after = Pt(6)
normal.paragraph_format.line_spacing = 1.2
for style_name, size in [('Heading 2', 15), ('Heading 3', 13)]:
    style = doc.styles[style_name]
    style.font.name = 'Times New Roman'
    style.font.size = Pt(size)
    style.font.bold = True
    style.paragraph_format.space_before = Pt(10)
    style.paragraph_format.space_after = Pt(5)

title = doc.add_paragraph(style='Title')
title.alignment = WD_ALIGN_PARAGRAPH.CENTER
title.add_run('TÀI LIỆU THIẾT KẾ TRÒ CHƠI').bold = True
p = doc.add_paragraph('DATN TOWER DEFENSE')
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.runs[0].bold = True
doc.add_heading('3.2. THIẾT KẾ TRÒ CHƠI', level=2)

table_number = 0
figure_number = 0

def section(number, name):
    doc.add_heading(f'3.2.{number}. {name}', level=3)

def para(text):
    p = doc.add_paragraph(text)
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    return p

def caption(kind, number, description):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after = Pt(5)
    run = p.add_run(f'{kind} 3.{number}.')
    run.bold = True
    p.add_run(f' {description}')

def add_table_data(description, headers, rows):
    global table_number
    table_number += 1
    caption('Bảng', table_number, description)
    table = doc.add_table(rows=1, cols=len(headers))
    table.style = 'Table Grid'
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, value in enumerate(headers):
        table.rows[0].cells[i].text = value
    for row in rows:
        cells = table.add_row().cells
        for i, value in enumerate(row):
            cells[i].text = str(value)
    format_table(table)
    return table

def format_table(table):
    for row_no, row in enumerate(table.rows):
        for cell in row.cells:
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            for p in cell.paragraphs:
                p.paragraph_format.space_after = Pt(2)
                p.paragraph_format.line_spacing = 1.05
                for run in p.runs:
                    run.font.name = 'Times New Roman'
                    run.font.size = Pt(10)
                    if row_no == 0:
                        run.bold = True

def source_table(index, description):
    global table_number
    table_number += 1
    caption('Bảng', table_number, description)
    node = deepcopy(old_tables[index])
    body.insert(len(body) - 1, node)
    from docx.table import Table
    table = Table(node, doc._body)
    format_table(table)

def source_image(paragraph_index, description):
    global figure_number
    figure_number += 1
    node = deepcopy(old_paragraphs[paragraph_index])
    body.insert(len(body) - 1, node)
    caption('Hình', figure_number, description)

def source_formula(paragraph_index):
    node = deepcopy(old_paragraphs[paragraph_index])
    body.insert(len(body) - 1, node)

def project_image(path, description):
    global figure_number
    figure_number += 1
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(path), width=Cm(4.4))
    caption('Hình', figure_number, description)

section(1, 'Gameplay và vòng lặp trò chơi')
para('DATN Tower Defense kết hợp phòng thủ tháp với tấn công chiến thuật. Đấu hạng 1 đấu 1 là hình thức chơi chính; chiến dịch theo màn giúp người chơi làm quen với tháp, quái, đường đi và cách sử dụng tài nguyên.')
para('Vòng lặp chung gồm: nhận thông tin trận → lựa chọn công trình hoặc đơn vị → chi tài nguyên → quan sát đường đi và kết quả giao tranh → điều chỉnh chiến thuật. Trong chiến dịch, mục tiêu là giữ căn cứ qua các đợt quái. Trong đấu hạng, mỗi người vừa thủ sân mình vừa gửi quân sang sân đối phương.')
source_table(0, 'Định vị trò chơi')
source_table(3, 'Vai trò của hai hình thức chơi')

section(2, 'Bối cảnh và tiến trình chiến dịch')
para('Chiến dịch diễn ra tại các tiền đồn nằm quanh một nguồn năng lượng cổ. Khi nguồn năng lượng bị xáo trộn, sinh vật ở những khu vực lân cận trở nên hung hãn. Người chơi lần lượt bảo vệ các tuyến phòng thủ, từ tàn tích và rừng đến những địa hình khó hơn.')
para('Mỗi chặng thay đổi địa hình, tuyến di chuyển hoặc thành phần quái để yêu cầu người chơi điều chỉnh cách xây tháp. Kịch bản hình ảnh mở đầu giới thiệu tiền đồn, nguyên nhân đợt tấn công và thao tác phòng thủ đầu tiên.')
source_table(1, 'Mạch truyện theo chặng')
source_table(2, 'Kịch bản hình ảnh phần mở đầu')
source_table(8, 'Bối cảnh và nhiệm vụ các màn chiến dịch')

section(3, 'Phương thức điều khiển và tương tác')
para('Người chơi tương tác chủ yếu bằng cách bấm trực tiếp vào các nút và điểm xây trên màn hình. Hệ thống chỉ nhận lệnh khi trận ở trạng thái cho phép và người chơi có đủ tài nguyên. Thao tác không hợp lệ được báo tại giao diện mà không thay đổi trạng thái trận.')
add_table_data('Thao tác cơ bản của người chơi', ['Tình huống', 'Thao tác', 'Phản hồi'], [
    ('Doanh trại', 'Bấm Tấn công hoặc chức năng phụ', 'Mở màn tương ứng.'),
    ('Chọn điểm xây', 'Bấm điểm xây, chọn tháp, xác nhận', 'Trừ vàng và đặt tháp nếu hợp lệ.'),
    ('Tháp đã xây', 'Chọn tháp rồi chọn Nâng cấp hoặc Bán', 'Cập nhật tháp và vàng theo luật màn.'),
    ('Trong trận', 'Bấm Tạm dừng, Tốc độ hoặc Khởi động lại', 'Thay đổi trạng thái trận hoặc mở xác nhận.'),
    ('Đấu hạng', 'Chọn tuyến và nhóm quân để gửi', 'Trừ năng lượng và tạo cảnh báo trước khi quân đi.'),
])

section(4, 'Luật chơi và điều kiện thắng, thua')
para('Ở chiến dịch, quái xuất hiện theo các đợt và đi theo tuyến đã cấu hình. Quái lọt qua làm giảm máu căn cứ; một số boss có thể khiến màn chơi thất bại ngay. Người chơi thắng khi đã xử lý hết các đợt và căn cứ còn máu, thua khi căn cứ hết máu hoặc gặp điều kiện thất bại riêng của boss.')
para('Ở đấu hạng, căn cứ của mỗi người bắt đầu với 20 máu. Trận kết thúc khi một căn cứ hết máu, có người đầu hàng hoặc hết 420 giây. Hết giờ, bên còn nhiều máu căn cứ hơn thắng; hai bên bằng máu thì hòa. Kết quả chỉ được chốt một lần.')
add_table_data('Điều kiện kết thúc theo hình thức chơi', ['Hình thức', 'Thắng', 'Thua hoặc hòa'], [
    ('Chiến dịch', 'Hết đợt quái và căn cứ còn máu.', 'Căn cứ hết máu hoặc gặp điều kiện thua ngay.'),
    ('Đấu hạng', 'Đối phương hết máu, đầu hàng hoặc còn ít máu hơn khi hết giờ.', 'Thua theo điều kiện đối xứng; bằng máu khi hết giờ là hòa.'),
])

section(5, 'Hệ thống tháp và lính đồng minh')
para('Tháp được đặt tại điểm xây hợp lệ. Mỗi loại có vai trò và chi phí riêng; người chơi chọn loại tháp theo quái trên tuyến, sau đó nâng cấp hoặc bán khi cần thay đổi cách phòng thủ. Nhà lính tạo đơn vị hỗ trợ để giữ quái trên đường.')
add_table_data('Vai trò của các nhóm công trình', ['Nhóm', 'Vai trò', 'Quyết định của người chơi'], [
    ('Tháp cung', 'Tấn công mục tiêu đơn, nhịp bắn nhanh.', 'Ưu tiên tuyến có quái thường hoặc quái chạy nhanh.'),
    ('Tháp phép', 'Xử lý mục tiêu có giáp.', 'Đặt tại đoạn đường quái giáp đi qua lâu.'),
    ('Tháp đá', 'Gây sát thương vùng.', 'Đặt tại điểm quái thường đi thành nhóm.'),
    ('Nhà lính', 'Tạo lính đồng minh và điểm tập kết.', 'Dùng để chặn hoặc kéo dài thời gian quái ở trong tầm tháp.'),
])

section(6, 'Hệ thống quái và boss')
para('Quái thường, quái chạy nhanh và quái giáp tạo ra các áp lực khác nhau lên tuyến phòng thủ. Mỗi cấu hình quái xác định máu, tốc độ, giáp, vàng thưởng khi bị tiêu diệt và sát thương khi lọt căn cứ. Boss có lượng máu cao hơn và có thể có hành vi riêng theo màn; người chơi phải xử lý boss trước khi nó tới đích.')
add_table_data('Vai trò các nhóm quái', ['Nhóm', 'Đặc điểm thiết kế', 'Cách đối phó'], [
    ('Quái thường', 'Tạo áp lực cơ bản theo số lượng.', 'Duy trì sát thương ổn định trên tuyến.'),
    ('Quái chạy nhanh', 'Rút ngắn thời gian nằm trong tầm bắn.', 'Bố trí tháp trên đoạn đường dài và giữ nhịp bắn.'),
    ('Quái giáp', 'Giảm hiệu quả của một số đòn đánh.', 'Kết hợp tháp phép và nâng cấp phù hợp.'),
    ('Boss', 'Máu cao; một số màn có cơ chế hoặc điều kiện thua riêng.', 'Dồn sát thương tại các vị trí khống chế được đường đi.'),
])
art = ROOT / 'GAME_DESIGN_DOCUMENTATION/03_PHU_LUC/hinh_so_do'
for name, description in [
    ('enemy_Enemies_Campaign_EnemyData_TD01_asset.png', 'Quái cầm kiếm trong chiến dịch.'),
    ('enemy_Levels_BG2_EnemyData_boss_asset.png', 'Boss khổng lồ tinh thể trong chiến dịch.'),
]:
    path = art / name
    if path.exists():
        project_image(path, description)

section(7, 'Bản đồ, tuyến di chuyển và điểm xây dựng')
para('Mỗi màn chiến dịch xác định một hoặc nhiều tuyến quái đi từ điểm xuất hiện tới căn cứ. Đường đi được biểu diễn bằng đường cong trong Unity; quái di chuyển theo tuyến được gán khi sinh. Điểm xây là các vị trí cố định và chỉ chứa một công trình tại một thời điểm.')
para('Địa hình, số tuyến và vị trí điểm xây quyết định phạm vi bao phủ của tháp. Người chơi phải xem trước tuyến quái và chọn điểm đặt sao cho tháp bắn được trong thời gian dài, tránh dồn toàn bộ công trình vào một đoạn ngắn.')
source_image(76, 'Bản đồ chọn màn chiến dịch.')

section(8, 'Các đợt quái và cảnh báo wave')
para('Mỗi màn gồm các đợt quái được cấu hình theo loại quái, số lượng, tuyến và độ trễ xuất hiện. Trước đợt mới, giao diện đếm ngược và báo tuyến sẽ có quái. Người chơi có thể tận dụng khoảng chuẩn bị để xây, nâng tháp hoặc gọi đợt tiếp theo sớm khi nút cho phép.')
para('Khi một đợt đã sinh hết quái và không còn quái sống, hệ thống ghi nhận đợt hoàn thành, cấp thưởng nếu có và chuyển sang khoảng chuẩn bị kế tiếp. Màn chỉ kết thúc thắng sau khi mọi đợt được xử lý và căn cứ còn máu.')
add_table_data('Trạng thái một đợt quái', ['Trạng thái', 'Thông tin hiển thị', 'Điều kiện chuyển'], [
    ('Chuẩn bị', 'Đếm ngược và tuyến quái sắp đến.', 'Hết thời gian hoặc người chơi gọi đợt sớm.'),
    ('Sinh quái', 'Số đợt và tiến độ xuất hiện.', 'Đã sinh đủ nhóm quái của đợt.'),
    ('Giao tranh', 'Quái còn trên bản đồ và máu căn cứ.', 'Không còn quái sống hoặc căn cứ bị phá.'),
    ('Hoàn thành', 'Thưởng đợt và thông báo đợt tiếp theo.', 'Bắt đầu chuẩn bị đợt mới hoặc chốt thắng.'),
])

section(9, 'Tài nguyên và cơ chế kinh tế')
para('Trong trận, vàng dùng để xây hoặc nâng công trình; năng lượng trong đấu hạng dùng để gửi quân và đổi tuyến. Hai tài nguyên này gắn với từng trận. Tinh thể thuộc tài khoản được dùng cho cửa hàng và không thay thế tài nguyên chiến đấu.')
source_table(9, 'Phạm vi và công dụng của các tài nguyên')
para('Trước khi mua sản phẩm cửa hàng, người chơi thấy giá và xác nhận giao dịch. Skin tháp, skin quái và vật phẩm ngoại hình không làm thay đổi chỉ số trong đấu hạng.')

section(10, 'Nâng cấp công trình, đánh giá sao và mở khóa màn chơi')
para('Người chơi chỉ nâng cấp một công trình đã xây khi còn đủ vàng và chưa đạt cấp tối đa. Hệ thống kiểm tra điểm xây, công trình và tài nguyên trước khi trừ vàng. Bán công trình giải phóng điểm xây và hoàn vàng theo cấu hình của màn.')
para('Chiến dịch đánh giá từ một đến ba sao theo số máu căn cứ còn lại khi thắng. Màn sau được mở khi màn trước đã đạt ít nhất một sao. Kết quả tốt nhất của mỗi màn được lưu vào tiến trình người chơi.')
add_table_data('Quy tắc đánh giá sao chiến dịch', ['Máu căn cứ khi kết thúc', 'Kết quả', 'Số sao'], [
    ('Từ 20 trở lên', 'Thắng', '3'),
    ('Từ 16 đến 19', 'Thắng', '2'),
    ('Từ 1 đến 15', 'Thắng', '1'),
    ('Bằng 0', 'Thua', '0'),
])

section(11, 'Chế độ đối kháng 1v1')
para('Trận đấu hạng ghép hai người dùng cùng phiên bản luật, điểm Elo chênh không quá 200. Cả hai xác nhận tham gia trong 12 giây. Từ chối hoặc hết hạn sẽ hủy lượt ghép. Phòng riêng dùng mã năm chữ số, bắt đầu khi cả hai sẵn sàng và không tính Elo.')
source_image(39, 'Luồng ghép trận và xử lý một trận đấu hạng.')
para('Sân đấu đối xứng. Mỗi bên bắt đầu với 20 máu căn cứ, sáu điểm xây, hai tuyến gửi quân, 120 vàng và 40/60 năng lượng. Cứ 10 giây cộng 12 vàng; năng lượng hồi 5 điểm/giây và tăng lên 7 điểm/giây từ giây 270. Xây một trại tốn 80 vàng và tăng giới hạn năng lượng lên 80.')
source_table(4, 'Các mốc thời gian và quy tắc trận đấu')
source_table(5, 'Tháp trong luật đấu hạng')
source_table(6, 'Nhóm quân có thể gửi sang sân đối thủ')
para('Sau 20 giây chuẩn bị, người chơi chọn nhóm quân và tuyến để gửi. Nhóm quân mới có cảnh báo 2 giây. Mỗi nhóm được đổi tuyến một lần trước điểm rẽ, tốn 8 năng lượng và tạo thêm 1,5 giây cảnh báo. Tháp chỉ tấn công quân đã qua nửa đường, hết cảnh báo và nằm trong tầm bắn.')
para('Chủ phòng mô phỏng trận ở 10 nhịp mỗi giây. Mỗi lệnh được kiểm tra quyền điều khiển, trạng thái trận, mục tiêu và tài nguyên trước khi áp dụng. Lệnh không hợp lệ bị từ chối; trạng thái trận không đổi.')
source_table(7, 'Thứ tự xử lý mỗi nhịp trận đấu hạng')
para('Điểm Elo khởi đầu là 1.000. Khi trận được chốt, hệ thống tính điểm mới theo xác suất thắng dự kiến và hệ số 24. Thắng nhận giá trị 1, hòa 0,5, thua 0; thay đổi điểm của hai người ngược dấu. Ví dụ, hai người cùng 1.000 Elo: người thắng được cộng 12 điểm, người thua bị trừ 12 điểm.')
source_formula(63)
source_image(66, 'Tổng quan đấu hạng và các chức năng liên quan.')
source_image(68, 'Sảnh chờ trước trận đấu hạng.')

section(12, 'Giao diện và luồng điều hướng')
para('Luồng chính: Màn hình chính → Doanh trại → Tấn công → Chọn chế độ. Từ Doanh trại, người chơi mở hồ sơ, cửa hàng, tin tức, cài đặt, danh sách bạn bè và trò chuyện. Các nút quay lại phải đưa người chơi về đúng màn trước đó.')
source_table(10, 'Thao tác và kết quả ở các màn hình chính')
for index, description in [
    (26, 'Màn hình chính của trò chơi.'),
    (28, 'Doanh trại chỉ huy.'),
    (30, 'Màn chọn chế độ sau khi bấm Tấn công.'),
    (87, 'Cửa hàng với danh sách sản phẩm và thông tin chi tiết.'),
    (96, 'Hồ sơ chỉ huy.'),
    (108, 'Danh sách bạn bè trong Doanh trại.'),
    (110, 'Khung trò chuyện thế giới.'),
]:
    source_image(index, description)
para('Nút Tấn công là hành động có cấp độ thị giác cao nhất. Tài khoản và tài nguyên nằm ở mép trên; các chức năng phụ tách thành vùng riêng. Nội dung dài hơn khung được cuộn, không chồng chữ hoặc che nút.')

section(13, 'Giao diện trong trận — HUD')
para('HUD chiến dịch luôn hiển thị các thông tin người chơi cần để quyết định: máu căn cứ, vàng, đợt quái và cảnh báo đợt kế tiếp. Khi chọn điểm xây hoặc tháp đã đặt, giao diện hiện các thao tác phù hợp với trạng thái hiện tại.')
add_table_data('Thành phần HUD trong trận', ['Vùng', 'Thông tin hoặc thao tác', 'Vai trò'], [
    ('Trạng thái trận', 'Máu căn cứ, vàng, số đợt quái.', 'Theo dõi nguy cơ và khả năng chi tiêu.'),
    ('Điều khiển', 'Tạm dừng, tốc độ, khởi động lại.', 'Điều chỉnh nhịp chơi và xử lý lại trận.'),
    ('Điểm xây', 'Danh sách tháp, giá, xác nhận mua.', 'Xây đúng loại tháp ở điểm hợp lệ.'),
    ('Tháp đã xây', 'Nâng cấp, bán, điểm tập kết nếu có.', 'Điều chỉnh công trình trong trận.'),
    ('Kết quả', 'Thắng/thua, sao và lối quay lại.', 'Chốt tiến trình sau khi trận kết thúc.'),
])
source_image(78, 'Một màn chiến dịch ở trạng thái sẵn sàng chơi.')

section(14, 'Hình ảnh, hoạt ảnh và âm thanh')
para('Trò chơi dùng hình 2D nhìn từ trên xuống, nét viền rõ và tông màu ấm. Giao diện sử dụng nền gỗ và góc bọc kim loại. Màu cam nhấn hành động chính; xanh và tím phân biệt hai loại tinh thể. Hình mới phải khớp nét vẽ, ánh sáng và tỷ lệ với tài nguyên đang dùng.')
source_image(85, 'Tạo hình tháp được sử dụng trong cửa hàng.')
source_image(117, 'Hệ màu và cách đóng khung sản phẩm trong cửa hàng.')
para('Hoạt ảnh làm rõ trạng thái di chuyển, tấn công, trúng đòn và thất bại của quái hoặc boss. Âm thanh phản hồi thao tác, đòn đánh, cảnh báo và kết quả. Cài đặt cho phép chỉnh riêng nhạc nền và hiệu ứng.')

section(15, 'Định hướng trải nghiệm người chơi')
para('Chiến dịch giới thiệu luật qua các tình huống tăng dần độ khó, sau đó cho người chơi luyện lựa chọn tháp, vị trí và thời điểm chi vàng. Đấu hạng đặt trọng tâm vào đọc tuyến, cân bằng phòng thủ với tấn công và điều chỉnh chiến thuật theo đối thủ.')
para('Thông tin quan trọng phải được nhận ra trước khi người chơi ra quyết định: tuyến quái sắp đến, tài nguyên hiện có, giá thao tác, trạng thái quân và điều kiện kết thúc. Nút hiển thị cần có phản hồi; thông báo lỗi phải nêu lý do để người chơi tiếp tục mà không đoán.')
source_table(11, 'Điều kiện chức năng và trải nghiệm cần đạt')

assert figure_number == 16, figure_number
assert table_number == 19, table_number
doc.save(OUT)
print(OUT)

