"""Illustrated entity appendix and system diagram companion for the GDD."""
from pathlib import Path
from collections import defaultdict
import re, math
from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

R=Path(__file__).resolve().parents[1]
OUT=R/'GAME_DESIGN_DOCUMENTATION/03_PHU_LUC';OUT.mkdir(parents=True,exist_ok=True)
ART=OUT/'hinh_so_do';ART.mkdir(exist_ok=True)
DATA=R/'Assets/_GAME/Data'
GUID={}
for meta in (R/'Assets/_GAME').rglob('*.meta'):
    try:
        m=re.search(r'^guid: ([a-f0-9]+)',meta.read_text(encoding='utf-8-sig'),re.M)
        if m:GUID[m.group(1)]=meta.with_suffix('')
    except OSError:pass

def field(s,k):
    m=re.search(r'^\s*'+re.escape(k)+r':\s*([^\r\n]+)',s,re.M)
    return m.group(1).strip() if m else '—'
def ref_guid(s,k):
    m=re.search(r'^\s*'+re.escape(k)+r':\s*\{[^\r\n]*guid: ([a-f0-9]+)',s,re.M)
    return m.group(1) if m else None
def sprite_from_guid(g):
    path=GUID.get(g)
    if path is None:return None
    if path.suffix.lower() in ('.png','.jpg','.jpeg'):return path
    if path.suffix=='.prefab':
        s=path.read_text(encoding='utf-8-sig')
        ms=re.findall(r'^\s*m_Sprite: \{[^\r\n]*guid: ([a-f0-9]+)',s,re.M)
        candidates=[]
        for x in ms:
            result=sprite_from_guid(x)
            if result:candidates.append(result)
        def useful(result):
            try:
                with Image.open(result) as im:
                    return im.convert('RGBA').getchannel('A').getbbox() is not None
            except Exception:return False
        candidates=[c for c in candidates if useful(c)]
        for result in candidates:
            if '/Art/Enemies/Bosses/' in result.as_posix():return result
        for result in candidates:
            if '/Art/Enemies/Campaign/' in result.as_posix():return result
        for result in candidates:
            if '/Art/Enemies/' in result.as_posix() or '/Art/Towers/' in result.as_posix():return result
        if candidates:return candidates[0]
    if path.suffix=='.asset':
        s=path.read_text(encoding='utf-8-sig')
        ms=re.findall(r'texture: \{[^\r\n]*guid: ([a-f0-9]+)',s)
        for x in ms:
            result=sprite_from_guid(x)
            if result:return result
    return None
def image_for_asset(s,kind):
    for k in (('icon','prefab') if kind=='tower' else ('prefab',)):
        g=ref_guid(s,k)
        if g:
            x=sprite_from_guid(g)
            if x:return x
    return None
def clean_image(path,key):
    if not path:return None
    try:
        im=Image.open(path).convert('RGBA')
        bbox=im.getbbox()
        if bbox:im=im.crop(bbox)
        scale=min(520/im.width,420/im.height)
        im=im.resize((max(1,round(im.width*scale)),max(1,round(im.height*scale))),Image.Resampling.LANCZOS)
        canvas=Image.new('RGBA',(560,440),'white')
        canvas.alpha_composite(im,((560-im.width)//2,(440-im.height)//2))
        out=ART/(key+'.png');canvas.convert('RGB').save(out,optimize=True)
        return out
    except Exception:return None
def setup(title):
    d=Document();sec=d.sections[0];sec.page_width=Cm(21);sec.page_height=Cm(29.7)
    sec.left_margin=Cm(3.2);sec.right_margin=Cm(2);sec.top_margin=Cm(2);sec.bottom_margin=Cm(2)
    for name,size in [('Normal',11.5),('Heading 1',15),('Heading 2',13),('Heading 3',11.5)]:
        st=d.styles[name];st.font.name='Times New Roman';st.font.size=Pt(size)
        st.font.color.rgb=RGBColor(20,20,20)
    d.styles['Normal'].paragraph_format.space_after=Pt(5)
    d.styles['Normal'].paragraph_format.line_spacing=1.18
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    run=p.add_run('DATN TOWER DEFENSE');run.bold=True;run.font.size=Pt(16)
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    run=p.add_run(title.upper());run.bold=True;run.font.size=Pt(18)
    d.add_paragraph('Tài liệu đi kèm bản thiết kế trò chơi. Thông số và hình minh họa được đối chiếu với dữ liệu, prefab và sprite trong dự án Unity.')
    foot=sec.footer.paragraphs[0];foot.alignment=WD_ALIGN_PARAGRAPH.CENTER
    fld=OxmlElement('w:fldSimple');fld.set(qn('w:instr'),'PAGE');foot._p.append(fld)
    return d
def para(d,text):d.add_paragraph(text)
def cap(d,label,text):
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after=Pt(4);r=p.add_run(label);r.bold=True;p.add_run('. '+text)
def table(d,head,rows):
    t=d.add_table(rows=1,cols=len(head));t.style='Table Grid';t.alignment=WD_TABLE_ALIGNMENT.CENTER
    for i,v in enumerate(head):t.rows[0].cells[i].text=str(v)
    for row in rows:
        cells=t.add_row().cells
        for i,v in enumerate(row):cells[i].text=str(v)
    for j,row in enumerate(t.rows):
        for c in row.cells:
            c.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
            for p in c.paragraphs:
                p.paragraph_format.space_after=Pt(1);p.paragraph_format.line_spacing=1.05
                for r in p.runs:r.font.name='Times New Roman';r.font.size=Pt(10);r.bold=(j==0)
            if j==0:
                sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'EAE6DD');c._tc.get_or_add_tcPr().append(sh)
    d.add_paragraph('')
figure_no=0
def photo(d,path,caption):
    global figure_no
    if not path:return False
    figure_no+=1
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(path),width=Cm(4.5))
    cap(d,f'Hình P.{figure_no}',caption)
    return True

