# Hai bộ quái bổ sung

Nguồn: `craftpix-net-519305-tower-defense-2d-game-kit/monster-character-2d-sprites/PNG` và `monster-enemy-game-sprites/PNG`.

## Nơi sử dụng

- `Assets/_GAME/Prefabs/Enemies/MonsterCharacters/Enemy_MonsterCharacter_01.prefab` đến `10`.
- `Assets/_GAME/Prefabs/Enemies/MonsterEnemies/Enemy_MonsterEnemy_01.prefab` đến `10`.
- EnemyData tương ứng: `Assets/_GAME/Data/Enemies/MonsterCharacters` và `MonsterEnemies`.
- Clip và AnimatorController riêng mỗi quái: `Assets/_GAME/Animations/Enemies/MonsterCharacters` và `MonsterEnemies`.
- PNG đã nhập: `Assets/_GAME/Art/Enemies/MonsterCharacters` (590 frame) và `MonsterEnemies` (1400 frame).

Mỗi prefab có Enemy, EnemyMovement/SplineAnimate, EnemyHealth, EnemyAnimationDriver, Animator, EnemyMelee và thanh máu sẵn. Tạo từ mẫu Enemy_Monster_01 hiện có, giữ xử lý combat/chết/dọn xác; dùng bản sao controller và bộ clip riêng. PNG có pivot dưới giữa, tỉ lệ canvas cao .78 world unit để có thể đổi quái mà không quá chênh kích thước. Không có cơ chế sát thương mới gắn vào clip.

MonsterCharacters có 10 frame/trạng thái, 10 FPS. Bộ này không có Idle: dùng một frame Walk đứng yên. Quái08 không có Jump: dùng một frame Walk dự phòng, không có animation nhảy thật. MonsterEnemies có 20 frame/trạng thái, 20 FPS, đủ Idle/Walk/Run/Attack/Hurt/Die/Jump. Walk/Run/Idle lặp; các trạng thái còn lại không lặp. Các clip Attack/Jump sẵn để gọi qua trigger Animator hiện có; không bổ sung hành vi nhảy hoặc đổi logic cận chiến hiện tại.

EnemyData mới là mẫu mặc định HP60, speed1.2, giáp0, bounty8, leakDamage1; chưa cân bằng cho vai trò cụ thể. Để dùng trong wave, thêm EnemyData vào EnemyCatalog của level và dùng enemyId tương ứng (`monstercharacter_01` hoặc `monsterenemy_01`, đến10). Hoặc gán prefab mới vào EnemyData của level khi muốn giữ chỉ số level. Chưa tự thay quái/wave của BG1–BG4.

Menu tạo lại phần thiếu: `DATN/Assets/Create 20 Monster Pack Prefabs`. Không ghi đè prefab/clip/data đã tồn tại. Menu kiểm thử: `DATN/Assets/Test 20 Monster Prefabs`, chạy scene trống rồi trả về scene ban đầu. Công cụ Editor dùng request tạm trong Library để tự thực hiện ở lần nhập ban đầu; không có request sẽ không tự chạy.

## Kết quả kiểm tra

Unity compile không lỗi. Đủ20prefab,20EnemyData,140clip,20controller; không thiếu component bắt buộc khi tạo. Play Mode trên20instance trong scene trống:

```text
20/20 Walk animations advanced in Play Mode
20/20 animations paused at timeScale=0
20/20 entered Die and hid health bars
20/20 corpses destroyed; isolated empty scene, no wave/profile changes
PASS
```

Đã trở lại Level03 Edit Mode sau thử. Chưa kiểm thử đủ20loại trên spline hoặc cả một wave; chưa tự gán các mẫu mới vào EnemyCatalog/wave. Không commit/push.

## Sửa ảnh prefab giống nhau

Đã thay override controller bằng AnimatorController riêng từng quái và gán Sprite sau Controller. Đã kiểm tra20/20sprite mặc định, sprite khiPlay và mọi frame clip trỏ đúng thư mục nguồn; Walk/Pause/Die/ẩnbar/Destroy đềuPASS. Xóa20overridecontroller cũ không còn dùng. GiữGUIDprefab/data và scene/wave.
