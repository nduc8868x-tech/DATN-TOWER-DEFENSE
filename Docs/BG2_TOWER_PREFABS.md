# Prefab tháp BG2 theo cấp

Thư mục: `Assets/_GAME/Prefabs/BG2`.

| Loại | Lv1 | Lv2 |
|---|---|---|
| Cung | Tower_BG2_arrow_Lv1 | Tower_BG2_arrow_Lv2 |
| Đá | Tower_BG2_rock_Lv1 | Tower_BG2_rock_Lv2 |
| Phép | Tower_BG2_magic_Lv1 | Tower_BG2_magic_Lv2 |
| Lính | Tower_BG2_barracks_Lv1 | Tower_BG2_barracks_Lv2 |

Mỗi `TowerData_*` trong `Assets/_GAME/Data/Levels/BG2` có `Level Prefabs`: phần tử 0 = Lv1, phần tử 1 = Lv2. `Prefab` vẫn trỏ Lv1 để tương thích dữ liệu cũ. Các TowerData không có Level Prefabs tiếp tục dùng cách cũ.

Chỉnh ngoại hình, Body, kích thước, bộ phận bệ và Muzzle trực tiếp trong prefab tương ứng. Với BG2, runtime không ghi đè các sprite này bằng Body Sprite trong TowerData nữa. Các trường Body Sprite cũ vẫn giữ để tương thích/validation; thông số damage, cooldown, range, giá và Projectile Prefab vẫn nằm trong Levels của TowerData. Projectile sét BG2 giữ nguyên như trước.

Khi nâng cấp, hệ thống thay đối tượng tháp nhưng giữ TowerHandle dùng chung với BuildPoint. Vị trí dựng giữ nguyên; scale của prefab cấp mới được áp dụng. Giữ tỷ lệ cooldown, trạng thái hoạt động và bộ đếm phát bắn. Projectile đã phóng giữ dữ liệu riêng; bệ đá đang lấy đà được chuyển trạng thái cùng dữ liệu phát bắn đã chốt. Lính được chuyển sang tháp mới, giữ đối tượng, điểm tập kết, hồi sinh và nâng máu theo tỷ lệ.

Không đổi giá, damage, máu quái, wave, vàng ban đầu, scene, spline hoặc BuildAnchor. Không commit/push.

Kiểm tra Play Mode: mua/nâng đủ bốn loại qua sự kiện click UI; xác nhận đúng tên prefab Lv1/Lv2, vị trí không đổi, cooldown tỷ lệ 0,4 được giữ. Đội lính giữ cùng instance, HP 45/90 thành 65/130, rally giữ nguyên, hồi sinh 5 giây giữ nguyên. Vàng bổ sung chỉ dùng trong lượt thử và được xóa khi restart, không lưu vào scene/dữ liệu.

Chưa chạy lại toàn bộ 10 wave hay build Windows sau thay đổi prefab này. Kết quả cân bằng 3 sao trước đây là lượt thử trước khi tách prefab.

Kiểm tra bổ sung: nâng Đá trong windup thật giữ một projectile duy nhất và damage đã chốt là 30 (Lv1), dù tháp đã sang Lv2. Restart trở về 120 vàng, không còn tháp, projectile hay lính đang hoạt động. Console không có lỗi sau lượt thử.
