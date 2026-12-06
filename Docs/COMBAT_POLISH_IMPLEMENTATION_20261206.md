# Combat polish — 06/12/2026

## Thay đổi

- Đá ngắm đón theo vị trí tương lai trên spline tại thời điểm bệ phóng nhả đạn, rồi khóa điểm rơi. Sát thương vùng chỉ gửi một lần lúc chạm đất; CombatResolver kiểm tra lại vị trí và identity/session trước khi trừ HP. Viền va chạm ngắn cho biết bán kính thật. Mảnh đá vẫn chỉ là hình ảnh.
- Cung dùng ArrowProjectile: vận tốc ban đầu + gia tốc trọng lực, hướng mũi tên theo tiếp tuyến quỹ đạo. Đạn có thể trượt nếu mục tiêu đổi tốc độ/di chuyển khỏi điểm ngắm sau khi bắn; không còn gây damage từ xa cho quái đã ra ngoài vùng tiếp xúc. Tháp phép giữ MagicProjectile/tia sét và slow hiện có.
- BallisticFlight tính vị trí trực tiếp theo thời gian của từng phát: bay lên, đạt đỉnh, rơi xuống đúng điểm đã chốt. Trong game 2D, cao độ được vẽ theo hướng lên màn hình; bóng nằm trên mặt đất và chạy dưới đạn. Không dùng Bezier hay homing cho cung/đá.
- Lính có trạng thái Idle/Walking/Attacking/Dying. Chỉ animation đánh khi có mục tiêu sống ở cự ly đánh; thả mục tiêu và hủy windup của quái khi ngừng giao chiến.
- Chọn nhà lính → TẬP KẾT → click vị trí trong vòng tròn để điều quân. Click ngoài phạm vi bị từ chối. Esc/chuột phải/Pause/Restart hủy thao tác. Nâng cấp giữ vị trí tập kết và đội lính.
- Restart trên HUD, Pause và Retry của Defeat mở popup xác nhận. Mở popup dừng game. Hủy giữ trạng thái cũ (kể cả Pause và tốc độ2×); hủy ở Defeat vẫn dừng. Xác nhận mới khởi tạo một session mới ở1×.
- Quái có bóng dưới chân; HP giảm thật mới phát hiệu ứng máu/bụi/tia lửa theo loại. Hiệu ứng dùng thời gian gameplay, dừng khi Pause và được dọn khi Restart. Không gây thêm damage, bounty hoặc đăng ký quái.

## Chỉnh trong Inspector / Hierarchy

- `Assets/_GAME/Prefabs/UI/Screens/RestartConfirmationOverlay.prefab`: sửa bố cục/text popup. HUD_Level01…09 có instance con và tham chiếu trong GameGuiCoordinator; có thể bật instance để xem trong Edit Mode.
- `HUD_LevelXX/BuildMenu/RallyButton`: nút tập kết, chỉ hiện khi chọn nhà lính. Tham chiếu `LevelHUD.Rally Button` đã gán.
- Prefab nhà lính của BG tương ứng → `BarracksCombat / Rally Move Range`: bán kính đặt điểm tập kết (mặc định3.5 đơn vị); khác với Engagement Range (phạm vi bắt quái quanh điểm tập kết).
- Prefab đạn cung → `ArrowProjectile / Arc Height` và `Contact Radius`; prefab đạn đá → `Projectile_Rock / Arc Height` (đang2.25). Cooldown, damage, speed trong TowerData không được nhân thêm theo2×.
- Prefab quái → `EnemyCombatPresentation`: Body là renderer đang hiển thị; Shadow Width/Depth/Offset chỉnh bóng; Hit Style chọn Blood/Dust/Sparks. Boss dùng renderer con thật, không dùng renderer placeholder bị tắt.
- `Tower / RockTowerLift`: các thời gian nhún/nâng/hạ/nạp và độ cao bệ giữ nguyên cơ chế hiện có, vẫn chỉnh được trong Inspector.

## Phạm vi

Không đổi giá, damage, thưởng, HP, quota wave, spline, map, BuildPoint/BuildAnchor hoặc kích thước tháp. Bóng và hạt trúng đòn là sprite thủ tục đơn giản; hiệu ứng đá vỡ tái sử dụng asset CraftPix đã gán. Không cần asset mới để chạy.

`LevelHUD.Restart()` là API reset tức thời phục vụ coordinator sau xác nhận và bộ kiểm thử. Nút UI phải đi qua `RequestRestart()`, không nối trực tiếp vào `Restart()`.

## Kiểm chứng

Xem các file `Docs/Validation/COMBAT_POLISH_*_20261206.txt`. Bộ kiểm thử có sao lưu/khôi phục hồ sơ và scene ban đầu; các thao tác UI được gửi qua Button/EventSystem trong Play Mode, không chỉ gọi API game.

- Play Mode: tham chiếu popup/nút tập kết đủ9scene; hủy/xác nhận Restart từ HUD/Pause/Defeat, Running và Victory; resume2×; đá/cung kiểm tra riêng tại2×; đá trong/ngoài bán kính, kiểm tra lại request chờ, nổ một lần, mảnh không damage; cung trúng và trượt; runner trên spline; Pause flight/shadow/hitFX; cleanup Restart; lính hết mục tiêu ngừng đánh; tập kết và nâng cấp giữ đội; bán tháp trước lúc nhả đá hủy phát bắn.
- Đối chiếu905transform gốc của111prefab trước/sau: không đổi vị trí/kích thước/anchor.
- Fullrun tự nhiên Normal2× map5–9: đủ50wave/858quái, cả5màn Victory20mạng/3sao, vàng cuối58/82/178/125/171; không cấp thêm vàng/HP. Runtime errors=0. Xem COMBAT_POLISH_Natural_20261206.txt.
- Chưa xuất/chạy Windows build; chưa fullrun Easy/Hard và tất cả đội hình. Kết quả một đội hình tham chiếu không chứng minh mọi cách xây đều thắng.
Đã xem trực tiếp Game View của popup (chữ Việt/bố cục) và nút Tập kết/vòng phạm vi. Tham chiếu CombatSandbox đã sửa; suite debug cũ chưa chạy lại toàn bộ, các tình huống combat tương ứng được kiểm tra bằng CombatPolishAcceptance.
