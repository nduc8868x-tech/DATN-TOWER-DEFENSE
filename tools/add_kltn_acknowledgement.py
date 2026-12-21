from pathlib import Path
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH

source = Path(r'C:\Users\User\Downloads\KLTN DATN.docx')
target = Path(r'E:\DATN-TOWER-DEFENSE-main\DATN-TOWER-DEFENSE-main\KLTN_DATN_BO_SUNG_LOI_CAM_ON.docx')
doc = Document(source)
paragraphs = doc.paragraphs
assert paragraphs[56].text == 'LỜI CẢM ƠN'
assert paragraphs[58].text == 'Em xin chân thành cảm ơn!'

thanks = [
    'Trong quá trình thực hiện đồ án tốt nghiệp “Thiết kế và xây dựng trò chơi phòng thủ tháp 2D bằng Unity”, chúng em đã nhận được sự hướng dẫn và hỗ trợ từ các thầy cô. Chúng em xin chân thành cảm ơn Học viện Công nghệ Bưu chính Viễn thông và Khoa Đa phương tiện đã tạo điều kiện học tập, cung cấp kiến thức nền tảng để chúng em hoàn thành đề tài.',
    'Chúng em xin gửi lời cảm ơn sâu sắc đến thầy TS. Phạm Vũ Minh Tú, giảng viên hướng dẫn đồ án. Thầy đã góp ý về định hướng nghiên cứu, cách tổ chức nội dung và quá trình hoàn thiện sản phẩm. Những nhận xét của thầy giúp chúng em rà soát các vấn đề kỹ thuật và trình bày kết quả rõ ràng hơn.',
    'Do thời gian và kinh nghiệm thực hiện còn hạn chế, đồ án khó tránh khỏi thiếu sót. Chúng em mong nhận được góp ý của các thầy cô để tiếp tục hoàn thiện sản phẩm và phương pháp làm việc. Chúng em xin chân thành cảm ơn.',
]
paragraphs[58].text = thanks[0]
paragraphs[58].alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
paragraphs[58].paragraph_format.first_line_indent = docx_indent = paragraphs[58].paragraph_format.first_line_indent
anchor = paragraphs[59]
for text in thanks[1:]:
    p = anchor.insert_paragraph_before(text, style='Normal')
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.first_line_indent = docx_indent

assert paragraphs[61].text == 'Sinh viên thực hiện'
paragraphs[61].text = 'Nhóm sinh viên thực hiện'

doc.save(target)
print(target)
