"""Rewrite section 3.2 in concise technical Vietnamese; retain game exhibits."""
from copy import deepcopy
from pathlib import Path
import re
from docx import Document
from docx.text.paragraph import Paragraph
from docx.oxml.ns import qn
from docx.shared import Pt

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_V2_THEO_FORM_MAU_3_2.docx'
OUT = ROOT / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/GDD_V2_VAN_PHONG_KY_THUAT.docx'
doc = Document(SRC)
body = doc.element.body
groups = {}
headings = {}
current = None
for node in list(body):
    if node.tag == qn('w:p'):
        text = Paragraph(node, doc._body).text
        style = node.xpath('./w:pPr/w:pStyle')
        if style and style[0].get(qn('w:val')) == 'Heading3' and re.match(r'^3\.2\.\d+\.', text):
            current = int(text.split('.')[2]); headings[current] = text; groups[current] = []
            continue
    if current and node is not body.sectPr:
        keep = node.tag == qn('w:tbl') or (node.tag == qn('w:p') and
            (bool(node.xpath('.//w:drawing')) or bool(node.xpath('.//m:oMath')) or
             bool(re.match(r'^(Bảng|Hình) 3\.\d+\.', text))))
        if keep: groups[current].append(deepcopy(node))
assert len(groups) == 15
for node in list(body):
    if node is not body.sectPr: body.remove(node)

doc.add_heading('3.2. TÀI LIỆU THIẾT KẾ TRÒ CHƠI', level=2)