enemies=[];towers=[]
for path in sorted(DATA.rglob('EnemyData_*.asset')):
    s=path.read_text(encoding='utf-8-sig')
    if field(s,'enemyId')=='—':continue
    enemies.append((path,s,image_for_asset(s,'enemy')))
for path in sorted(DATA.rglob('TowerData_*.asset')):
    s=path.read_text(encoding='utf-8-sig')
    if field(s,'towerId')=='—':continue
    towers.append((path,s,image_for_asset(s,'tower')))

d=setup('Phụ lục quái, boss và tháp')
d.add_heading('1. Phạm vi và cách đọc',1)
para(d,f'Phụ lục ghi {len(enemies)} cấu hình quái, gồm {sum("boss" in field(s,"enemyId").lower() for _,s,_ in enemies)} cấu hình boss, và {len(towers)} cấu hình tháp. Cùng một loại quái hoặc tháp có thể xuất hiện nhiều lần với thông số riêng theo màn; các biến thể đó được ghi riêng để người đọc so sánh. Ảnh là khung hình trong tài nguyên game, không phải hình minh họa tạo lại.')
table(d,['Thuộc tính quái','Ý nghĩa'],[('Máu tối đa','Lượng sát thương cần gây để tiêu diệt.'),('Tốc độ','Tốc độ di chuyển trong dữ liệu màn.'),('Giáp','Hệ số giảm sát thương nếu cấu hình có sử dụng.'),('Thưởng','Vàng nhận được khi tiêu diệt.'),('Sát thương lọt căn cứ','Máu căn cứ mất khi quái đi hết đường.')])
def enemy_group(title,items):
    d.add_heading(title,1)
    for idx,(path,s,img) in enumerate(items,1):
        name=field(s,'enemyId');zone=path.parent.name
        d.add_heading(f'{idx}. {name} — {zone}',2)
        preview=clean_image(img,'enemy_'+re.sub(r'\W+','_',str(path.relative_to(DATA))))
        if preview:photo(d,preview,f'Tạo hình {name} trong nhóm {zone}.')
        else:para(d,'Tài nguyên hình của cấu hình này không có ảnh PNG độc lập để trích vào tài liệu.')
        table(d,['Máu tối đa','Tốc độ','Giáp','Thưởng','Sát thương lọt căn cứ'],[[field(s,k) for k in ('maxHP','speed','armor','bounty','leakDamage')]])
        extra=[]
        for k,label in [('defeatOnEscape','Lọt căn cứ khiến thua ngay'),('floorDamageAfterArmor','Sát thương tối thiểu sau giáp'),('openingWaveBounties','Thưởng theo đợt mở đầu')]:
            v=field(s,k)
            if v not in ('—',''):extra.append(f'{label}: {v}.')
        if extra:para(d,' '.join(extra))
