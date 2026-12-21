from pathlib import Path
import re, shutil, json, csv
from collections import Counter
from docx import Document
from docx.shared import Cm, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.enum.table import WD_TABLE_ALIGNMENT
from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill, Alignment
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'GAME_DESIGN_DOCUMENTATION'
DATA = ROOT / 'Assets/_GAME/Data'
SCENES = ROOT / 'Assets/_GAME/Scenes'
SCRIPTS = ROOT / 'Assets/_GAME/Scripts'
SHOTS = ROOT / 'Docs/Validation/FullGameTest/Screenshots'
MD = ROOT / 'Docs/GDD_Tower_Defense_Master.md'

dirs = ['01_AUDIT','02_GAME_DESIGN_DOCUMENT','03_GAME_BALANCE','04_LEVEL_DESIGN/LEVEL_DESIGN_SHEETS','04_LEVEL_DESIGN/MAP_LAYOUTS','05_ENTITY_DESIGN','06_UI_UX/SCREEN_FLOW','06_UI_UX/WIREFRAMES','06_UI_UX/STORYBOARDS','07_VISUAL_EVIDENCE/SCREENSHOTS','07_VISUAL_EVIDENCE/ANNOTATED_SCREENSHOTS','07_VISUAL_EVIDENCE/SPRITE_SHEETS','07_VISUAL_EVIDENCE/ANIMATION_SHEETS','08_DIAGRAMS/SOURCE','08_DIAGRAMS/EXPORTS','09_ASSETS_AND_LICENSES/LICENSE_EVIDENCE','10_VALIDATION']
for d in dirs: (OUT/d).mkdir(parents=True,exist_ok=True)

def val(s,k):
    m=re.search(r'^\s*'+re.escape(k)+r':\s*(.*?)\s*$',s,re.M)
    return m.group(1) if m else ''
def num(x):
    try: return float(x) if '.' in x else int(x)
    except: return x
def rel(p): return p.relative_to(ROOT).as_posix()
def savebook(path,headers,rows,title):
    w=Workbook(); s=w.active; s.title=title[:31]
    s.append(headers)
    for row in rows:s.append([str(x) if isinstance(x,Path) else x for x in row])
    s.freeze_panes='A2'; s.auto_filter.ref=s.dimensions
    for c in s[1]: c.font=Font(bold=True,color='FFFFFF');c.fill=PatternFill('solid',fgColor='34546B');c.alignment=Alignment(wrap_text=True)
    for col in s.columns:
        letter=col[0].column_letter
        s.column_dimensions[letter].width=min(52,max(13,max(len(str(c.value or '')) for c in list(col)[:100])+2))
    w.save(path)

towers=[]
for p in sorted(DATA.rglob('TowerData_*.asset')):
    s=p.read_text(encoding='utf-8-sig'); tid=val(s,'towerId')
    levels=re.findall(r'\s+- damage: ([^\n]+)\n\s+cooldown: ([^\n]+)\n\s+range: ([^\n]+)\n\s+projectileSpeed: ([^\n]+)',s)
    costs=re.findall(r'^\s+cost: (\S+)',s,re.M)
    for i,l in enumerate(levels): towers.append([tid,i+1,*map(num,l),num(costs[i]) if i<len(costs) else '',rel(p),'ScriptableObject'])
savebook(OUT/'03_GAME_BALANCE/TOWER_STATS.xlsx',['Tower ID','Cấp','Damage','Cooldown (s)','Range','Projectile speed','Cost','Nguồn','Trạng thái'],towers,'Tower stats')

enemies=[]
for p in sorted(DATA.rglob('EnemyData_*.asset')):
    s=p.read_text(encoding='utf-8-sig'); eid=val(s,'enemyId')
    if eid: enemies.append([eid,num(val(s,'maxHP')),num(val(s,'speed')),num(val(s,'armor')),num(val(s,'bounty')),num(val(s,'leakDamage')),rel(p),'ScriptableObject'])
savebook(OUT/'03_GAME_BALANCE/ENEMY_STATS.xlsx',['Enemy ID','Max HP','Speed','Armor','Bounty','Leak damage','Nguồn','Trạng thái'],enemies,'Enemy stats')

