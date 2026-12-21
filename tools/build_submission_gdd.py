"""Build the Vietnamese submission GDD from inspected project data and real screenshots."""
from pathlib import Path
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.style import WD_STYLE_TYPE
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from PIL import Image as RasterImage, ImageDraw, ImageFont

R = Path(__file__).resolve().parents[1]
O = R / 'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT'
S = R / 'Docs/Validation/FullGameTest/Screenshots'
O.mkdir(parents=True, exist_ok=True)
d = Document(); sec=d.sections[0]
sec.page_width=Cm(21);sec.page_height=Cm(29.7)
sec.left_margin=Cm(3.5);sec.right_margin=Cm(2);sec.top_margin=Cm(2);sec.bottom_margin=Cm(2)
styles=d.styles
normal=styles['Normal'];normal.font.name='Times New Roman';normal.font.size=Pt(13)
normal.paragraph_format.line_spacing=1.35
normal.paragraph_format.space_after=Pt(6)
for name,size,bold in [('Title',20,True),('Heading 1',16,True),('Heading 2',14,True),('Heading 3',13,True)]:
    st=styles[name];st.font.name='Times New Roman';st.font.size=Pt(size);st.font.bold=bold
    st.font.color.rgb=RGBColor(30,30,30);st.paragraph_format.space_before=Pt(13);st.paragraph_format.space_after=Pt(6)
if 'Table Text' not in styles: styles.add_style('Table Text',WD_STYLE_TYPE.PARAGRAPH)
tt=styles['Table Text'];tt.font.name='Times New Roman';tt.font.size=Pt(11)
tt.paragraph_format.line_spacing=1.1;tt.paragraph_format.space_after=Pt(0)

chapter=0;tables={};figures={}
def h1(t):
    global chapter
    chapter+=1;tables[chapter]=0;figures[chapter]=0
    d.add_heading(f'{chapter}. {t.upper()}',1)
def h2(t): d.add_heading(t,2)
def p(t):
    q=d.add_paragraph(t);q.alignment=WD_ALIGN_PARAGRAPH.JUSTIFY
    return q
def bullet(t): d.add_paragraph(t,style='List Bullet')
def table(title,head,rows,widths=None):
    tables[chapter]+=1
    c=d.add_paragraph();c.alignment=WD_ALIGN_PARAGRAPH.CENTER;c.paragraph_format.keep_with_next=True
    r=c.add_run(f'Bảng {chapter}.{tables[chapter]}');r.bold=True
    c.add_run('. '+title)
    t=d.add_table(rows=1, cols=len(head));t.alignment=WD_TABLE_ALIGNMENT.CENTER;t.style='Table Grid'
    for i,x in enumerate(head):t.rows[0].cells[i].text=x
    for row in rows:
        cells=t.add_row().cells
        for i,x in enumerate(row):cells[i].text=str(x)
    for j,row in enumerate(t.rows):
        for i,cell in enumerate(row.cells):
            cell.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
            if widths:cell.width=Cm(widths[i])
            for para in cell.paragraphs:
                para.style='Table Text'
                for run in para.runs:run.bold=(j==0)
            if j==0:
                sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'E7E3DA');cell._tc.get_or_add_tcPr().append(sh)
    d.add_paragraph().paragraph_format.space_after=Pt(0)
def image(name,caption):
    path=S/name if (S/name).exists() else R/name
    if not path.exists():return
    figures[chapter]+=1
    q=d.add_paragraph();q.alignment=WD_ALIGN_PARAGRAPH.CENTER
    q.add_run().add_picture(str(path),width=Cm(14.7))
    c=d.add_paragraph();c.alignment=WD_ALIGN_PARAGRAPH.CENTER
    c.paragraph_format.space_after=Pt(8)
    r=c.add_run(f'Hình {chapter}.{figures[chapter]}');r.bold=True;c.add_run('. '+caption)
