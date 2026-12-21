"""Edit GDD_V2 into the 15-section form supplied by the user."""
from copy import deepcopy
from pathlib import Path
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Pt

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_THEO_MUC_LUC_3_2.docx'
OUT = ROOT / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_V2_THEO_FORM_MAU_3_2.docx'
doc = Document(SRC)
body = doc.element.body
nodes = list(body)
groups = {}
current = None
for node in nodes:
    if node.tag.endswith('}p'):
        text = ''.join(node.itertext())
        style = node.xpath('./w:pPr/w:pStyle')
        if style and style[0].get('{http://schemas.openxmlformats.org/wordprocessingml/2006/main}val') == 'Heading3' and text.startswith('3.2.'):
            current = int(text.split('.')[2])
            groups[current] = []
            continue
    if current and node is not body.sectPr:
        groups[current].append(deepcopy(node))

for node in list(body):
    if node is not body.sectPr:
        body.remove(node)

doc.add_heading('3.2. TÀI LIỆU THIẾT KẾ TRÒ CHƠI', level=2)

def heading(n, text):
    doc.add_heading(f'3.2.{n}. {text}', level=3)

def para(text):
    p = doc.add_paragraph(text)
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY

def table(title, headers, rows):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run(title).bold = True
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = 'Table Grid'
    for i, h in enumerate(headers): t.rows[0].cells[i].text = h
    for row in rows:
        cells = t.add_row().cells
        for i, value in enumerate(row): cells[i].text = str(value)
    for row_no, row in enumerate(t.rows):
        for cell in row.cells:
            for p in cell.paragraphs:
                p.paragraph_format.space_after = Pt(2)
                for r in p.runs:
                    r.font.name = 'Times New Roman'; r.font.size = Pt(10)
                    if row_no == 0: r.bold = True

def reuse(number):
    for node in groups[number]: body.insert(len(body)-1, deepcopy(node))

heading(1, 'Gameplay')
para('DATN Tower Defense là trò chơi chiến thuật phòng thủ tháp. Trong chiến dịch, người chơi vượt các màn bằng cách xây và nâng tháp để ngăn quái đến căn cứ. Trong đấu hạng 1 đấu 1, mỗi chỉ huy vừa phòng thủ căn cứ của mình vừa gửi quân theo hai tuyến sang phía đối thủ. Đấu hạng là hình thức chơi chính; chiến dịch giúp luyện cách đọc tuyến và sử dụng tháp.')
para('Một lượt chơi bắt đầu bằng chọn chế độ và bản đồ, tiếp đến là quan sát tuyến, chi tài nguyên để triển khai, theo dõi giao tranh và điều chỉnh phương án. Sau trận, hệ thống hiển thị kết quả; chiến dịch ghi sao và mở màn, đấu hạng cập nhật Elo theo kết quả đã xác nhận.')
reuse(1)

heading(2, 'Cốt truyện')
para('Các tiền đồn nằm quanh một nguồn năng lượng cổ. Khi nguồn năng lượng bị xáo trộn, sinh vật hoang dã tràn qua những tuyến tiếp vận. Người chơi vào vai chỉ huy bảo vệ từng căn cứ, lần theo các đợt tấn công qua tàn tích, rừng, hẻm núi, sa mạc, vùng tuyết, đầm lầy và núi lửa. Đấu hạng đặt hai chỉ huy vào một cuộc diễn tập có luật chung, dùng các đơn vị và công trình đã được giới thiệu trong chiến dịch.')
reuse(2)

heading(3, 'Điều khiển trò chơi')
reuse(3)

heading(4, 'Yêu cầu công nghệ, thông số hệ thống')
para('Trò chơi phát triển bằng Unity 6.3 LTS cho máy tính Windows. Người chơi dùng chuột để thao tác trên giao diện; bàn phím được dùng khi nhập tài khoản, tên hoặc tin nhắn. Hình ảnh là đồ họa 2D nhìn từ trên xuống, âm thanh phát qua thiết bị của máy. Đấu hạng trực tuyến cần kết nối mạng.')
table('Bảng 3.4. Thành phần công nghệ và yêu cầu vận hành', ['Thành phần', 'Vai trò'], [
    ('Unity 6.3 LTS', 'Dựng màn chơi, giao diện, logic trận và bản Windows.'),
    ('Photon Fusion 2', 'Tạo phòng, ghép hai người và đồng bộ lệnh, trạng thái trận 1 đấu 1.'),
    ('Supabase', 'Xác thực tài khoản, lưu hồ sơ và dữ liệu trực tuyến.'),
    ('Chuột, bàn phím, màn hình', 'Chọn thao tác, nhập văn bản và theo dõi trận.'),
    ('Kết nối Internet', 'Dùng cho xác thực và các chức năng trực tuyến.'),
])
para('Cấu hình CPU, RAM và bộ nhớ đồ họa tối thiểu sẽ được công bố sau khi đo trên bản build. GDD hiện chưa có kết quả đo để xác nhận các ngưỡng phần cứng.')