boss=[x for x in enemies if 'boss' in field(x[1],'enemyId').lower()]
other=[x for x in enemies if x not in boss]
d.add_heading('2. Cơ chế riêng của boss',1)
para(d,'Ngoài máu, giáp và tốc độ, một số boss có hành vi riêng trong prefab. Các giá trị dưới đây là cấu hình của boss ở ba màn đầu có cơ chế đặc biệt; những boss còn lại vẫn được liệt kê đầy đủ thông số và ảnh ở phần tiếp theo.')
table(d,['Boss','Điều kiện kích hoạt','Hành vi'],[
('BG2 - boss tinh thể','Máu còn không quá 50%.','Một lần tạo khiên: chuẩn bị 0,8 giây, giảm 20% sát thương nhận trong 4 giây.'),
('BG3 - boss người đá','Máu còn không quá 50%.','Một lần lăn: báo trước 0,75 giây, lăn trong 2 giây với tốc độ gấp 1,4 lần.'),
('BG4 - vệ binh phong ấn','Máu còn không quá 50%.','Một lần phản kích có cảnh báo: chuẩn bị 0,6 giây, phạm vi 1,1 đơn vị, tối đa ba mục tiêu; mỗi mục tiêu nhận 15 sát thương.')])
enemy_group('3. Danh mục boss',boss)
enemy_group('4. Quái thường và biến thể theo màn',other)
d.add_heading('5. Tháp và biến thể theo màn',1)
for idx,(path,s,img) in enumerate(towers,1):
    name=field(s,'towerId');zone=path.parent.name
    d.add_heading(f'{idx}. {name} — {zone}',2)
    preview=clean_image(img,'tower_'+re.sub(r'\W+','_',str(path.relative_to(DATA))))
    if preview:photo(d,preview,f'Tạo hình tháp {name} trong nhóm {zone}.')
    else:para(d,'Tài nguyên hình của cấu hình này không có ảnh PNG độc lập để trích vào tài liệu.')
    levels=re.findall(r'^\s*- damage: ([^\r\n]+)\s+cooldown: ([^\r\n]+)\s+range: ([^\r\n]+)\s+projectileSpeed: ([^\r\n]+)',s,re.M)
    costs=re.findall(r'^\s+cost: ([^\r\n]+)',s,re.M)
    radii=re.findall(r'^\s+radius: ([^\r\n]+)',s,re.M)
    rows=[[i+1,*v,radii[i] if i<len(radii) else '—',costs[i] if i<len(costs) else '—'] for i,v in enumerate(levels)]
    if not rows:rows=[['—']*7]
    table(d,['Cấp','Sát thương','Nhịp bắn (giây)','Tầm bắn','Tốc độ đạn','Bán kính','Giá xây/nâng'],rows)
    if field(s,'prefab')=='—':para(d,'Cấu hình không tham chiếu prefab riêng.')
d.save(OUT/'PHU_LUC_QUAI_BOSS_THAP.docx')

FONT=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',38)
SMALL=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',29)
def draw_text(draw,xy,text,font=FONT,fill='#202020',anchor='mm'):
    draw.multiline_text(xy,text,font=font,fill=fill,anchor=anchor,align='center',spacing=5)
def usecase_png(code,actor,uses):
    h=max(560,130+len(uses)*90);im=Image.new('RGB',(1200,h),'white');g=ImageDraw.Draw(im)
    g.rectangle((330,35,1150,h-35),outline='#555555',width=3)
    draw_text(g,(740,65),code,FONT)
    g.ellipse((95,200,145,250),outline='#333333',width=4);g.line((120,250,120,345),fill='#333333',width=4)
    g.line((120,280,65,320),fill='#333333',width=4);g.line((120,280,175,320),fill='#333333',width=4)
    g.line((120,345,65,400),fill='#333333',width=4);g.line((120,345,175,400),fill='#333333',width=4)
    draw_text(g,(120,455),actor,SMALL)
    for i,use in enumerate(uses):
        y=125+i*90;g.ellipse((470,y,1050,y+65),fill='#F8F3E9',outline='#70533A',width=3)
        label=use if len(use)<28 else use.replace(' / ',' /\n',1)
        draw_text(g,(760,y+32),label,SMALL)
        g.line((175,315,470,y+32),fill='#777777',width=2)
    p=ART/(re.sub(r'\W+','_',code)+'_usecase.png');im.save(p);return p