def ranked_flow():
    path=O/'so_do_dau_hang.png'
    im=RasterImage.new('RGB',(1500,300),'white');draw=ImageDraw.Draw(im)
    font=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',24)
    steps=[('Tìm đối thủ','Lệch ≤ 200 Elo'),('Xác nhận','12 giây'),('Chuẩn bị','20 giây'),('Giao chiến','Tối đa 420 giây'),('Kết quả','Thắng / hòa / thua')]
    for i,(a,b) in enumerate(steps):
        x=12+i*300;y=65
        draw.rounded_rectangle((x,y,x+250,y+140),radius=16,fill='#F3E7D3',outline='#79532F',width=4)
        for j,line in enumerate((a,b)):
            box=draw.textbbox((0,0),line,font=font);tw=box[2]-box[0]
            draw.text((x+125-tw/2,y+35+j*45),line,font=font,fill='#2B241E')
        if i<4:
            draw.line((x+252,y+70,x+285,y+70),fill='#79532F',width=5)
            draw.polygon([(x+285,y+70),(x+273,y+62),(x+273,y+78)],fill='#79532F')
    im.save(path)
    image(str(path.relative_to(R)),'Luồng xử lý một trận đấu hạng.')

for _ in range(5):d.add_paragraph('')
cover=d.add_paragraph();cover.alignment=WD_ALIGN_PARAGRAPH.CENTER
cover.paragraph_format.space_after=Pt(22)
r=cover.add_run('ĐỒ ÁN TỐT NGHIỆP');r.bold=True;r.font.size=Pt(18)
cover=d.add_paragraph();cover.alignment=WD_ALIGN_PARAGRAPH.CENTER
cover.paragraph_format.space_after=Pt(16)
r=cover.add_run('TÀI LIỆU THIẾT KẾ TRÒ CHƠI');r.bold=True;r.font.size=Pt(18)
cover=d.add_paragraph();cover.alignment=WD_ALIGN_PARAGRAPH.CENTER
cover.paragraph_format.space_after=Pt(30)
r=cover.add_run('DATN TOWER DEFENSE');r.bold=True;r.font.size=Pt(22)
cover=d.add_paragraph();cover.alignment=WD_ALIGN_PARAGRAPH.CENTER
cover.add_run('Thể loại: thủ thành chiến thuật • Đấu hạng trực tuyến')
for _ in range(7):d.add_paragraph('')
cover=d.add_paragraph();cover.alignment=WD_ALIGN_PARAGRAPH.CENTER
cover.add_run('Năm 2026')
d.add_page_break()

h1('Tổng quan trò chơi')
h2('1.1. Ý tưởng và định vị')
p('DATN Tower Defense là trò chơi thủ thành chiến thuật gồm hai hình thức chơi. Ở chế độ chiến dịch, người chơi bảo vệ căn cứ trước các đợt quái đi theo tuyến đường của từng màn. Họ chọn điểm xây, kết hợp và nâng cấp tháp để ngăn quái lọt qua; hoàn thành màn khi vượt qua các đợt tấn công mà căn cứ vẫn còn máu. Mỗi màn thay đổi địa hình, đường đi và đội hình quái, tạo bài toán phòng thủ riêng.')
p('Đấu hạng trực tuyến là hình thức chơi chính. Hai chỉ huy bước vào một trận đối kháng trên sân đối xứng. Mỗi người vừa dùng vàng bố trí tháp bảo vệ căn cứ của mình, vừa dùng năng lượng gửi quân theo hai tuyến sang căn cứ đối phương. Người chơi phải cân nhắc giữa phòng thủ và tấn công, chọn loại quân, tuyến đường và thời điểm triển khai để giành chiến thắng. Chiến dịch là chế độ chơi độc lập, đồng thời giúp người chơi làm quen với tháp, quái và cách đọc đường đi trước khi tham gia đấu hạng.')
table('Định vị sản phẩm',['Nội dung','Thiết kế'],[
('Thể loại','Thủ thành kết hợp tấn công chiến thuật, góc nhìn từ trên xuống'),('Trọng tâm','Đấu hạng trực tuyến 1 đấu 1'),('Chế độ phụ','Chiến dịch phòng thủ theo màn'),('Nền tảng','Máy tính sử dụng Unity'),('Người chơi mục tiêu','Phù hợp với nhiều lứa tuổi; tập trung vào người chơi trẻ yêu thích chiến thuật'),('Phong cách hình ảnh','Hoạt họa 2D, đường viền rõ, chất liệu gỗ và kim loại, màu sắc gần gũi')])
h2('1.2. Mục tiêu trải nghiệm')
p('Trong mỗi trận, người chơi cần nhận biết tuyến địch sắp đến, chọn vị trí và loại tháp phù hợp, tích năng lượng để tạo sức ép ở tuyến bên kia, rồi điều chỉnh cách phòng thủ hoặc tấn công theo diễn biến. Trận đấu có nhịp tăng dần và kết thúc hữu hạn để phù hợp phiên chơi ngắn.')