heading(5, 'Các quy định của trò chơi')
reuse(4)
para('Người chơi chỉ được xây ở điểm trống hợp lệ, nâng tháp chưa đạt cấp tối đa và thực hiện thao tác khi đủ tài nguyên. Trong chiến dịch, màn sau được mở khi màn trước đã hoàn thành. Hướng dẫn chơi và thông báo trên giao diện giải thích mục tiêu, thao tác và lý do lệnh bị từ chối.')

heading(6, 'Tài nguyên trò chơi')
reuse(9)
para('Vàng trong trận dùng để xây và nâng công trình; năng lượng trong đấu hạng dùng để gửi quân và đổi tuyến. Tinh thể thuộc tài khoản dùng trong cửa hàng. Elo là điểm xếp hạng, thay đổi theo kết quả đấu hạng đã xác nhận; Elo không phải tiền để mua vật phẩm.')

heading(7, 'Tiến trình trò chơi')
reuse(10)

heading(8, 'Yếu tố trò chơi')
para('Các yếu tố ảnh hưởng trực tiếp đến trận gồm bản đồ, tuyến đường, điểm xây, tháp, lính gửi sang phía đối thủ, quái thường và boss của chiến dịch. Mỗi yếu tố có vai trò riêng: địa hình quyết định tuyến tiếp cận; tháp gây sát thương; quái và quân gửi tạo sức ép lên căn cứ.')
reuse(5)
reuse(6)
reuse(7)

heading(9, 'Giao diện trò chơi')
reuse(12)

heading(10, 'Giao diện trong trận')
reuse(13)

heading(11, 'Hình ảnh và âm thanh')
reuse(14)

heading(12, 'Ghi điểm và lưu kết quả')
para('Chiến dịch đánh giá bằng số sao của từng màn. Căn cứ còn từ 20 máu khi thắng được 3 sao; còn 16–19 máu được 2 sao; còn 1–15 máu được 1 sao. Không thắng được 0 sao. Hệ thống lưu số sao cao nhất và mở màn tiếp theo khi màn trước đạt ít nhất 1 sao.')
para('Đấu hạng ghi thắng, thua hoặc hòa và cập nhật Elo. Mỗi người bắt đầu ở 1.000 Elo; mức thay đổi phụ thuộc chênh lệch Elo trước trận và kết quả thực tế. Trận phòng riêng không làm thay đổi Elo.')
reuse(11)

heading(13, 'Trải nghiệm người chơi')
reuse(15)

heading(14, 'Hướng phát triển')
para('Ưu tiên tiếp theo là kiểm thử trận 1 đấu 1 giữa hai máy, xác nhận đồng bộ khi mạng gián đoạn và ghi kết quả đấu hạng bằng máy chủ có quyền xác thực. Sau đó mở rộng bản đồ, loại tháp, quái và boss khi các luật hiện tại đã ổn định. Cửa hàng cần tích hợp giao dịch thật và đối soát trước khi dùng cho nạp tiền; giao diện hiện tại mới thể hiện luồng thử.')
para('Các nội dung mở rộng cần giữ tính công bằng trong đấu hạng: ngoại hình mua từ cửa hàng không làm tăng chỉ số chiến đấu. Mỗi thay đổi luật cần có phiên bản thống nhất để hai người ghép trận dùng cùng cấu hình.')

heading(15, 'Quy tắc chung của kẻ thù')
reuse(8)
para('Trong chiến dịch, quái đi theo tuyến của màn; khi lọt đến căn cứ, chúng gây mất máu theo cấu hình của loại quái. Boss được xử lý riêng khi có luật gây thất bại tức thời. Trong đấu hạng, nhóm quân được gửi sang sân đối thủ và chỉ bị tháp tấn công khi đã hết thời gian cảnh báo, qua nửa đường và nằm trong tầm bắn. Số quân sống sót đến cuối tuyến quyết định sát thương lên căn cứ.')

assert len(groups)==15
import re
counts = {'Bảng':0, 'Hình':0}
for p in doc.paragraphs:
    match = re.match(r'^(Bảng|Hình) 3\.\d+\.', p.text)
    if not match: continue
    kind = match.group(1); counts[kind] += 1
    old = match.group(0); new = f'{kind} 3.{counts[kind]}.'
    for run in p.runs:
        if old in run.text:
            run.text = run.text.replace(old, new, 1)
            break
doc.save(OUT)
print(OUT)
