# Menu xây tháp: giá và xác nhận

Cập nhật 01/12/2026.

- HUD_Level03 là nguồn bố cục/icon đã được người dùng chỉnh. Menu này đã đồng bộ sang HUD_Level01, HUD_Level02 và HUD_Level04; phần HUD khác giữ nguyên.
- Thiếu vàng: cả khung, icon con và giá được làm mờ bằng CanvasGroup. Giá vàng lấy từ TowerCatalog của level; không đổi giá hay chỉ số.
- Chọn điểm xây → bấm loại tháp → hiện tick xanh, mô tả và thông số thật. Tháp có tầm bắn hiển thị vòng phạm vi. Bấm tick lần nữa mới tạo một tháp và trừ tiền một lần. Chưa tạo bản sao tháp gameplay để xem trước.
- Đổi điểm, bỏ chọn, Pause, Restart, Victory/Defeat hoặc tắt HUD sẽ hủy lựa chọn đang chờ. Nếu mất vàng giữa hai lần bấm, tick bị vô hiệu hóa; có đủ vàng lại mới xác nhận được.
- Nâng cấp và bán vẫn thực hiện bằng một lần bấm.

## Chỉnh trong prefab

Mở Assets/_GAME/Prefabs/UI/Screens/HUD_Level01–04.prefab, tìm menu qua tham chiếu Build Menu của LevelHUD.

- BuildPurchaseButtonView trên từng nút: Price Text, Icon, Confirmation Tick, Visual Group và Unavailable Alpha.
- PriceText là chữ vàng dưới icon; giá cập nhật từ dữ liệu khi chơi, không nhập giá cố định vào chữ.
- Confirm Tick là đồ họa tick xanh với CanvasRenderer.
- BuildMenuSelectionView: Descriptions chỉnh tên/mô tả bốn loại tháp; Tower Information chỉnh bố cục thẻ. Thông số lấy từ dữ liệu thật. Thẻ tự đổi bên và giới hạn trong màn hình.
- LevelHUD có tham chiếu Build Selection được gán sẵn.
- Menu DATN/UI/Install Build Confirmation From HUD Level03 có thể đồng bộ lại menu từ HUD3 khi cần; thao tác sẽ thay menu tương ứng ở HUD1/2/4.

## Kiểm tra

Compile thành công. Play Mode Level01–04 qua sự kiện pointerClick của nút UI: giá/mờ khi thiếu vàng, hồi phục khi đủ vàng, chọn chưa trừ tiền, xác nhận chỉ tạo một tháp, đổi lựa chọn, hủy qua các trạng thái, nâng/bán, bật/tắt HUD không callback trùng, thẻ không ra ngoài canvas đều PASS. Đã bấm bằng chuột trong Game View Level03 để kiểm tra hình hiển thị. Dữ liệu gameplay không đổi. Chưa chạy Windows build hoặc kiểm tra cân bằng toàn bộ wave. Không commit/push.