h1('Bối cảnh và mạch truyện')
h2('2.1. Thế giới trò chơi')
p('Thế giới trò chơi gồm các tiền đồn nối nhau quanh một nguồn năng lượng cổ. Khi nguồn năng lượng bị xáo trộn, sinh vật hoang dã trở nên hung hãn và tràn qua các tuyến phòng thủ. Các chỉ huy được điều tới bảo vệ căn cứ, thu thập hiểu biết về địa hình và xây dựng lực lượng. Trong đấu hạng, các chỉ huy tranh quyền kiểm soát tuyến tiếp vận bằng một cuộc diễn tập đối kháng có luật chung; câu chuyện chiến dịch giải thích nguồn gốc của tháp, quái và bản đồ mà họ sử dụng.')
h2('2.2. Diễn tiến chiến dịch')
table('Mạch truyện theo chặng',['Chặng','Sự kiện','Vai trò trong trải nghiệm'],[
('Khởi đầu','Tiền đồn ở Tàn Tích Cổ Ngữ bị tấn công; người chơi học dựng tháp và giữ căn cứ.','Hướng dẫn vòng lặp phòng thủ.'),('Mở rộng','Dấu vết quái dẫn qua rừng và hẻm núi; đường đi và thành phần địch thay đổi.','Buộc người chơi chọn tháp theo mục tiêu.'),('Giữ tuyến','Các khu dân cư và sa mạc bị đe dọa đồng thời.','Tăng yêu cầu quản lý tài nguyên và nhiều hướng.'),('Truy nguồn','Qua vùng tuyết và đầm lầy, lực lượng phòng thủ lần theo nguồn năng lượng.','Giới thiệu áp lực thời điểm và đội hình phức tạp.'),('Đối đầu','Tại khu vực núi lửa, người chơi chặn đợt công kích lớn và phong tỏa nguồn xáo trộn.','Kết thúc chặng cốt truyện hiện có; mở khả năng mở rộng chiến dịch.')])
h2('2.3. Kịch bản hình ảnh')
table('Kịch bản hình ảnh cho phần mở đầu',['Cảnh','Hình ảnh và hành động','Thông tin truyền đạt'],[
('1','Toàn cảnh tiền đồn yên tĩnh; tháp canh và hàng rào hiện rõ.','Giới thiệu nơi người chơi phải bảo vệ.'),('2','Một tinh thể phát sáng giữa tàn tích; mặt đất rung, quái xuất hiện ở lối vào.','Nguyên nhân trực tiếp của cuộc tấn công.'),('3','Chỉ huy đặt tháp đầu tiên ở điểm xây.','Giới thiệu thao tác xây dựng.'),('4','Quái đi theo đường; tháp tự động khai hỏa.','Cho thấy phạm vi bắn và hướng tiến quân.'),('5','Một quái lọt qua, căn cứ mất máu.','Làm rõ điều kiện thất bại.'),('6','Người chơi nâng cấp và phối hợp các loại tháp để chặn đợt cuối.','Đưa ra bài học chiến thuật.'),('7','Tiền đồn được giữ vững; bản đồ mở chặng kế tiếp, đồng thời mời người chơi thử đối kháng.','Kết nối chiến dịch với đấu hạng.')])

h1('Cấu trúc trải nghiệm')
h2('3.1. Luồng chính')
p('Từ màn hình chính, người chơi đăng nhập hoặc dùng tài khoản thử, vào doanh trại chỉ huy rồi chọn Tấn công. Màn chọn chế độ đưa người chơi tới chiến dịch hoặc đấu hạng. Với đấu hạng, người chơi xem thông tin chế độ, tìm hoặc tạo phòng, xác nhận tham gia trận, chơi tới khi có kết quả rồi trở về sảnh. Hồ sơ, cửa hàng, tin tức và cài đặt là các nhánh hỗ trợ, không cắt ngang trận đang diễn ra.')
image('001-MainMenu-initial.png','Màn hình chính của trò chơi.')
image('031-CommandCamp-initial.png','Doanh trại chỉ huy, điểm xuất phát của các hoạt động.')
image('037-ModeSelect-initial.png','Màn chọn chế độ sau khi bấm Tấn công.')
h2('3.2. Các chế độ')
table('Vai trò của từng chế độ',['Chế độ','Mục tiêu','Kết quả'],[
('Đấu hạng','Đánh bại một chỉ huy khác theo luật đối xứng.','Tính thắng, thua hoặc hòa; cập nhật điểm xếp hạng khi trận có xếp hạng.'),('Chiến dịch','Giữ căn cứ trước các đợt quái theo thiết kế từng màn.','Mở hoặc hoàn thành chặng chiến dịch; luyện dùng tháp và tài nguyên.')])