waves=[]
for p in sorted(DATA.rglob('Wave*.asset')):
    s=p.read_text(encoding='utf-8-sig'); groups=re.findall(r'\s+- enemyId: (.*?)\n\s+routeId: (.*?)\n\s+count: (.*?)\n\s+interval: (.*?)\n\s+delayBeforeGroup: (.*?)(?:\n|$)',s)
    if groups:
        for i,g in enumerate(groups): waves.append([p.parent.name,p.stem,i+1,g[0],g[1],num(g[2]),num(g[3]),num(g[4]),rel(p)])
    elif val(s,'enemyId'): waves.append([p.parent.name,p.stem,1,val(s,'enemyId'),'',num(val(s,'count')),num(val(s,'interval')),'',rel(p)])
savebook(OUT/'04_LEVEL_DESIGN/WAVE_DESIGN.xlsx',['Vùng','Wave','Nhóm','Enemy ID','Route ID','Count','Interval (s)','Delay (s)','Nguồn'],waves,'Wave design')

scene_rows=[[p.stem,rel(p),'Có scene; chức năng chưa tự xác minh bằng chạy game'] for p in sorted(SCENES.glob('*.unity'))]
savebook(OUT/'01_AUDIT/FEATURE_INVENTORY.xlsx',['Scene','Nguồn','Trạng thái'],scene_rows,'Scenes')
screen_actions=[
 ['MainMenu','Bảng tên/Đăng nhập','Mở panel đăng nhập hoặc tài khoản','MainMenuAuthUi.cs:67,93','Đọc mã nguồn'],
 ['MainMenu','Đăng ký','Mở form email, tên, mật khẩu, xác nhận','MainMenuAuthUi.cs:97-117','Đọc mã nguồn'],
 ['MainMenu','Quên mật khẩu','Email → mã → mật khẩu mới → đăng nhập lại','MainMenuAuthUi.cs:118-143','Đọc mã nguồn'],
 ['CommandCamp','TẤN CÔNG','ModeSelect','CommandCampUi.cs:129','Đọc mã nguồn'],
 ['CommandCamp','Avatar','CommanderProfile','CommandCampUi.cs:130','Đọc mã nguồn'],
 ['CommandCamp','Shop / Tin tức / Cài đặt','Shop / News / Settings','CommandCampUi.cs:130-131','Đọc mã nguồn'],
 ['CommandCamp','Thư / Sự kiện / Nhiệm vụ','Hiện modal thông báo','CommandCampUi.cs:132-139','Đọc mã nguồn'],
 ['CommandCamp','Túi đồ / Tháp / Quái','Shop, mở tab tương ứng','CommandCampUi.cs:136-138','Đọc mã nguồn'],
 ['CommandCamp','Dấu + ở ví premium','Shop, panel nạp thử nếu khả dụng','CommandCampUi.cs:139,170-174','Đọc mã nguồn'],
 ['Shop','Ba tab','Đổi category 0–2, cập nhật lưới','ShopScreenUi.cs:210,225-232','Đọc mã nguồn'],
 ['Shop','Thẻ vật phẩm / giá','Chọn vật phẩm / mở xác nhận mua','ShopScreenUi.cs:260-261,279-301','Đọc mã nguồn'],
 ['Shop','Trang bị / Dùng','Cập nhật vật phẩm đã sở hữu; item tiêu hao thông báo chưa áp dụng trận','ShopScreenUi.cs:214-220,279-287','Đọc mã nguồn'],
 ['Shop','Dấu +','Panel nạp thử; online báo chưa kết nối thanh toán','ShopScreenUi.cs:213,304-319','Đọc mã nguồn'],
 ['Shop','Back / Close','Đóng modal hoặc về scene nguồn','ShopScreenUi.cs:211-221','Đọc mã nguồn'],
 ['CommanderProfile','Back','Về scene nguồn','CommanderProfileUi.cs:57','Đọc mã nguồn'],
 ['CampaignStageDetails','Chơi / quay lại','Level tương ứng / CampaignMap','CampaignStageDetails.cs:123-129','Đọc mã nguồn'],
 ['RankedLobby','Rời phòng','Về scene trước nếu phiên chưa bắt đầu','RankedLobbyUi.cs:158','Đọc mã nguồn'],
]
savebook(OUT/'06_UI_UX/SCREEN_FUNCTION_MATRIX.xlsx',['Scene','Nút/nhóm','Hành vi / đích','Nguồn mã','Mức xác minh'],screen_actions,'Screen actions')
savebook(OUT/'01_AUDIT/GAME_DATA_INVENTORY.xlsx',['Loại','ID','Số bản ghi','Nguồn'],[['Tower',p.stem,sum(r[7]==rel(p) for r in towers),rel(p)] for p in sorted(DATA.rglob('TowerData_*.asset'))]+[['Enemy',r[0],1,r[6]] for r in enemies]+[['Wave',p.stem,sum(r[8]==rel(p) for r in waves),rel(p)] for p in sorted(DATA.rglob('Wave*.asset'))],'Data inventory')
beat=[]
for name in sorted(set(r[0] for r in waves)):
    ww=[r for r in waves if r[0]==name]
    beat.append([name,len(set(r[1] for r in ww)),sum(r[5] for r in ww if isinstance(r[5],(int,float))),', '.join(sorted(set(r[3] for r in ww))),', '.join(sorted(set(r[4] for r in ww))),ww[0][8] if ww else '', 'Đã trích xuất; mục tiêu thiết kế cần nhóm xác nhận'])
