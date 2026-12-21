"""Reorganize the existing illustrated entity appendix without recreating images."""
from pathlib import Path
from docx import Document
from docx.text.paragraph import Paragraph

root = Path(__file__).resolve().parents[1]
folder = root / 'GAME_DESIGN_DOCUMENTATION/03_PHU_LUC'
source = folder / 'PHU_LUC_QUAI_BOSS_THAP.docx'
target = folder / 'PHU_LUC_QUAI_THUONG_BOSS_THAP_PHAN_CAP.docx'
doc = Document(source)
body = doc.element.body
all_nodes = list(body)
sectpr = body.sectPr
for paragraph in doc.paragraphs:
    if paragraph.text.startswith('Phụ lục ghi ') and ' cấu hình boss' in paragraph.text:
        paragraph.text = paragraph.text.replace('8 cấu hình boss', '12 cấu hình boss')
        break

def para(node):
    return Paragraph(node, doc._body) if node.tag.endswith('}p') else None

def is_heading(node, level):
    p = para(node)
    return p is not None and p.style.name == f'Heading {level}'

starts = [i for i, node in enumerate(all_nodes) if is_heading(node, 1)]
assert len(starts) == 5
front = all_nodes[:starts[0]]
sections = [all_nodes[a:b] for a, b in zip(starts, starts[1:] + [all_nodes.index(sectpr)])]
intro, mechanics, boss_section, regular_section, tower_section = sections

def split_entries(section):
    marks = [i for i, node in enumerate(section) if is_heading(node, 2)]
    assert marks
    return section[:marks[0]], [section[a:b] for a, b in zip(marks, marks[1:] + [len(section)])]

regular_header, regular_entries = split_entries(regular_section)
boss_header, boss_entries = split_entries(boss_section)
campaign_boss = [entry for entry in regular_entries if para(entry[0]).text.split(' — ')[0].split('. ')[-1] in {'b01','b02','b03','b04'}]
regular_entries = [entry for entry in regular_entries if entry not in campaign_boss]
assert len(campaign_boss) == 4 and len(boss_entries) == 8 and len(regular_entries) == 59

def title(node, value, style=None):
    p = para(node)
    p.text = value
    if style:
        p.style = style

title(regular_header[0], '2. QUÁI THƯỜNG')
title(mechanics[0], '3. BOSS VÀ CƠ CHẾ RIÊNG')
title(boss_header[0], '3.2. Danh mục boss theo màn', 'Heading 2')
title(tower_section[0], '4. THÁP VÀ BIẾN THỂ THEO MÀN')
for entry in regular_entries + boss_entries + campaign_boss:
    para(entry[0]).style = 'Heading 3'

def heading(text):
    p = doc.add_paragraph(text, style='Heading 2')
    return p._p

groups = [
    ('2.1. Quái chiến dịch', [e for e in regular_entries if '— Campaign' in para(e[0]).text]),
    ('2.2. Quái trong bộ dữ liệu chung', [e for e in regular_entries if not ('— Campaign' in para(e[0]).text or '— BG' in para(e[0]).text)]),
    ('2.3. Biến thể quái theo màn', [e for e in regular_entries if '— BG' in para(e[0]).text]),
]
assert sum(len(g) for _, g in groups) == len(regular_entries)
regular_nodes = list(regular_header)
for label, entries in groups:
    regular_nodes.append(heading(label))
    for entry in entries:
        old = para(entry[0]).text
        title(entry[0], old.split('. ', 1)[-1])
        regular_nodes.extend(entry)

title(mechanics[0], '3. BOSS VÀ CƠ CHẾ RIÊNG')
mechanics.insert(1, heading('3.1. Cơ chế đặc biệt'))
boss_nodes = list(mechanics) + list(boss_header)
for entry in boss_entries:
    title(entry[0], para(entry[0]).text.split('. ', 1)[-1])
    boss_nodes.extend(entry)
boss_nodes.append(heading('3.3. Boss chiến dịch'))
for entry in campaign_boss:
    title(entry[0], para(entry[0]).text.split('. ', 1)[-1])
    boss_nodes.extend(entry)

new_order = front + intro + regular_nodes + boss_nodes + tower_section
for node in list(body):
    if node is not sectpr:
        body.remove(node)
for node in new_order:
    body.insert(len(body) - 1, node)

assert len(doc.inline_shapes) == 108 and len(doc.tables) == 110
doc.save(target)
print(target)