h1('Luật đấu hạng')
h2('4.1. Tìm đối thủ và xác nhận trận')
p('Khi người chơi bấm Tìm trận, hệ thống kết nối Photon Fusion 2 và tìm một phòng đấu hạng còn chỗ. Mỗi phòng nhận tối đa hai người. Chỉ ghép hai người dùng cùng phiên bản luật và có điểm Elo chênh không quá 200. Nếu không tìm được người phù hợp hoặc kết nối thất bại, hệ thống tiếp tục tìm và báo trạng thái trên màn hình thay vì đưa người chơi vào trận không hợp lệ.')
p('Khi tìm thấy đối thủ, hai bên có 12 giây để chấp nhận. Trận chỉ bắt đầu khi cả hai đã xác nhận; nếu một người từ chối hoặc hết thời gian, lượt ghép đó bị hủy và người còn lại quay lại hàng chờ. Phòng riêng dùng mã năm chữ số: chủ phòng tạo phòng, người thứ hai nhập mã, cả hai chọn Sẵn sàng rồi mới vào trận. Trận phòng riêng không tính Elo.')
ranked_flow()
h2('4.2. Mục tiêu và không gian trận đấu')
p('Một trận đấu hạng hiện được thiết kế cho hai người. Mỗi người có một căn cứ với 20 máu, sáu vị trí xây tháp và hai tuyến gửi quân. Sân hai bên được bố trí đối xứng. Người chơi dùng vàng để xây hoặc nâng tháp, dùng năng lượng để gửi quân sang đối phương. Quân đi theo đường cố định; khi tới căn cứ địch, mỗi quân còn sống gây sát thương. Tháp chỉ bắn quân địch đã đi qua nửa đường, hết thời gian cảnh báo và nằm trong tầm bắn của tháp.')
h2('4.3. Trình tự một trận')
table('Các giai đoạn trận đấu',['Thời điểm','Quy tắc'],[
('0–20 giây','Giai đoạn chuẩn bị: hai bên bố trí phòng thủ; chưa gửi quân.'),('Từ giây 20','Mở gửi quân, hai bên vừa thủ vừa tấn công.'),('Từ giây 270','Năng lượng hồi nhanh hơn, thúc đẩy quyết định tấn công.'),('Từ giây 330','Quân lọt vào căn cứ gây gấp đôi sát thương.'),('Giây 420','Trận kết thúc theo lượng máu căn cứ còn lại nếu chưa bên nào bị hạ.')])
p('Trận kết thúc ngay khi một căn cứ còn 0 máu hoặc người chơi đầu hàng. Nếu hết thời gian, bên còn nhiều máu hơn thắng; bằng máu là hòa. Màn kết quả thể hiện chỉ số của cả hai bên và nút Về sảnh. Màn này không cung cấp nút Trận mới.')
h2('4.4. Tài nguyên và xây dựng')
p('Mỗi bên bắt đầu với 120 vàng, 40 năng lượng; sức chứa năng lượng là 60. Cứ 10 giây người chơi nhận thêm 12 vàng. Năng lượng hồi 5 mỗi giây và tăng lên 7 mỗi giây từ phút 4:30. Người chơi có thể bỏ 80 vàng xây trại một lần để tăng sức chứa năng lượng từ 60 lên 80. Vàng và năng lượng được chi độc lập, vì vậy dồn tài nguyên vào phòng thủ sẽ làm chậm khả năng tấn công và ngược lại.')
table('Tháp trong luật đấu hạng',['Tháp','Giá xây','Đặc điểm'],[
('Cung','45 vàng','Bắn nhanh; sát thương 15 lên mục tiêu thường, 5 lên quân giáp.'),('Phép','55 vàng','Sát thương 16 lên mục tiêu thường, 28 lên quân giáp.'),('Đá','65 vàng','Bắn theo vùng, gây 17 sát thương lên mục tiêu chính và tác động lên nhóm gần đó.')])
p('Mỗi tháp có tối đa ba cấp. Nâng từ cấp một lên cấp hai tốn 40 vàng; từ cấp hai lên cấp ba tốn 60 vàng. Mỗi cấp nâng thêm 5 sát thương theo luật hiện tại. Người chơi chọn một trong sáu điểm trống để xây; điểm đã có tháp chỉ cho phép nâng cấp khi đủ vàng và chưa đạt cấp tối đa.')
h2('4.5. Gửi quân và đổi tuyến')
table('Các nhóm quân có thể gửi',['Nhóm','Giá năng lượng','Số quân','Máu mỗi quân','Thời gian đi hết đường'],[
('Quân cơ bản','16','3','30','23 giây'),('Quân nhanh','22','2','20','15 giây'),('Quân giáp','28','1','85','30 giây')])
p('Khi gửi quân, người chơi chọn một trong hai tuyến. Một nhóm vừa được gửi có thông báo trước trong 2 giây. Trước điểm rẽ, người chơi có thể đổi tuyến đúng một lần cho nhóm của mình với giá 8 năng lượng; thao tác đổi tuyến tạo cảnh báo 1,5 giây. Quy tắc này biến việc quan sát đối phương thành lựa chọn chiến thuật: gửi quân nhanh để thử tuyến hở, quân giáp để hút hỏa lực hoặc đổi hướng khi đối thủ dồn tháp vào một bên.')
h2('4.6. Thuật toán xử lý trong trận')
p('Trận được cập nhật mười lần mỗi giây. Mỗi lệnh gửi từ giao diện được kiểm tra phía chủ phòng: người gửi có đúng quyền điều khiển bên đó hay không, trận đã kết thúc chưa, vị trí hoặc tuyến có hợp lệ không và người chơi có đủ tài nguyên không. Lệnh không hợp lệ không làm thay đổi trạng thái; giao diện báo lý do để người chơi điều chỉnh.')
table('Thứ tự xử lý mỗi nhịp trận',['Thứ tự','Xử lý','Kết quả'],[
('1','Tăng bộ đếm thời gian; cấp vàng mỗi 10 giây và hồi năng lượng mỗi giây.','Tài nguyên hai bên được cập nhật theo cùng luật.'),
('2','Tháp đủ thời gian bắn tìm nhóm quân địch hợp lệ trong tầm; trừ máu quân.','Quân bị tiêu diệt được loại khỏi đường đi.'),
('3','Giảm thời gian cảnh báo của nhóm mới gửi hoặc đổi tuyến; nhóm hết cảnh báo mới di chuyển.','Người phòng thủ có thời gian quan sát hướng tấn công.'),
('4','Nhóm tới cuối đường gây sát thương bằng số quân còn sống; từ giây 330 nhân đôi.','Máu căn cứ giảm nhưng không xuống dưới 0.'),
('5','Kiểm tra căn cứ về 0 máu hoặc đủ 420 giây; chốt thắng, hòa, thua.','Ngừng nhận lệnh và chuyển sang kết quả.')])
p('Tháp cung bắn mỗi 0,7 giây, tháp phép mỗi 1,1 giây và tháp đá mỗi 1,6 giây khi có mục tiêu hợp lệ. Tháp đá tác động các nhóm trong vùng gần mục tiêu đã chọn. Mỗi nhóm quân có số lượng và máu của quân đi đầu; khi quân đi đầu hết máu, số lượng nhóm giảm một. Vì vậy một nhóm ba quân có thể tới căn cứ với ít hơn ba quân, và sát thương lên căn cứ chỉ tính những quân còn sống.')
h2('4.7. Tính điểm xếp hạng')
p('Trận có xếp hạng dùng điểm Elo. Mỗi người bắt đầu từ mốc 1.000 điểm trong cấu hình mặc định. Xác suất thắng dự kiến của người A được tính bằng 1 / [1 + 10^((Elo B − Elo A) / 400)]. Kết quả thực tế của A là 1 nếu thắng, 0,5 nếu hòa và 0 nếu thua. Điểm thay đổi của A bằng giá trị làm tròn của 24 × (kết quả thực tế − xác suất dự kiến); điểm của B thay đổi ngược dấu. Trận phòng riêng không thay đổi Elo.')
p('Ví dụ hai người cùng 1.000 Elo có xác suất thắng dự kiến bằng 0,5. Người thắng được cộng 12 điểm, người thua bị trừ 12 điểm; hòa không đổi điểm. Điểm chỉ được chốt sau khi đã xác định kết quả trận.')
image('043-RankedOverview-initial.png','Tổng quan đấu hạng và lối vào các chức năng liên quan.')
image('047-RankedLobby-initial.png','Sảnh chờ trước trận đấu hạng.')