savebook(OUT/'04_LEVEL_DESIGN/BEAT_CHART.xlsx',['Vùng dữ liệu','Số wave','Tổng lượt spawn','Enemy IDs','Route IDs','Nguồn','Ghi chú'],beat,'Beat chart')
for b in beat:
    region=b[0]
    local=[r for r in waves if r[0]==region]
    savebook(OUT/'04_LEVEL_DESIGN/LEVEL_DESIGN_SHEETS'/(region.replace('/','_')+'.xlsx'),['Wave','Nhóm','Enemy ID','Route ID','Count','Interval (s)','Delay (s)','Nguồn'],[[r[1],r[2],r[3],r[4],r[5],r[6],r[7],r[8]] for r in local],region)
savebook(OUT/'03_GAME_BALANCE/GAME_BALANCE.xlsx',['Hạng mục','Giá trị','Nguồn','Trạng thái'],[['Số cấu hình tháp/cấp',len(towers),'TOWER_STATS.xlsx','Trích xuất'],['Số EnemyData',len(enemies),'ENEMY_STATS.xlsx','Trích xuất'],['Số nhóm wave',len(waves),'WAVE_DESIGN.xlsx','Trích xuất'],['Công thức DPS','damage / cooldown','TowerData_*.asset','Chỉ là chỉ số lý thuyết, chưa tính giáp/hiệu ứng']],'Balance')

