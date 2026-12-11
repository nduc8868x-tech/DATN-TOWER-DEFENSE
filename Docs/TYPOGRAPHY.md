# Typography chung

- Display: Roboto Bold (font có sẵn trong dự án), dùng tiêu đề và nút.
- Body: Liberation Sans, dùng mô tả, chat, tên người chơi, nhập liệu và chú thích.
- Number: Liberation Sans Bold, dùng giá, số dư, bộ đếm.
- Tiêu đề/nút giữ cỡ tối đa đã căn trong scene. Best Fit chỉ thu nhỏ chữ khi cần; không thay RectTransform.
- Giữ màu sắc, vị trí, kích thước khung, anchor và pivot hiện có. Nét viền nội dung giảm còn 0,35 px, số liệu 0,5 px để chữ nhỏ không bết; tiêu đề doanh trại tối đa 44 để cách thanh tiền. Logo có chữ vẽ sẵn trong ảnh giữ nguyên artwork.
- GameTypography trên từng đối tượng chữ có Role chỉnh trong Inspector. Font dùng chung ở Assets/_GAME/Resources/Typography.
- TdGuiScreen.Label gắn style cho chữ tạo bằng code; GameTypography giữ font theo Role khi các màn có code cũ gán font lúc Start.
- Text, TMP và TextMesh đều có đường áp dụng. Hai bảng TMP dùng atlas dynamic, chuẩn bị sẵn bộ dấu tiếng Việt.
- DATN/UI/Unify project typography chạy lại migration khi bổ sung màn/prefab; cần lưu scene đang sửa trước. Công cụ đối chiếu toàn bộ RectTransform trước/sau.

Kiểm chứng authoring: Docs/Validation/typography.txt.
Kiểm chứng Play: Docs/Validation/typography-runtime.txt; ảnh ở Docs/Validation/Typography.