h1('Chế độ chiến dịch')
h2('5.1. Mục tiêu và cách chơi')
p('Ở chiến dịch, người chơi chọn một màn trên bản đồ, đọc thông tin màn và vào trận. Quái xuất hiện theo các đợt định trước, đi theo tuyến được thiết kế sẵn. Người chơi đặt tháp tại các vị trí xây, quan sát tầm bắn và nâng cấp để chặn quái trước khi chúng tới căn cứ. Qua màn khi hoàn thành các đợt mà căn cứ vẫn còn máu; thất bại khi căn cứ bị phá. Chiến dịch là nơi học ưu, nhược điểm của từng loại tháp và chuẩn bị cho đấu hạng.')
h2('5.2. Cấu trúc nội dung hiện có')
table('Các khu vực chiến dịch',['Màn','Bối cảnh và nhiệm vụ'],[
('Level 01–04','Mở đầu tại tàn tích, rừng và hẻm núi; đưa người chơi từ một tuyến sang nhiều tuyến.'),('Level 05','Giữ tuyến dân cư trước đội hình quái đa dạng.'),('Level 06','Phòng thủ tại vùng sa mạc, ưu tiên chọn vị trí tháp theo địa hình.'),('Level 07','Chống các đợt quái ở vùng tuyết, thích ứng với áp lực tăng dần.'),('Level 08','Giữ tuyến ở đầm lầy, quản lý nhiều đợt và nhịp nâng cấp.'),('Level 09','Đối đầu đợt công kích lớn ở khu vực núi lửa; kết thúc chặng chiến dịch hiện có.')])
image('038-CampaignMap-initial.png','Bản đồ chọn màn chiến dịch.')
image('Level09-ready.png','Một màn chiến dịch trong trạng thái sẵn sàng chơi.')