asset_ext={'.png','.jpg','.jpeg','.psd','.wav','.mp3','.ogg','.fbx','.ttf','.otf'}
assets=[p for p in (ROOT/'Assets/_GAME').rglob('*') if p.is_file() and p.suffix.lower() in asset_ext]
savebook(OUT/'09_ASSETS_AND_LICENSES/ASSET_INVENTORY.xlsx',['Đường dẫn','Định dạng','Dung lượng byte','Giấy phép','Nguồn tác giả'],[[rel(p),p.suffix.lower(),p.stat().st_size,'Chưa xác minh','Chưa xác minh'] for p in assets],'Assets')
project_files=[p for p in (ROOT/'Assets/_GAME').rglob('*') if p.is_file() and p.suffix.lower()!='.meta']
savebook(OUT/'01_AUDIT/PROJECT_FILE_INVENTORY.xlsx',['Đường dẫn','Định dạng','Dung lượng byte'],[[rel(p),p.suffix.lower(),p.stat().st_size] for p in project_files],'Project files')
savebook(OUT/'10_VALIDATION/TEST_CASES.xlsx',['Mã','Màn hình','Thao tác','Kết quả mong đợi','Trạng thái'],[[f'UI-{i:03}',r[0],'Mở scene; kiểm tra điều hướng và nút quay lại','Đúng scene đích, chữ không chồng, không mất dữ liệu','Chưa chạy trong lượt tài liệu này'] for i,r in enumerate(scene_rows,1)],'Test cases')
savebook(OUT/'10_VALIDATION/TRACEABILITY_MATRIX.xlsx',['Yêu cầu','Tài liệu','Nguồn','Trạng thái'],[['Số liệu tháp','03_GAME_BALANCE/TOWER_STATS.xlsx',r[7],'Trích xuất'] for r in towers]+[['Số liệu quái','03_GAME_BALANCE/ENEMY_STATS.xlsx',r[6],'Trích xuất'] for r in enemies]+[['Wave','04_LEVEL_DESIGN/WAVE_DESIGN.xlsx',r[8],'Trích xuất'] for r in waves],'Traceability')
flow='''flowchart LR
 MainMenu --> CommandCamp
 CommandCamp --> CommanderProfile
 CommandCamp --> Shop
 CommandCamp --> News
 CommandCamp --> ModeSelect
 ModeSelect --> CampaignMap
 ModeSelect --> RankedOverview
 CampaignMap --> CampaignStageDetails
 CampaignStageDetails --> Level01
 RankedOverview --> RankedLobby
 RankedLobby --> RankedBattle
 RankedBattle --> RankedLeaderboard
'''
(OUT/'06_UI_UX/SCREEN_FLOW/menu_flow.mmd').write_text(flow,encoding='utf-8')
(OUT/'08_DIAGRAMS/SOURCE/menu_flow.mmd').write_text(flow,encoding='utf-8')

for p in sorted(SHOTS.glob('*.png')):
    if any(k in p.name for k in ['MainMenu','CommandCamp','Shop-initial','ModeSelect','RankedOverview','RankedLobby','profile','Level05-ready']):
        shutil.copy2(p,OUT/'07_VISUAL_EVIDENCE/SCREENSHOTS'/p.name)

md=MD.read_text(encoding='utf-8-sig')
doc=Document(); sec=doc.sections[0];sec.page_height=Cm(29.7);sec.page_width=Cm(21);sec.top_margin=Cm(2);sec.bottom_margin=Cm(2);sec.left_margin=Cm(3.5);sec.right_margin=Cm(2)
style=doc.styles['Normal'];style.font.name='Times New Roman';style.font.size=Pt(13);style.paragraph_format.line_spacing=1.5;style.paragraph_format.first_line_indent=Cm(0.75)
for sn,sz in [('Title',20),('Heading 1',16),('Heading 2',14),('Heading 3',12)]:doc.styles[sn].font.name='Times New Roman';doc.styles[sn].font.size=Pt(sz)
for t in ['TRƯỜNG/VIỆN: CHƯA CUNG CẤP','KHOA/BỘ MÔN: CHƯA CUNG CẤP','BÁO CÁO ĐỒ ÁN TỐT NGHIỆP']:
    p=doc.add_paragraph(t);p.alignment=WD_ALIGN_PARAGRAPH.CENTER
doc.add_paragraph('\n\n')
doc.add_heading('GAME DESIGN DOCUMENT',0)
p=doc.add_paragraph('DATN Tower Defense / Guardians of Dawn',style='Subtitle');p.alignment=WD_ALIGN_PARAGRAPH.CENTER
doc.add_paragraph('\n\n')
for t in ['Người thực hiện: CHƯA CUNG CẤP','Giảng viên hướng dẫn: CHƯA CUNG CẤP','Bản làm việc 0.3 • 12/12/2026']:
    p=doc.add_paragraph(t);p.alignment=WD_ALIGN_PARAGRAPH.CENTER
