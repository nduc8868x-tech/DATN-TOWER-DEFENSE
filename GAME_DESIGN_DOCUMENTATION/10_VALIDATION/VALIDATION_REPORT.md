# Validation report — GDD 0.3

## Đã thực hiện

- Trích xuất 74 cấu hình tháp/cấp, 71 EnemyData và 1.338 nhóm wave từ ScriptableObject. Mỗi dòng dữ liệu có đường dẫn nguồn trong bảng tính.
- Kiểm kê đủ 30 scene Unity, 6.265 tệp không tính `.meta` và 5.190 file PNG/font trong `Assets/_GAME`.
- Tạo atlas 109 trang cho toàn bộ 5.188 PNG; 0 file không đọc được. `ASSET_VISUAL_CATALOG_INDEX.csv` nối số ảnh/trang với đường dẫn nguồn đầy đủ.
- Chuyển các bảng Markdown thành bảng Word, tạo 5 sơ đồ không giao cắt (gồm một sơ đồ điều hướng tổng hợp) và chèn ảnh tài nguyên trực tiếp từ project. GDD Word có 16 bảng và 39 hình.
- Bổ sung ma trận chức năng màn hình có nguồn mã cho 17 nút/nhóm đã kiểm tra bằng đọc code.
- Xuất PDF 63 trang A4; render và kiểm tra contact sheet của cả 63 trang. Đã kiểm tra riêng bìa, mục lục, sơ đồ bán tháp, sơ đồ điều hướng, trang tài nguyên, trang asset và ma trận UI ở kích thước đọc được; không thấy tràn lề hoặc trang trắng bất thường trong các trang đó.

## Chưa hoàn tất / cần nhóm xác nhận

- Chưa có bộ tài liệu mẫu của giảng viên trong thư mục đính kèm hoặc repository, nên chưa thể đối chiếu cách trình bày với mẫu đó.
- Ảnh scene lấy từ bộ kiểm thử có sẵn: 19/30 scene có ảnh khớp tên, 11 scene còn thiếu ảnh runtime và được đánh dấu trong phụ lục; không thay bằng ảnh scene khác. Chưa chạy lại toàn bộ game trong lượt tài liệu này.
- Nguồn tác giả và giấy phép của asset chưa được xác minh; cột tương ứng trong Asset Inventory để trạng thái `Chưa xác minh`.
- Sơ đồ thể hiện luồng được nêu trong tài liệu nguồn; chưa thay thế việc kiểm thử điều hướng thực tế cho từng nút.
- PDF được dựng từ nội dung Word bằng công cụ xuất riêng; số trang và ngắt trang có thể khác khi mở DOCX trong Microsoft Word. Chưa kiểm tra trực quan từng trang DOCX bằng Word.
- Các quyết định thiết kế, giá trị prototype/online và tên thương hiệu cần nhóm phát triển xác nhận trước bản nộp cuối.