h1('Nhân vật, tháp và vật phẩm')
h2('6.1. Vai trò các đơn vị')
p('Các tháp phân vai theo kiểu mục tiêu. Tháp cung đáp ứng tốt với quái thường và số lượng vừa; tháp phép xử lý mục tiêu có giáp; tháp đá tạo sát thương trên vùng, hiệu quả khi nhiều quân đi gần nhau. Ở chế độ chiến dịch, dữ liệu tháp và quái được tổ chức theo từng cấu hình riêng cho các màn. Người chơi cần đọc mô tả và thử bố trí thay vì chỉ nâng một tháp duy nhất.')
h2('6.2. Vật phẩm ngoại hình')
p('Cửa hàng phân nhóm skin quái, skin tháp và vật phẩm. Skin tháp thay đổi hình thức tháp và hiệu ứng đi kèm theo sản phẩm; skin quái thay đổi diện mạo sinh vật. Hệ thống mua, sở hữu và trang bị được thể hiện trong giao diện. Thiết kế đấu hạng giữ nguyên luật chỉ số giữa hai bên; ngoại hình không tạo lợi thế chiến đấu.')
image('Assets/_GAME/Art/UI/ShopPreviews/tower-0.png','Tài nguyên minh họa tháp được dùng trong cửa hàng.')
image('022-Shop-initial.png','Cửa hàng với danh sách sản phẩm và khung thông tin bên phải.')