doc.add_page_break()
doc.add_heading('MỤC LỤC NỘI DUNG',1)
chapter_titles=[line[3:].strip() for line in md.splitlines() if line.startswith('## ') and re.match(r'\d+\.',line[3:].strip())]
for title in chapter_titles:doc.add_paragraph(title)
doc.add_page_break()
doc.add_heading('QUY ƯỚC VÀ PHẠM VI KIỂM CHỨNG',1)
doc.add_paragraph('Nguồn: Unity project, ScriptableObject, scene, ảnh kiểm thử và các GDD màn chơi trong repository. Tài liệu mẫu giảng viên chưa được cung cấp trong phạm vi kiểm kê. Những nội dung chưa chạy xác minh hoặc chưa có giấy phép được đánh dấu rõ.')
doc.add_page_break()
fig=0;tab=0
def caption(kind,title,source):
    global fig,tab
    if kind=='Hình': fig+=1;n=fig
    else:tab+=1;n=tab
    p=doc.add_paragraph(f'{kind} {n}. {title}. Nguồn: {source}.')
    p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.style=doc.styles['Caption']
def add_table(headers,rows,title,source):
    caption('Bảng',title,source)
    t=doc.add_table(rows=1,cols=len(headers));t.style='Table Grid';t.alignment=WD_TABLE_ALIGNMENT.CENTER
    for c,x in zip(t.rows[0].cells,headers):c.text=x
    for row in rows:
        cells=t.add_row().cells
        for c,x in zip(cells,row):c.text=str(x)
def add_image(path,title,source,width=13.0):
    doc.add_picture(str(path),width=Cm(width));caption('Hình',title,source)
def diagram(steps,name):
    if len(steps)<2:return
    font=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',26)
    im=Image.new('RGB',(720,155*len(steps)+25),'white');d=ImageDraw.Draw(im)
    for i,step in enumerate(steps):
        x=55;y=20+i*155
        d.rounded_rectangle((x,y,x+610,y+104),radius=13,fill='#f0e4d1',outline='#674b2e',width=3)
        words=step.strip().split();wrapped=['']
        for word in words:
            if len(wrapped[-1]+' '+word)>39:wrapped.append(word)
            else:wrapped[-1]=(wrapped[-1]+' '+word).strip()
        display=wrapped[:2];line_h=35;total_h=len(display)*line_h
        for k,txt in enumerate(display):
            bounds=d.textbbox((0,0),txt,font=font);text_w=bounds[2]-bounds[0]
            d.text((x+(610-text_w)/2,y+(104-total_h)/2+k*line_h-3),txt,font=font,fill='#2f2921')
        if i<len(steps)-1:
            d.line((360,y+105,360,y+150),fill='#674b2e',width=4)
            d.polygon([(360,y+150),(352,y+137),(368,y+137)],fill='#674b2e')
    path=OUT/'08_DIAGRAMS/EXPORTS'/(name+'.png');im.save(path)
    add_image(path,'Luồng '+name.replace('_',' '),rel(path),width=8.5)
    return path
def screen_diagram():
    font=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',23)
    im=Image.new('RGB',(1600,900),'white');d=ImageDraw.Draw(im)
    boxes={
      'MainMenu':(30,360),'CommandCamp':(300,360),'ModeSelect':(570,360),
      'CampaignMap':(850,180),'Level':(1130,180),'PvE Result':(1390,180),
      'RankedOverview':(850,500),'RankedLobby':(1130,500),'RankedBattle':(1390,500),
      'Shop':(300,700),'Profile':(570,700),'News/Settings/Social':(850,700),
    }
    sizes={k:(195,76) for k in boxes};sizes['News/Settings/Social']=(260,76)
    for k,(x,y) in boxes.items():
        w,h=sizes[k];d.rounded_rectangle((x,y,x+w,y+h),radius=10,fill='#f1e4d1',outline='#745638',width=3)
        bounds=d.textbbox((0,0),k,font=font);tw=bounds[2]-bounds[0];th=bounds[3]-bounds[1]
        d.text((x+(w-tw)/2,y+(h-th)/2-4),k,font=font,fill='#30281f')
    def route(points):
        d.line(points,fill='#604d39',width=4)
        ex,ey=points[-1];px,py=points[-2]
        if abs(ex-px)>abs(ey-py):
            d.polygon([(ex,ey),(ex-12,ey-7),(ex-12,ey+7)],fill='#604d39')
        else:d.polygon([(ex,ey),(ex-7,ey-12),(ex+7,ey-12)],fill='#604d39')
    route([(225,398),(300,398)])
    route([(495,398),(570,398)])
    route([(765,398),(807,398),(807,218),(850,218)])
    route([(765,398),(807,398),(807,538),(850,538)])
    route([(1045,218),(1130,218)]);route([(1325,218),(1390,218)])
    route([(1045,538),(1130,538)]);route([(1325,538),(1390,538)])
    route([(398,436),(398,700)])
    route([(398,625),(667,625),(667,700)])
    route([(398,600),(980,600),(980,700)])
    path=OUT/'08_DIAGRAMS/EXPORTS/screen_flow_overview.png';im.save(path)
    add_image(path,'Luồng điều hướng scene và panel chính; nhánh PvE/Ranked',rel(path),14)
