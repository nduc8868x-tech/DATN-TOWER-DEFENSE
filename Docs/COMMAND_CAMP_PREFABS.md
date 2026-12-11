# Doanh trại dạng prefab

Scene: `Assets/_GAME/Scenes/CommandCamp.unity`.

Trong Hierarchy, mở `Command Camp Screen > Camp Layout > Camp Environment`.
Đây là prefab môi trường tổng, chứa các instance prefab độc lập:

- CommanderTent: lều chỉ huy.
- Watchtower: tháp canh kèm lính/cờ trên mái.
- MapTable: bàn bản đồ.
- CrateStack, Barrels: thùng gỗ và thùng tròn.
- Campfire: bếp lửa chưa đốt.
- Banner: cờ quân đội.
- Tree: cây; nhiều instance có kích thước khác nhau.
- PalisadeLeft / PalisadeBack / PalisadeRight: ba đoạn hàng rào theo phối cảnh.
- FenceSection: đoạn hàng rào ngắn dự phòng để dựng thêm.

Prefab nằm tại `Assets/_GAME/Prefabs/UI/CommandCamp/`.
Sprite nguồn và atlas: `Assets/_GAME/Art/UI/CommandCamp/Modular/`.

Chọn từng instance để chỉnh Rect Transform; pivot dưới giữa giữ vị trí chân vật thể.
Đây là các prefab UI 2D dùng Image, chung hệ tọa độ1600×900 với sảnh, không phải mô hình3D hay công trình chiến đấu.
Image của môi trường tắt Raycast Target nên không chắn nút HUD.

Terrain là nền đất/cỏ sạch, không còn vật thể in sẵn. Background cũ giữ nguyên file và được tắt trong scene để đối chiếu.
HUD, thứ tự phân cấp nút, điều hướng và kích thước Tấn công giữ nguyên.
Chỉnh prefab không chạy lại builder; script dựng chỉ hoạt động theo request/menu, không reset bố cục lúc Play.

Ảnh kiểm tra: `Docs/Validation/command-camp-modular.png`.

Đã test riêng21instance bằng cách dịch RectTransform trên bản sao preview và render từng lượt. Đưa tất cả props ra ngoài khung cho thấy nền sạch. Đã đối chiếu toàn bộ RectTransform trước/sau Play và thử đổi vị trí, kích thước, tỉ lệ21props trước Start: không reset. Test khôi phục bố cục, không lưu scene/prefab. Báo cáo và ảnh từng lượt: `Docs/Validation/CampPrefabDrag/`.