h1('Kinh tế và tiến trình')
h2('7.1. Hai lớp tài nguyên')
table('Tài nguyên và mục đích sử dụng',['Tài nguyên','Phạm vi','Công dụng'],[
('Vàng trong trận','Chỉ tồn tại trong trận đấu','Xây tháp, nâng cấp và xây trại.'),('Năng lượng trong trận','Chỉ tồn tại trong trận đấu','Gửi quân và đổi tuyến.'),('Tinh thể tài khoản','Ngoài trận','Mua sản phẩm cửa hàng theo giá hiển thị.'),('Điểm Elo','Đấu hạng','Thể hiện kết quả cạnh tranh và thứ hạng.')])
p('Giá skin và vật phẩm được hiển thị ngay trên nút thao tác để người chơi hiểu chi phí trước khi xác nhận. Nạp tiền thật chưa thuộc luồng thanh toán của bản thiết kế hiện tại; dấu cộng ở ví mở màn nạp thử hoặc thông báo tương ứng. Tài liệu không coi thao tác thử là giao dịch thực.')
h2('7.2. Tiến trình người chơi')
p('Người chơi có hồ sơ chỉ huy gồm tên, hình đại diện và thông tin xếp hạng. Tên có thể đổi sau bước xác nhận và chịu khoảng chờ 30 ngày giữa các lần đổi. Hình đại diện được chọn trong bộ biểu tượng theo phong cách của trò chơi. Khi đăng nhập, dữ liệu người chơi được đồng bộ với tài khoản; tài khoản thử giúp kiểm tra giao diện khi chưa thiết lập đầy đủ dịch vụ trực tuyến.')
image('011-CommanderProfile-initial.png','Hồ sơ chỉ huy với thông tin nhận diện người chơi.')

h1('Thiết kế giao diện và thao tác')
h2('8.1. Nguyên tắc bố cục')
p('Giao diện ưu tiên hành động chính bằng kích thước và độ tương phản: nút Tấn công lớn ở doanh trại, nhóm thông tin tài khoản và tài nguyên ở mép trên, các lối vào cửa hàng và tin tức tách khỏi khu vực chiến đấu. Nút phụ dùng cùng chất liệu gỗ, kim loại và phông chữ với màn chính. Nội dung vượt chiều cao vùng hiển thị phải có khả năng cuộn; chữ không được đè lên viền, hình hay nút.')
h2('8.2. Bản đồ thao tác')
table('Các màn hình chính và thao tác',['Màn hình','Thao tác chính','Kết quả'],[
('Màn hình chính','Chơi; đăng nhập; đăng ký; quên mật khẩu','Vào doanh trại hoặc hoàn thành luồng tài khoản.'),('Doanh trại','Tấn công; hồ sơ; cửa hàng; tin tức; cài đặt','Mở đúng màn hoặc hộp thông báo tương ứng.'),('Chọn chế độ','Chiến dịch; đấu hạng; quay lại','Chuyển tới bản đồ chiến dịch hoặc tổng quan đấu hạng.'),('Cửa hàng','Chọn nhóm; chọn sản phẩm; mua; trang bị; quay lại','Cập nhật khung chi tiết và trạng thái sản phẩm.'),('Hồ sơ','Đổi hình đại diện; đổi tên; quay lại','Lưu thay đổi sau xác nhận.'),('Sảnh đấu hạng','Tạo/tìm phòng; sẵn sàng; rời phòng','Bắt đầu trận khi đủ điều kiện hoặc trở về màn trước.'),('Kết quả trận','Xem chỉ số hai bên; Về sảnh','Trở về doanh trại hoặc sảnh liên quan.')])
h2('8.3. Xác thực tài khoản')
p('Luồng đăng ký gồm email, tên tài khoản, mật khẩu và xác nhận mật khẩu. Quên mật khẩu đi theo thứ tự: nhập email, gửi mã, nhập mã xác minh, nhập mật khẩu mới, xác nhận mật khẩu mới rồi đăng nhập lại. Các trường báo lỗi ngay tại vị trí người dùng cần sửa. Bản giao diện thử có tài khoản admin với mật khẩu 123456 để kiểm tra thao tác; tài khoản này không phải cấu hình phát hành.')
h2('8.4. Bạn bè và trò chuyện')
p('Ở doanh trại, danh sách bạn bè và chat thế giới luôn giữ dấu hiệu hiện diện khi phần còn lại được mở rộng. Chạm vào một khung làm khung đó nổi lên trên và phóng lớn; chạm ra ngoài đưa khung về dạng thu gọn. Danh sách bạn bè hiển thị hình đại diện, tên, trạng thái trực tuyến và nút chat. Chọn nút chat của một người chuyển vùng trò chuyện sang cuộc hội thoại riêng với người đó.')
image('camp-social-friends.png','Danh sách bạn bè mở rộng trong doanh trại.')
image('camp-social-world.png','Khung trò chuyện thế giới mở rộng.')