currency=ROOT/'Assets/_GAME/Art/UI/ShopCustom/currencies.png'
gold=ROOT/'Assets/_GAME/Art/UI/PNG/lives, gold, wave/Gold.png'
asset_examples=[gold,currency,ROOT/'Assets/_GAME/Art/UI/ShopPreviews/tower-0.png',ROOT/'Assets/_GAME/Art/UI/ShopCustom/enemy-skin-atlas.png']
for stale in (OUT/'08_DIAGRAMS/EXPORTS').glob('mechanic_*.png'):stale.unlink()
for stale in (OUT/'08_DIAGRAMS/EXPORTS').glob('screen_flow_*.png'):stale.unlink()
lines=md.splitlines();i=0
while i<len(lines):
    line=lines[i];i+=1
    if not line.strip() or line.startswith('>'):continue
    if line.startswith('```'):
        block=[]
        while i<len(lines) and not lines[i].startswith('```'):block.append(lines[i]);i+=1
        i+=1
        # One explicit branched overview is inserted in 9.2; avoid fragmented duplicate flows.
        continue
    if line.startswith('#'):
        n=len(line)-len(line.lstrip('#'));title=line[n:].strip()
        if n==1: continue
        doc.add_heading(title,level=min(n-1,3))
        if title.startswith('6.1.'):
            add_table(['Phạm vi','Tài nguyên / chỉ số','Vai trò','Trạng thái'],[
                ['PvE','Vàng','Xây và nâng tháp','Có trong gameplay'],['PvE','HP căn cứ','Điều kiện thua','Có trong gameplay'],['PvE','Sao/kết quả','Đánh giá sau màn','Cần xác minh từng level'],['Ranked','Vàng, năng lượng, sức chứa, Elo','Chiến đấu và xếp hạng','Đang tích hợp'],['Shop','Tinh thể xanh/tím','Giá và số dư shop','Prototype/local']], 'Các loại tài nguyên và chỉ số', 'Docs/GDD_Tower_Defense_Master.md; Assets/_GAME/Scripts')
            add_image(gold,'Thanh vàng trong HUD, gồm ô giá trị và nút cộng',rel(gold),4)
            add_image(currency,'Atlas tinh thể xanh và tím dùng trong Shop',rel(currency),8)
        if title.startswith('5.1.') and n==3:
            p=ROOT/'Assets/_GAME/Art/Towers/Arrow/1.png'
            if p.exists():add_image(p,'Sprite tháp cung trong project',rel(p),4)
        if title.startswith('5.2.') and n==3:
            p=ROOT/'Assets/_GAME/Art/Enemies/1/1_enemies_1_attack_000.png'
            if p.exists():add_image(p,'Một frame animation tấn công của kẻ địch',rel(p),4)
        if title.startswith('14.1.'):
            add_table(['Nhóm','Số file','Phạm vi kiểm kê'],[[ext,sum(p.suffix.lower()==ext for p in assets),'Assets/_GAME'] for ext in sorted(set(p.suffix.lower() for p in assets))], 'Tổng hợp định dạng tài nguyên', '09_ASSETS_AND_LICENSES/ASSET_INVENTORY.xlsx')
            for a in asset_examples:
                if a.exists():add_image(a,'Ví dụ asset '+a.stem,rel(a),5)
        if title.startswith('9.3.') and n==3:
            add_table(['Scene','Nút/nhóm','Hành vi/đích','Mức xác minh'],[[r[0],r[1],r[2],r[4]] for r in screen_actions], 'Ma trận chức năng các màn hình chính', '06_UI_UX/SCREEN_FUNCTION_MATRIX.xlsx; mã nguồn UI')
        if title.startswith('9.2.') and n==3:screen_diagram()
        continue
    if line.startswith('**Tài liệu thiết kế') or line.startswith('**Dự án:'):continue
    if line.startswith('|'):
        block=[line]
        while i<len(lines) and lines[i].startswith('|'):block.append(lines[i]);i+=1
        parsed=[[x.strip() for x in b.strip().strip('|').split('|')] for b in block]
        parsed=[r for r in parsed if not all(re.fullmatch(r':?-+:?',c or '') for c in r)]
        if parsed and len(parsed)>1:add_table(parsed[0],parsed[1:],'Bảng đặc tả trong mục hiện tại','Docs/GDD_Tower_Defense_Master.md')
        continue
    line=re.sub(r'\*\*(.*?)\*\*',r'\1',line)
    if '→' in line:
        parts=[x.strip(' .-') for x in line.split('→')]
        if line.startswith('Chọn tháp → chọn bán'):
            parts=['Chọn tháp đã xây','Chọn Bán','Xác nhận nếu UI yêu cầu','Xóa tháp','Hoàn vàng theo logic level']
        elif line.startswith('Chọn BuildPoint hợp lệ'):
            parts=['Chọn BuildPoint hợp lệ','Chọn loại tháp','Xem giá và thông tin','Xác nhận xây','Tạo tháp và trừ vàng']
        elif line.startswith('Chọn tháp đã xây → xem cấp'):
            parts=['Chọn tháp đã xây','Xem cấp, chỉ số và giá','Xác nhận nâng cấp','Cập nhật cấp và tài nguyên']
        if len(parts)>=3 and all(len(x)<=48 for x in parts):
            diagram(parts,'mechanic_'+str(fig+1))
            if line.startswith('Chọn tháp → chọn bán'):doc.add_paragraph('Tỷ lệ hoàn vàng cần lấy từ cấu hình đang triển khai.')
            continue
        line=line.replace(' → ', '; ')
    doc.add_paragraph(line)