def sequence_png(code,actors,steps):
    w=1550;h=170+len(steps)*70;im=Image.new('RGB',(w,h),'white');g=ImageDraw.Draw(im)
    xs=[110+i*(w-220)//(len(actors)-1) for i in range(len(actors))]
    for x,a in zip(xs,actors):
        g.rounded_rectangle((x-95,35,x+95,95),radius=8,fill='#EEE5D7',outline='#62482D',width=3)
        label=a.replace(' ','\n',1) if len(a)>10 else a
        draw_text(g,(x,65),label,SMALL)
        g.line((x,95,x,h-35),fill='#999999',width=2)
    for i,(src,dst,msg) in enumerate(steps):
        y=145+i*70;x1=xs[src];x2=xs[dst]
        if src==dst:
            g.line((x1,y,x1+65,y),fill='#444444',width=3)
            g.line((x1+65,y,x1+65,y+30),fill='#444444',width=3)
            g.line((x1+65,y+30,x1,y+30),fill='#444444',width=3)
            g.polygon([(x1,y+30),(x1+11,y+23),(x1+11,y+37)],fill='#444444')
            draw_text(g,(x1+75,y+13),msg,SMALL,anchor='lm')
            continue
        g.line((x1,y,x2,y),fill='#444444',width=3)
        if x2>x1:g.polygon([(x2,y),(x2-11,y-7),(x2-11,y+7)],fill='#444444')
        else:g.polygon([(x2,y),(x2+11,y-7),(x2+11,y+7)],fill='#444444')
        draw_text(g,((x1+x2)//2,y-20),msg,SMALL)
    p=ART/(re.sub(r'\W+','_',code)+'_sequence.png');im.save(p);return p

modules=[
('Toàn trò chơi','Người chơi',['Đăng nhập / chơi thử','Vào doanh trại','Chọn chế độ','Chơi chiến dịch','Đấu hạng','Xem kết quả','Quản lý hồ sơ / cửa hàng'],['Người chơi','Giao diện','Dịch vụ'],[(0,1,'Mở trò chơi'),(1,2,'Tải tài khoản'),(2,1,'Thông tin hồ sơ'),(0,1,'Chọn Tấn công'),(1,2,'Mở chế độ / trận'),(2,1,'Trả kết quả')]),
('Tài khoản','Người chơi',['Đăng ký bằng email','Đăng nhập','Quên mật khẩu','Nhập mã xác minh','Đặt mật khẩu mới','Đăng xuất'],['Người chơi','Màn tài khoản','Supabase'],[(0,1,'Nhập email / mật khẩu'),(1,2,'Gửi yêu cầu xác thực'),(2,1,'Trả kết quả'),(1,0,'Hiện lỗi hoặc vào game')]),
('Doanh trại','Người chơi',['Mở hồ sơ','Chọn Tấn công','Mở cửa hàng','Mở tin tức','Mở cài đặt','Mở bạn bè / chat'],['Người chơi','Doanh trại','Điều hướng'],[(0,1,'Bấm nút chức năng'),(1,2,'Yêu cầu mở màn'),(2,1,'Hiển thị màn đích')]),
('Chiến dịch','Người chơi',['Chọn màn','Đọc thông tin màn','Xây / nâng tháp','Giữ căn cứ','Xem kết quả'],['Người chơi','Màn chơi','Luật PvE'],[(0,1,'Chọn màn và bắt đầu'),(1,2,'Tạo đợt quái'),(0,1,'Xây / nâng tháp'),(1,2,'Kiểm tra tài nguyên'),(2,1,'Cập nhật quái / căn cứ'),(1,0,'Hiện thắng / thua')]),
('Ghép trận đấu hạng','Người chơi',['Tìm đối thủ gần Elo','Xác nhận trong 12 giây','Tạo phòng riêng','Nhập mã phòng','Sẵn sàng / rời phòng'],['Người chơi','Sảnh đấu','Photon'],[(0,1,'Bấm Tìm trận'),(1,2,'Tìm phòng 2 người'),(2,1,'Đề xuất đối thủ'),(1,0,'Yêu cầu xác nhận'),(0,1,'Chấp nhận'),(1,2,'Báo đã sẵn sàng'),(2,1,'Bắt đầu trận')]),
('Trận đấu hạng','Người chơi',['Xây tháp','Nâng tháp','Gửi quân','Đổi tuyến','Đầu hàng','Xem kết quả'],['Người chơi','Máy khách','Chủ phòng','Đối thủ'],[(0,1,'Gửi lệnh'),(1,2,'Chuyển lệnh'),(2,2,'Kiểm tra luật'),(2,3,'Phát trạng thái mới'),(2,1,'Phát trạng thái mới'),(1,0,'Vẽ trận / báo lỗi')]),
('Xếp hạng','Người chơi',['Xem Elo','Xem bảng hạng','Xem thay đổi sau trận'],['Trận đấu','Luật Elo','Hồ sơ'],[(0,1,'Chốt thắng / hòa / thua'),(1,1,'Tính điểm mới'),(1,2,'Ghi điểm'),(2,0,'Hiện thay đổi Elo')]),
('Cửa hàng','Người chơi',['Chọn nhóm sản phẩm','Xem chi tiết','Xác nhận mua','Trang bị','Mở nạp thử'],['Người chơi','Cửa hàng','Dữ liệu tài khoản'],[(0,1,'Chọn sản phẩm'),(1,2,'Đọc giá / sở hữu'),(2,1,'Trả trạng thái'),(0,1,'Xác nhận mua'),(1,2,'Kiểm tra ví / cập nhật'),(2,1,'Trả kết quả')]),
('Hồ sơ','Người chơi',['Xem thông tin','Chọn hình đại diện','Xác nhận đổi tên','Kiểm tra chờ 30 ngày'],['Người chơi','Hồ sơ','Dữ liệu tài khoản'],[(0,1,'Chọn ảnh / nhập tên'),(1,2,'Kiểm tra điều kiện'),(2,1,'Lưu hoặc báo lỗi'),(1,0,'Cập nhật hồ sơ')]),
('Bạn bè và trò chuyện','Người chơi',['Mở danh sách bạn bè','Chọn người để nhắn','Mở chat thế giới','Gửi tin','Thu gọn khung'],['Người chơi','Giao diện xã hội','Dữ liệu chat'],[(0,1,'Mở khung chat'),(0,1,'Chọn kênh / người'),(1,2,'Tải hội thoại'),(2,1,'Hiện tin'),(0,1,'Gửi tin'),(1,2,'Lưu / chuyển tin')]),
('Cài đặt và tin tức','Người chơi',['Đổi âm lượng','Xem tin tức','Quay lại'],['Người chơi','Màn chức năng','Cấu hình'],[(0,1,'Mở chức năng'),(1,2,'Đọc dữ liệu'),(2,1,'Trả thông tin'),(1,0,'Hiển thị / lưu lựa chọn')]),
]

d=setup('Sơ đồ use case và tuần tự')
para(d,'Sơ đồ được trình bày theo hai mức: luồng tổng thể và từng module. Đường liên kết trong sơ đồ use case cho biết người chơi có thể thực hiện thao tác nào; mũi tên trong sơ đồ tuần tự cho biết thứ tự trao đổi thông tin. Các bước được viết theo chức năng của bản thiết kế hiện tại; phần tin nhắn xã hội là luồng giao diện thử và chưa được hiểu là dịch vụ chat trực tuyến hoàn chỉnh.')
for n,(name,actor,uses,actors,steps) in enumerate(modules,1):
    d.add_heading(f'{n}. {name}',1)
    para(d,'Các thao tác: '+ '; '.join(uses)+'.')
    u=usecase_png(name,actor,uses);s=sequence_png(name,actors,steps)
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.add_run().add_picture(str(u),width=Cm(14.5))
    cap(d,f'Hình {n}.1',f'Use case {name.lower()}.')
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.add_run().add_picture(str(s),width=Cm(14.5))
    cap(d,f'Hình {n}.2',f'Trình tự xử lý {name.lower()}.')
    table(d,['Bước','Bên thực hiện','Tác vụ'],[[i+1,actors[src],msg] for i,(src,dst,msg) in enumerate(steps)])
    if n<len(modules):d.add_page_break()
d.add_page_break()
d.add_heading('12. Trình tự chi tiết theo tình huống',1)
detail_flows=[
('Đăng ký tài khoản',['Người chơi','Màn đăng ký','Supabase'],[(0,1,'Nhập email / tên / mật khẩu'),(1,1,'Kiểm tra dữ liệu nhập'),(1,2,'Yêu cầu tạo tài khoản'),(2,1,'Trả kết quả'),(1,0,'Báo lỗi hoặc hoàn tất')]),
('Khôi phục mật khẩu',['Người chơi','Màn xác thực','Supabase'],[(0,1,'Nhập email'),(1,2,'Gửi mã'),(2,0,'Chuyển mã qua email'),(0,1,'Nhập mã / mật khẩu mới'),(1,2,'Xác minh và cập nhật'),(2,1,'Trả kết quả'),(1,0,'Mời đăng nhập lại')]),
('Tìm trận đấu hạng',['Người chơi','Sảnh đấu','Photon'],[(0,1,'Bấm Tìm trận'),(1,2,'Tìm phòng còn chỗ'),(2,1,'Đề xuất đối thủ gần Elo'),(1,0,'Yêu cầu xác nhận 12 giây'),(0,1,'Chấp nhận'),(1,2,'Báo xác nhận'),(2,1,'Hai bên đã chấp nhận'),(1,0,'Vào trận')]),
('Phòng đấu riêng',['Chủ phòng','Photon','Khách'],[(0,1,'Tạo mã phòng 5 số'),(1,2,'Cho khách nhập mã'),(2,1,'Báo đã vào phòng'),(0,1,'Chủ phòng sẵn sàng'),(2,1,'Khách sẵn sàng'),(1,0,'Bắt đầu trận không Elo'),(1,2,'Bắt đầu trận')]),
('Xử lý lệnh trong trận',['Người chơi','Máy khách','Chủ phòng','Đối thủ'],[(0,1,'Xây / nâng / gửi quân'),(1,2,'Chuyển lệnh'),(2,2,'Kiểm tra quyền / tài nguyên'),(2,1,'Trạng thái hoặc báo lỗi'),(2,3,'Trạng thái mới'),(1,0,'Vẽ diễn biến trận')]),
('Một đợt quái chiến dịch',['Người chơi','Màn chiến dịch','Luật PvE'],[(2,1,'Sinh nhóm quái'),(0,1,'Xây / nâng tháp'),(1,2,'Kiểm tra vàng / vị trí'),(2,1,'Cập nhật tháp'),(2,2,'Di chuyển quái / xét đòn'),(2,1,'Cập nhật căn cứ / đợt'),(1,0,'Hiện thắng hoặc thua')]),
('Mua và trang bị',['Người chơi','Cửa hàng','Kho tài khoản'],[(0,1,'Chọn sản phẩm'),(1,2,'Đọc giá / quyền sở hữu'),(2,1,'Trả thông tin'),(0,1,'Xác nhận mua'),(1,2,'Trừ tiền / ghi sở hữu'),(2,1,'Trả trạng thái mới'),(0,1,'Bấm Trang bị'),(1,2,'Lưu trang bị'),(1,0,'Cập nhật nút và hình')]),
('Đổi tên chỉ huy',['Người chơi','Hồ sơ','Dữ liệu tài khoản'],[(0,1,'Nhập tên mới'),(1,0,'Yêu cầu xác nhận'),(0,1,'Xác nhận'),(1,2,'Kiểm tra tên / 30 ngày'),(2,1,'Lưu hoặc báo lỗi'),(1,0,'Hiện tên và lần đổi kế')]),
('Chọn bạn để trò chuyện',['Người chơi','Doanh trại','Khung chat'],[(0,1,'Mở danh sách bạn bè'),(1,0,'Hiện người và trạng thái'),(0,1,'Bấm biểu tượng chat'),(1,2,'Chuyển sang tin riêng'),(2,0,'Hiện cuộc hội thoại'),(0,1,'Chạm ra ngoài'),(1,2,'Thu gọn khung')]),
]
for i,(name,actors,steps) in enumerate(detail_flows,1):
    d.add_heading(f'12.{i}. {name}',2)
    s=sequence_png('chi_tiet_'+name,actors,steps)
    p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.add_run().add_picture(str(s),width=Cm(14.5))
    cap(d,f'Hình 12.{i}',f'Trình tự {name.lower()}.')
    table(d,['Bước','Bên thực hiện','Tác vụ'],[[j+1,actors[src],msg] for j,(src,dst,msg) in enumerate(steps)])
d.save(OUT/'SO_DO_USE_CASE_VA_TUAN_TU.docx')
print('enemy',len(enemies),'boss',len(boss),'tower',len(towers),'enemy_images',sum(bool(x[2]) for x in enemies),'tower_images',sum(bool(x[2]) for x in towers),'modules',len(modules))