CONTENT = {
1: [
    'Mục tiêu chiến dịch: xây và nâng tháp để chặn toàn bộ đợt quái; giữ máu căn cứ trên 0.',
    'Mục tiêu đấu hạng: bảo vệ căn cứ của mình và gửi quân sang căn cứ đối phương.',
    'Vòng chơi: chọn chế độ → vào trận → chi tài nguyên → quan sát tuyến → điều chỉnh chiến thuật → xem kết quả.',
    'Kết quả: chiến dịch ghi sao và mở màn; đấu hạng ghi thắng, thua hoặc hòa và tính Elo.'
],
2: [
    'Bối cảnh: các tiền đồn nằm quanh nguồn năng lượng cổ; sinh vật trở nên hung hãn khi nguồn năng lượng bị xáo trộn.',
    'Vai trò người chơi: chỉ huy bảo vệ các căn cứ và lần theo nguồn gốc các đợt tấn công.',
    'Tiến trình: tàn tích và rừng → hẻm núi → khu dân cư → sa mạc → vùng tuyết → đầm lầy → núi lửa.',
    'Đấu hạng là cuộc diễn tập đối kháng giữa hai chỉ huy; kết quả không thay đổi diễn tiến chiến dịch.'
],
3: [
    'Thiết bị: dùng chuột để chọn nút, điểm xây, tháp, quân và tuyến; dùng bàn phím để nhập văn bản.',
    'Xây tháp: chọn điểm trống → chọn loại tháp → xác nhận. Hệ thống trừ vàng và đặt tháp nếu lệnh hợp lệ.',
    'Nâng cấp hoặc bán: chọn tháp đã xây → chọn thao tác. Giao diện cập nhật chỉ số, vàng và trạng thái điểm xây.',
    'Đấu hạng: chọn nhóm quân và tuyến gửi; lệnh gửi bị từ chối khi chưa mở giai đoạn tấn công hoặc thiếu năng lượng.'
],
4: [
    'Nền tảng phát triển: Unity 6.3 LTS; bản chơi trên máy tính Windows.',
    'Trực tuyến: Photon Fusion 2 quản lý phòng và đồng bộ trận; Supabase xử lý tài khoản và dữ liệu người chơi.',
    'Thiết bị sử dụng: màn hình, chuột, bàn phím; loa dùng để nghe nhạc và hiệu ứng.',
    'Yêu cầu mạng: cần Internet để xác thực và dùng các chức năng trực tuyến. Cấu hình phần cứng tối thiểu cần đo trên bản build trước khi công bố.'
],
5: [
    'Chiến dịch: quái lọt tuyến làm giảm máu căn cứ. Thắng khi hết các đợt quái và căn cứ còn máu; thua khi máu căn cứ về 0.',
    'Đấu hạng: mỗi bên có 20 máu căn cứ. Hết máu hoặc đầu hàng thì thua. Hết 420 giây, bên còn nhiều máu hơn thắng; bằng máu thì hòa.',
    'Xây dựng: mỗi điểm chỉ đặt một tháp; không thể xây hoặc nâng nếu thiếu vàng; tháp cấp tối đa không thể nâng tiếp.',
    'Mở màn: phải hoàn thành màn trước và đạt ít nhất một sao. Lệnh không hợp lệ không trừ tài nguyên.'
],
6: [
    'Vàng trong trận: dùng xây, nâng tháp và công trình hỗ trợ; số dư được tính theo từng trận.',
    'Năng lượng trong đấu hạng: dùng gửi quân và đổi tuyến; tự hồi theo thời gian.',
    'Tinh thể tài khoản: dùng mua sản phẩm trong cửa hàng; giao dịch yêu cầu xác nhận.',
    'Elo: điểm xếp hạng dùng để ghép đối thủ và hiển thị thứ hạng; không dùng để mua vật phẩm.'
],
7: [
    'Chiến dịch gồm các màn từ Level 01 đến Level 09 trong nội dung hiện có.',
    'Mỗi màn thay đổi bản đồ, đường đi, quái hoặc nhịp đợt; độ khó tăng theo tiến trình.',
    'Thắng màn ghi số sao cao nhất. Đạt từ một sao ở màn trước thì mở màn sau.',
    'Đấu hạng không phụ thuộc tiến trình chiến dịch; kết quả trận cập nhật Elo sau khi được chốt.'
],
8: [
    'Bản đồ quy định tuyến di chuyển và các điểm xây hợp lệ.',
    'Tháp cung bắn nhanh; tháp phép hiệu quả với quân giáp; tháp đá gây sát thương vùng.',
    'Quái thường tạo sức ép theo số lượng hoặc tốc độ. Boss có máu và luật riêng theo màn.',
    'Trong đấu hạng, người chơi gửi nhóm quân cơ bản, nhanh hoặc giáp; mỗi nhóm có giá năng lượng, máu và thời gian đi đường riêng.',
    'Vật phẩm ngoại hình thay đổi hình hoặc hiệu ứng; không tăng chỉ số chiến đấu trong đấu hạng.'
],
9: [
    'Màn hình chính: bắt đầu chơi, đăng nhập, mở hồ sơ và các mục phụ.',
    'Doanh trại: nút Tấn công là hành động chính; các nút khác mở cửa hàng, tin tức, hồ sơ, cài đặt, bạn bè hoặc chat.',
    'Chọn chế độ: dẫn tới chiến dịch hoặc đấu hạng. Các màn con có nút quay lại.',
    'Cửa hàng: chọn nhóm sản phẩm → xem thông tin → xác nhận mua hoặc trang bị.',
    'Kết quả trận: hiển thị thắng/thua, thông số hai bên và nút Về sảnh.'
],
10: [
    'HUD chiến dịch hiển thị máu căn cứ, vàng, số đợt quái và cảnh báo đợt kế tiếp.',
    'Điểm xây hiển thị loại tháp và giá; tháp đã xây hiển thị nâng cấp, bán và thao tác liên quan.',
    'Nút điều khiển gồm tạm dừng, thay đổi tốc độ và chơi lại.',
    'HUD đấu hạng bổ sung năng lượng, tuyến gửi quân, máu hai căn cứ và thời gian còn lại.'
],
11: [
    'Hình ảnh: đồ họa 2D nhìn từ trên xuống; tháp, quái và nút có viền rõ để dễ nhận biết.',
    'Giao diện: nền gỗ, góc bọc kim loại; cam dành cho thao tác chính, xanh và tím phân biệt hai loại tinh thể.',
    'Hoạt ảnh: thể hiện di chuyển, tấn công, trúng đòn và kết quả.',
    'Âm thanh: nhạc nền theo màn; hiệu ứng cho thao tác, tấn công, cảnh báo và thắng/thua. Người chơi chỉnh âm lượng trong Cài đặt.'
],
12: [
    'Chiến dịch: còn ít nhất 20 máu khi thắng được 3 sao; 16–19 máu được 2 sao; 1–15 máu được 1 sao; thua được 0 sao.',
    'Hệ thống lưu số sao cao nhất của mỗi màn và dùng sao để mở màn tiếp theo.',
    'Đấu hạng: bắt đầu ở 1.000 Elo. Thắng, hòa và thua lần lượt có kết quả tính điểm là 1; 0,5; 0.',
    'Elo thay đổi theo công thức tại bảng quy tắc đấu hạng; trận phòng riêng không tính Elo.'
],
13: [
    'Chiến dịch giới thiệu tháp, tuyến và tài nguyên qua các màn tăng dần độ khó.',
    'Đấu hạng yêu cầu cân đối vàng phòng thủ với năng lượng tấn công và phản ứng theo hai tuyến.',
    'Trước mỗi thao tác, người chơi cần thấy mục tiêu, giá và số dư. Sau thao tác, giao diện cho biết lệnh thành công hoặc lý do bị từ chối.'
],
14: [
    'Kiểm thử trận đấu hạng giữa hai máy: ghép trận, xác nhận, đồng bộ lệnh, mất kết nối và quay về sảnh.',
    'Hoàn thiện ghi kết quả Elo bằng máy chủ có quyền xác thực để tránh ghi trùng hoặc sửa kết quả từ máy người chơi.',
    'Mở rộng bản đồ, tháp, quái và boss sau khi cân bằng bộ luật hiện tại.',
    'Tích hợp thanh toán và đối soát giao dịch trước khi bật nạp tiền thật.'
],
15: [
    'Quái chiến dịch xuất hiện theo đợt và đi theo tuyến của từng màn.',
    'Khi quái lọt tới căn cứ, hệ thống giảm máu căn cứ theo cấu hình của loại quái. Boss dùng luật riêng nếu màn có thiết lập.',
    'Trong đấu hạng, quân gửi sang sân đối phương chỉ bị tháp tấn công sau thời gian cảnh báo, khi đã qua nửa đường và ở trong tầm bắn.',
    'Số quân còn sống đến cuối tuyến quyết định sát thương gây lên căn cứ đối phương.'
]}

for n in range(1,16):
    doc.add_heading(headings[n], level=3)
    for line in CONTENT[n]:
        p = doc.add_paragraph(style='List Bullet')
        p.add_run(line)
    for node in groups[n]: body.insert(len(body)-1, deepcopy(node))

counts = {'Bảng':0, 'Hình':0}
for p in doc.paragraphs:
    match = re.match(r'^(Bảng|Hình) 3\.\d+\.', p.text)
    if not match: continue
    kind = match.group(1); counts[kind] += 1
    old = match.group(0); new = f'{kind} 3.{counts[kind]}.'
    for run in p.runs:
        if old in run.text:
            run.text = run.text.replace(old, new, 1); break
doc.save(OUT)
print(OUT)