doc.add_heading('PHỤ LỤC C. DỮ LIỆU TRÍCH XUẤT',1)
doc.add_paragraph(f'Đã trích xuất {len(towers)} cấu hình tháp/cấp, {len(enemies)} EnemyData, {len(waves)} nhóm wave, {len(scene_rows)} scene và {len(assets)} tài nguyên đồ họa/âm thanh/font. Xem bảng tính đi kèm để kiểm tra từng giá trị và đường dẫn nguồn.')
for label, rows, head in [('Tháp',towers[:25],['ID','Cấp','Damage','Cooldown','Range','Speed','Cost']),('Kẻ địch',enemies[:35],['ID','HP','Speed','Armor','Bounty','Leak'])]:
    doc.add_heading(label,2);table=doc.add_table(rows=1, cols=len(head));table.style='Table Grid'
    for c,v in zip(table.rows[0].cells,head):c.text=v
    for row in rows:
        cells=table.add_row().cells
        for c,v in zip(cells,row):c.text=str(v)
for p in list((OUT/'07_VISUAL_EVIDENCE/SCREENSHOTS').glob('*.png'))[:7]:
    doc.add_heading('Ảnh giao diện: '+p.stem,2)
    try:
        with Image.open(p) as im:w,h=im.size
        doc.add_picture(str(p),width=Cm(15.5))
        doc.add_paragraph(f'Hình: Trạng thái màn hình {p.stem}; nguồn {rel(SHOTS/p.name)}, độ phân giải {w} × {h}. Ảnh kiểm thử có sẵn, không xác nhận mọi nút của màn hình.')
    except Exception:pass
