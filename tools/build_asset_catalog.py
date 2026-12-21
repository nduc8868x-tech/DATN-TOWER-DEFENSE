from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps
from reportlab.pdfgen import canvas
from reportlab.lib.utils import ImageReader
from reportlab.lib.units import cm
import io, csv

root=Path(__file__).resolve().parents[1]
out=root/'GAME_DESIGN_DOCUMENTATION/09_ASSETS_AND_LICENSES'
files=sorted((root/'Assets/_GAME').rglob('*.png'))
pdf=out/'ASSET_VISUAL_CATALOG.pdf'
bad=[];records=[]
font=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',18)
small=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',13)
W,H=1200,1680;cols,rows=6,8;cellw,cellh=190,185
c=canvas.Canvas(str(pdf),pagesize=(21*cm,29.7*cm))
for page in range((len(files)+47)//48):
    im=Image.new('RGB',(W,H),'white');d=ImageDraw.Draw(im)
    d.text((30,20),f'DANH MUC HINH ANH DU AN - trang {page+1}',font=font,fill='#222222')
    for j,p in enumerate(files[page*48:(page+1)*48]):
        idx=page*48+j+1;x=30+(j%cols)*cellw;y=75+(j//cols)*cellh
        d.rectangle((x,y,x+175,y+170),outline='#777777',width=2)
        try:
            with Image.open(p) as raw:
                frame=raw.convert('RGBA');frame.thumbnail((160,125))
                bg=Image.new('RGBA',frame.size,'#d9d9d9');bg.alpha_composite(frame)
                im.paste(bg.convert('RGB'),(x+(175-frame.width)//2,y+6+(125-frame.height)//2))
                size=f'{raw.width}x{raw.height}'
        except Exception as ex:
            bad.append((str(p),str(ex)));size='KHONG DOC DUOC'
        label=p.stem[:20]
        d.text((x+5,y+137),f'{idx:04} {label}',font=small,fill='#111111')
        d.text((x+5,y+153),size,font=small,fill='#555555')
        records.append((idx,p.relative_to(root).as_posix(),page+1,size))
    buf=io.BytesIO();im.save(buf,format='JPEG',quality=78,optimize=True);buf.seek(0)
    c.drawImage(ImageReader(buf),0,0,width=21*cm,height=29.7*cm)
    c.showPage()
c.save()
with (out/'ASSET_VISUAL_CATALOG_INDEX.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f);w.writerow(['Số thứ tự','Đường dẫn source','Trang atlas','Kích thước']);w.writerows(records)
with (out/'UNREADABLE_IMAGES.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f);w.writerow(['Đường dẫn','Lỗi']);w.writerows(bad)
print(f'images={len(files)} pages={(len(files)+47)//48} unreadable={len(bad)} pdf={pdf}')
