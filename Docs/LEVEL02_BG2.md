# Level02 — Rừng Nấm Pha Lê

Scene: `Assets/_GAME/Scenes/Level02.unity`.
Mở trực tiếp và Play, hoặc thắng Level01 rồi chọn ô 2 ở Levels → Difficulty.
Scene được lưu từ New Scene đang mở của người dùng, bao gồm thay đổi chưa lưu. Camera, nền và hai Spline A/B được giữ nguyên. Bản dự phòng trước thiết lập nằm ngoài repo tại `C:/Users/Admin/Documents/ChatGPT/DATN/Level2-user-backup.unity`.

## Dữ liệu và prefab

- Cấu hình riêng tại `Assets/_GAME/Data/Levels/BG2`. Không thay chỉ số TowerData/EnemyData của Level01.
- Prefab BG2 tại `Assets/_GAME/Prefabs/BG2`, lấy hình từ các prefab được chú thích trong Word: Tower_Arrow / Tower_Arrow lv2, Tower_Rock / Tower_Rock_Lv2, Tower_Fire_Lv1 / Lv2, Tower_Barracks_Lv1 / Lv2; Enemy_Monster_09, 07, 04.
- Boss dùng hình Enemy_Monster_04 phóng lớn, nhuộm tím tạm thời. Lính dùng animation của Enemy_Monster_04, nhuộm xanh và không có component Enemy nên không được tính vào wave hoặc nhận bounty.
- Đổi hình lính trong AlliedSoldier_Placeholder: Visual, walkFrames/attackFrames/deathFrames. Đổi hình boss trong Enemy_BG2_boss, giữ Enemy/Health/Movement/Melee.
- LevelRules_BG2.useWaveUnlocks=false: cả bốn ô, bốn loại tháp và nâng cấp đều mở từ W1; giới hạn là vàng và tối đa Lv2. Khởi đầu 120 vàng, không thưởng vàng khi dọn wave. Xem LEVEL02_ECONOMY.md.
- 10 wave có thứ tự cố định, tổng 149 quái thường và 1 boss. W10 chia 24 quái thường A/B = 12/12; boss thêm ở B sau 4 giây. Mỗi WaveGroup trong BG2 là một lượt spawn và delayBeforeGroup là khoảng cách tới lượt trước. Không dùng interval để cộng thêm lần nữa giữa hai group.
- 15 giây chuẩn bị; bấm icon sọ ở đầu tuyến để gọi sớm. Không có nút Start Wave mới.

## Hợp đồng combat

Barracks vẫn dùng Tower/TowerHandle/ITowerFactory: giao dịch vàng, nâng cấp, bán và cleanup cùng một đường xử lý với các tháp khác. Tower có BarracksCombat không bắn projectile. Lính gửi damage qua Enemy.RequestHit → CombatResolver. Mỗi quái thường chỉ bị một lính giữ; boss cho tối đa ba lính đánh cùng lúc nhưng vẫn di chuyển và chỉ phản công một mục tiêu mỗi nhịp. Mỗi lính chỉ giữ một đối thủ.

EnemyData.floorDamageAfterArmor chỉ bật cho BG2 (28 × 0.7 → 19). Level01 giữ cách làm tròn hiện có. EnemyData.defeatOnEscape được chốt vào leakDamage của SpawnInfo khi spawn; boss thoát gửi một EnemyResolved với damage căn cứ tối đa, đi qua bookkeeping và ưu tiên Defeat hiện có.

Lính tối đa 2/3; HP 90/130; damage 8/12; nhịp 1.1/1 giây; hồi sinh slot 12/9 giây gameplay. P4 có RallyAnchor trên đoạn thoát chung; có thể chỉnh Transform này trong Inspector. Các ô khác tự chọn điểm trên spline gần trại nhất nếu chưa gán RallyAnchor; chưa có thao tác kéo rally trong game. Nâng giữ tỷ lệ HP lính sống; slot đang hồi sinh giữ thời gian còn lại, không hồi sinh tức thì. Bán/restart hủy lính và timer. Pause và 2× dùng Time.deltaTime, không nhân thêm damage hoặc tốc độ dữ liệu.

## Thông số tạm cần cân bằng

GDD chưa cho chỉ số quái đánh lính. Đang dùng trên EnemyMelee của prefab BG2:

| Loại | Damage/đòn | Nhịp đánh |
|---|---:|---:|
| Normal | 10 | 1.2s |
| Runner | 7 | 0.9s |
| Armored | 18 | 1.5s |
| Boss | 30 | 1.8s |

Boss không dừng khi bị lính giữ; giảm tốc 25% trong giao chiến. Slow lấy hiệu ứng mạnh nhất nên không cộng 25% này với Slow phép thành một tổng mới.

## Thiết lập lại

Menu `DATN/Integration/Configure Level02 BG2` chỉ chạy khi Level02 đang mở, ngoài Play Mode. Công cụ cập nhật lại các dữ liệu/prefab BG2 theo cấu hình cân bằng hiện tại, nên sao lưu các chỉnh cân bằng BG2 trước khi chạy lại. Công cụ không sửa spline hoặc bố cục Level01. Build Settings và ô Level02 trong Levels đã được gán.
## Cấu trúc BuildPoint

Các ô trong Hierarchy dùng tên BuildPoint_01–04, giữ ID gameplay P1–P4. Cấu trúc giống Level01: SpriteRenderer + CircleCollider2D + BuildPoint, chỉ một child BuildAnchor; ô 04 có thêm RallyAnchor. Giữ vị trí, scale và offset anchor đã căn cho map này; không sao chép offset vị trí của map Level01 sang map Level02. Các ô là đối tượng scene độc lập như Level01, không sửa prefab BuildPoint gốc.

Menu `DATN/Integration/Align Level02 BuildPoints With Level01` đồng bộ tên, icon, collider và dọn child Anchor không dùng. Configure Level02 BG2 cũng gọi bước này và nhận diện ô bằng PointId để không tạo trùng sau khi đổi tên.


## Boss pha lê đã triển khai — 02/12/2026

Enemy_BG2_boss đã thay hình tạm bằng100frame Boss LV 2, giữ GUID và chỉ số950HP/0,7/20%/20vàng. BossCrystalCombat kích hoạt Hộ Giáp một lần khiHP≤50%: dừng kết tinh0,8s, giáp4s giảm thêm20%damage (100raw:80→64), rồi hếtgiáp. AnimationIdle+ring/glow được dùng cho cast vì asset chỉ có5độngtáccơbản. Melee30/1,8s đồngbộvớiAttack, khôngdamageevent. Hai fullrun đối chứng Normal2× đều150quái/10wave/20mạng/3sao/134vàng, không cấp tiền hay sửa dữliệu. Chi tiết Inspector và kiểm thử: BOSS_LEVEL02_IMPLEMENTATION.md. Các đoạn nói boss dùng hình tạm phía trên là lịch sử trước cập nhật này.