doc.add_heading('PHỤ LỤC D. DANH MỤC TOÀN BỘ SCENE',1)
scene_table=doc.add_table(rows=1,cols=3);scene_table.style='Table Grid'
for c,v in zip(scene_table.rows[0].cells,['Scene','Tệp nguồn','Ảnh runtime trong bộ kiểm thử']):c.text=v
for row in scene_rows:
    name,path,_=row
    matches=[p.name for p in SHOTS.glob('*.png') if name.lower() in p.stem.lower()]
    for c,v in zip(scene_table.add_row().cells,[name,path,', '.join(matches) if matches else 'Chưa có ảnh runtime trong bộ kiểm thử']):c.text=v
doc.add_paragraph('Danh mục đầy đủ 5.188 PNG và các file font/media khác nằm trong ASSET_INVENTORY.xlsx. Ảnh thu nhỏ của toàn bộ PNG nằm trong ASSET_VISUAL_CATALOG.pdf; chỉ những ảnh có vai trò giải thích được đưa ở kích thước lớn vào thân GDD.')
doc.add_heading('PHỤ LỤC E. ẢNH KIỂM THỬ THEO SCENE',1)
for row in scene_rows:
    name=row[0]
    matches=[p for p in SHOTS.glob('*.png') if name.lower() in p.stem.lower()]
    doc.add_heading(name,2)
    if matches:
        p=matches[0]
        add_image(p,f'Ảnh kiểm thử scene {name}',rel(p),11.5)
    else:
        doc.add_paragraph('Chưa có ảnh runtime tương ứng trong bộ kiểm thử hiện có. Scene được kiểm kê từ tệp Unity; không dùng ảnh scene khác thay thế.')
doc.save(OUT/'02_GAME_DESIGN_DOCUMENT/FULL_GDD.docx')

(OUT/'01_AUDIT/PROJECT_AUDIT.md').write_text(f'# Project audit\n\n- Source scripts: {len(list(SCRIPTS.rglob("*.cs")))}\n- Scenes: {len(scene_rows)}\n- Tower configurations: {len(towers)}\n- EnemyData assets: {len(enemies)}\n- Wave groups: {len(waves)}\n- Media/font assets: {len(assets)}\n- Instructor reference PDFs: not found in supplied attachments/project.\n- Runtime: prior screenshots reused; no new full-game playthrough in this pass.\n- Source modified: none by this documentation builder.\n',encoding='utf-8')
(OUT/'01_AUDIT/EVIDENCE_INDEX.md').write_text('# Evidence index\n\n- Tower values → `03_GAME_BALANCE/TOWER_STATS.xlsx`, source column.\n- Enemy values → `03_GAME_BALANCE/ENEMY_STATS.xlsx`, source column.\n- Wave composition → `04_LEVEL_DESIGN/WAVE_DESIGN.xlsx`, source column.\n- Scene list → `01_AUDIT/FEATURE_INVENTORY.xlsx`.\n- Screenshots → `07_VISUAL_EVIDENCE/SCREENSHOTS/`, copied from `Docs/Validation/FullGameTest/Screenshots/`.\n- GDD prose baseline → `Docs/GDD_Tower_Defense_Master.md`; prototype/uncertain claims remain marked.\n',encoding='utf-8')
if not (OUT/'10_VALIDATION/VALIDATION_REPORT.md').exists():
    (OUT/'10_VALIDATION/VALIDATION_REPORT.md').write_text('# Validation report\n\nRun PDF rendering and visual QA, then record results here.\n',encoding='utf-8')
if not (OUT/'README.md').exists():
    (OUT/'README.md').write_text('# DATN Tower Defense — GDD package\n\nSee `02_GAME_DESIGN_DOCUMENT/FULL_GDD.docx` and `10_VALIDATION/VALIDATION_REPORT.md`.\n',encoding='utf-8')
print(json.dumps({'towers':len(towers),'enemies':len(enemies),'waves':len(waves),'scenes':len(scene_rows),'assets':len(assets),'output':str(OUT)},ensure_ascii=False))