h1('Mỹ thuật và âm thanh')
h2('9.1. Ngôn ngữ hình ảnh')
p('Trò chơi dùng đồ họa 2D nhìn từ trên xuống, đường nét dày và ánh sáng ấm. Khung giao diện gỗ có góc bọc kim loại; bản đồ dùng cỏ, đất và công trình nhỏ để tạo cảm giác doanh trại. Màu cam dành cho hành động chính, xanh và tím để nhận biết loại tinh thể, còn màu sắc tháp/quái thể hiện thuộc tính chiến đấu. Tài nguyên tạo mới phải được so với sprite sẵn có về nét vẽ, độ tương phản, hướng sáng và tỷ lệ trước khi đưa vào màn hình.')
image('024-shop-tab-0.png','Một nhóm sản phẩm trong cửa hàng minh họa hệ màu và cách đóng khung.')
h2('9.2. Âm thanh')
p('Âm thanh được chia thành nhạc nền theo ngữ cảnh và hiệu ứng phản hồi thao tác. Màn chính cần nhạc nhẹ để người chơi tập trung vào điều hướng; trận đấu cần nhịp rõ hơn, tăng căng thẳng ở giai đoạn cuối. Hiệu ứng xây tháp, bắn, trúng đòn, cảnh báo căn cứ và kết quả phải phân biệt được bằng tai. Mức âm lượng nhạc và hiệu ứng được điều chỉnh trong cài đặt.')

h1('Hệ thống trực tuyến và dữ liệu')
h2('10.1. Ghép trận và đồng bộ')
p('Đấu hạng dùng Photon Fusion 2 để quản lý phiên trận, ghép người chơi và đồng bộ trạng thái chiến đấu. Các lệnh của người chơi gồm xây/nâng tháp, gửi quân, đổi tuyến và đầu hàng. Kết quả trận cần được chốt một lần để tránh cập nhật điểm hai lần khi mất kết nối hoặc mở lại màn kết quả. Trạng thái chờ, rời phòng, mất kết nối và kết nối lại phải được phản hồi rõ trên giao diện.')
h2('10.2. Tài khoản và lưu trữ')
p('Dịch vụ tài khoản dùng Supabase để quản lý đăng nhập và dữ liệu hồ sơ. Dữ liệu cần lưu bền gồm mã người chơi, tên, hình đại diện, điểm hạng, quyền sở hữu vật phẩm và lịch sử thay đổi quan trọng. Mật khẩu chỉ được xử lý bởi hệ thống xác thực, không lưu dạng văn bản trong dữ liệu trò chơi. Tài nguyên và chỉ số của một trận phải được tạo từ luật chung để hai người cùng nhìn thấy một kết quả.')

h1('Điều kiện hoàn thành và kiểm thử')
h2('11.1. Tiêu chí chức năng')
table('Tiêu chí nghiệm thu chính',['Nhóm','Điều kiện đạt'],[
('Điều hướng','Mọi nút hiển thị có phản hồi; Quay lại trở về đúng màn trước.'),('Giao diện','Không đè chữ, thừa viền hoặc biến đổi kích thước ngoài ý muốn khi chạy.'),('Đấu hạng','Hai người thấy cùng trận; kết quả tuân theo máu căn cứ, thời gian và luật đầu hàng.'),('Điểm hạng','Chỉ trận xếp hạng hợp lệ mới cập nhật điểm một lần.'),('Chiến dịch','Quái xuất hiện theo đợt; điều kiện thắng/thua đúng từng màn.'),('Tài khoản','Đăng ký, đăng nhập, khôi phục mật khẩu và hồ sơ hoạt động theo các bước đã mô tả.'),('Cửa hàng','Giá hiển thị nhất quán; xác nhận mua, sở hữu và trang bị có trạng thái rõ.')])
h2('11.2. Tiêu chí trình bày')
p('Khi nộp bản đồ án, giao diện và nội dung được mô tả bằng ảnh thực của trò chơi, tên gọi tiếng Việt và bảng chú giải ngắn. Dữ liệu kỹ thuật, nhật ký kiểm thử và danh mục tệp được lưu trong hồ sơ phát triển riêng; phần thiết kế này tập trung giải thích trải nghiệm và quy tắc trò chơi.')

footer=sec.footer.paragraphs[0];footer.alignment=WD_ALIGN_PARAGRAPH.CENTER
footer.add_run('DATN TOWER DEFENSE  •  ')
fld=OxmlElement('w:fldSimple');fld.set(qn('w:instr'),'PAGE');footer._p.append(fld)
path=O/'GDD_BAN_NOP_CAP_NHAT.docx';d.save(path)
print(path)
