# Prefab riêng BG3/BG4

Ngày 30/11/2026: đã tạo và nối bản sao độc lập cho mỗi BG.

Trong `Assets/_GAME/Prefabs/BG3` và `Assets/_GAME/Prefabs/BG4`, mỗi thư mục có:

- 8 tháp: `Tower_BG3_arrow_Lv1`, `Tower_BG3_arrow_Lv2`; tương tự `rock`, `magic`, `barracks`. BG4 dùng tiền tố `Tower_BG4_`.
- 6 projectile: `Projectile_BG3_arrow_Lv1/Lv2`, `rock`, `magic`; BG4 tương ứng.
- `AlliedSoldier_BG3` / `AlliedSoldier_BG4`.
- 3 quái normal/runner/armored riêng và boss có sẵn (`Enemy_BG3_Golem` / `Enemy_BG4_SealGuardian`).

TowerData trong `Assets/_GAME/Data/Levels/BG3` và `BG4` đã gán prefab mặc định, prefab từng cấp và đạn từng cấp tương ứng. EnemyData và BarracksCombat.soldierPrefab cũng trỏ trong cùng BG. Sửa vị trí Muzzle, LightningVisual, bệ đá, collider, scale hoặc component của prefab BG3 sẽ không sửa prefab BG2/BG4.

Sprite, PNG, material, animation controller và script vẫn chia sẻ. Sửa chính các asset nguồn đó có thể ảnh hưởng nhiều BG; cần nhân bản riêng asset nguồn nếu muốn thay đổi nội dung của chúng cho một BG.

Các prefab là bản thường, không variant. Menu `DATN/Integration/Make BG3 BG4 Prefabs Independent` tạo bản thiếu và nối tham chiếu, không ghi đè prefab đích đã tồn tại. Level03Setup/Level04Setup đã tích hợp bước này cho lần tạo scene mới. Không chạy lại toàn bộ setup lên scene người dùng đã căn.

Kiểm tra: Unity compile, Console không error; audit 19 prefab mỗi BG không có phụ thuộc prefab sang BG khác; 16 prefab tháp giữ hierarchy/local transform, data giữ damage/cost/cooldown. Play Mode cả Level03/04: pointerClick UI mua bốn loại, nâng tất cả Lv2, đúng prefab riêng và vị trí; lính sinh từ bản sao của BG. Fixture thêm3000 vàng chỉ trong trận thử; hồ sơ được khôi phục, trở lại Level03 Edit Mode. Chưa chạy lại toàn bộ10 wave sau khi tách; không thay số liệu cân bằng hoặc nội dung wave. Chưa commit/push.
