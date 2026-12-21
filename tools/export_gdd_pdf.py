from pathlib import Path
from xml.sax.saxutils import escape
from docx import Document
from docx.table import Table as DocxTable
from docx.text.paragraph import Paragraph
from docx.oxml.ns import qn
from reportlab.platypus import SimpleDocTemplate, Paragraph as RP, Spacer, Table, TableStyle, Image as RI, PageBreak
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.enums import TA_CENTER
from reportlab.lib import colors
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.units import cm
import io
import sys

root=Path(__file__).resolve().parents[1]
src=Path(sys.argv[1]) if len(sys.argv)>1 else root/'GAME_DESIGN_DOCUMENTATION/02_GAME_DESIGN_DOCUMENT/FULL_GDD.docx'
dest=src.with_suffix('.pdf')
pdfmetrics.registerFont(TTFont('TNR',r'C:\Windows\Fonts\times.ttf'))
pdfmetrics.registerFont(TTFont('TNRBold',r'C:\Windows\Fonts\timesbd.ttf'))
styles={
 'Normal':ParagraphStyle('Normal',fontName='TNR',fontSize=13,leading=19.5,spaceAfter=7),
 'Title':ParagraphStyle('Title',fontName='TNRBold',fontSize=22,leading=27,spaceAfter=15,alignment=TA_CENTER),
 'Subtitle':ParagraphStyle('Subtitle',fontName='TNR',fontSize=15,leading=20,spaceAfter=10,alignment=TA_CENTER),
 'Heading 1':ParagraphStyle('H1',fontName='TNRBold',fontSize=15,leading=20,spaceBefore=13,spaceAfter=8,keepWithNext=True),
 'Heading 2':ParagraphStyle('H2',fontName='TNRBold',fontSize=13,leading=18,spaceBefore=10,spaceAfter=5,keepWithNext=True),
 'Heading 3':ParagraphStyle('H3',fontName='TNRBold',fontSize=11.5,leading=16,spaceBefore=7,spaceAfter=4,keepWithNext=True),
}
styles['Table Text']=ParagraphStyle('TableText',fontName='TNR',fontSize=10.5,leading=13,spaceAfter=0)
doc=Document(src);story=[]
cover_open=True
for item in doc.iter_inner_content():
    if isinstance(item,Paragraph):
        if any(br.get(qn('w:type'))=='page' for br in item._p.xpath('.//w:br')):
            story.append(PageBreak())
            cover_open=False
            continue
        if cover_open and not story:
            story.append(Spacer(1,5*cm))
        for blip in item._p.xpath('.//a:blip'):
            embed=blip.get(qn('r:embed'))
            if embed:
                blob=doc.part.related_parts[embed].blob
                from PIL import Image as PI
                with PI.open(io.BytesIO(blob)) as im:w,h=im.size
                extents=item._p.xpath('.//wp:extent')
                requested=(int(extents[0].get('cx'))/914400*2.54*cm) if extents else 14.4*cm
                width=min(requested,14.4*cm,500,22*cm*w/h);height=width*h/w
                story.append(RI(io.BytesIO(blob),width=width,height=height))
        if not item.text.strip():continue
        st=styles.get(item.style.name,styles['Normal'])
        if item.alignment is not None and int(item.alignment)==1:
            st=ParagraphStyle('Center'+str(len(story)),parent=st,alignment=TA_CENTER)
        story.append(RP(escape(item.text).replace('\n','<br/>'),st))
    elif isinstance(item,DocxTable):
        rows=[]
        for row in item.rows:
            rows.append([RP(escape(c.text),styles['Table Text']) for c in row.cells])
        if rows:
            t=Table(rows,repeatRows=1,hAlign='LEFT')
            t.setStyle(TableStyle([('GRID',(0,0),(-1,-1),.3,colors.grey),('BACKGROUND',(0,0),(-1,0),colors.HexColor('#E6DED0')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),4),('RIGHTPADDING',(0,0),(-1,-1),4)]))
            story.append(t);story.append(Spacer(1,8))
def footer(canvas,doc):
    canvas.setFont('TNR',9);canvas.drawRightString(19*cm,1.25*cm,str(doc.page))
SimpleDocTemplate(str(dest),pagesize=(21*cm,29.7*cm),leftMargin=3.5*cm,rightMargin=2*cm,topMargin=2*cm,bottomMargin=2*cm).build(story,onFirstPage=footer,onLaterPages=footer)
print(dest)
