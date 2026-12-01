# Boss Lv2 — Golem Pha Lê

Kế hoạch và triển khai ngày02/12/2026. Nguồn: Boss/Boss LV 2.

## Asset và lựa chọn thiết kế

100PNG,1100×1100px,5nhóm20frame: idle/walk/attack/hurt/die. Hình golem tinh thể xanh, mắt vàng. Tiền tố0_specialty là tên bộ ảnh; không có clip lăn, nhảy hay kỹ năng riêng. Hộ Giáp Pha Lê dùng Idle + ánh sáng/vòng giáp do code dựng; không khẳng định asset chứa animation đó.

Kế hoạch: thay hình tạm ngay trong prefab BG2 hiện có, giữ GUID/root/healthbar; đồng bộ đấm30/1,8s; HP≤50% kích hoạt một lần: đứng kết tinh0,8s, giảm thêm20% damage nhận4s rồi trở lại bình thường. Không hồiHP/miễnslow/AOE/sinhquái. Kiểm thử fixture trước, sau đó so sánh hai trận Normal2× đủ10wave bằng cùng ngân sách120vàng và đội hình tham chiếu.

## Cấu hình giữ nguyên

EnemyData_boss BG2:950HP,0,7speed,20%armor,20vàng thưởng, bosslọtđíchDefeat. W10đườngB,sauquáicuối4s. Không sửa gold/wave/tháp/map hoặc bossLv3.

## Triển khai

- Assets/_GAME/Prefabs/BG2/Enemy_BG2_boss.prefab: Crystal Visual, Crystal Shield; rootrenderer giữ choAPI nhưng không vẽ. Controller riêng và5clip trong Animations/Enemies/BG2/Boss_Level02; art trong Art/Enemies/Bosses/Boss_Level02.
- BossCrystalCombat: một lần mỗi spawn, state Ready/Channeling/Shielded/Spent; Inspector Enable Shield, Trigger Health Fraction0,5, Channel Seconds0,8, Shield Seconds4, Damage Reduction0,2; Visual/Ring gán sẵn.
- EnemyMelee là nguồn damage duy nhất, AttackStarted chỉ vẽ; attackWindup0,5s trênbossnày, không có AnimationEvent damage.
- EnemyHealth thêm modifier tạm theo instance, mặc định1 và reset khi Initialize. Công thức: raw×(1−armor)×damageTakenMultiplier, làm tròn theo luật cũ và tối thiểu1. Với100raw:80bìnhthường,64khicógiáp,80sauhếtgiáp. Không sửa armor trongEnemyData.
- Pause/2× dùng thời gian gameplay; chết/restart/escape/tắtcomponent trảmodifier1 và tắtVFX. Slow vẫn hoạt động. Sprite/hiệuứng không kéo root khỏi spline.

## Kiểm chứng

Compile thành công. Fixture PASS: một lần khiHP≤50%; kết tinh0,8s/giáp4s; Pause/Resume2× ở hai pha và VFX; slow40% vẫn giữ;100raw→80/64/80 và tốithiểu1damage; chết ở hai pha hủy modifier/VFX, bounty20mộtlần và dọnxác; Restart dọn cảhai pha; đấm30/1,8s vớiwindup0,5s; bánBarracks trong lúc kết tinh không làm boss kẹt; boss cógiáp lọtđích vẫnDefeat. Kiểmtra EnemyHealth mới trênbossLv3: khôngcómodifier vẫn100raw→80.

Hai trận Normal2× đối chứng đã hoàn thành. Cùng đội hình: CungP4 đầuW1; CungP1 sau3quái; nângCungP4 trướcW2; PhépP3 trướcW3; nângCungP1 trongW4; nângPhép trướcW6; LínhP2 trongW8 và nângtrongW10. Bấm nút UI để mua/xác nhận/nâng; gọi wave sớm qua UI cảnh báo nếu tìm thấy, nếu không dùng cùng API TryCallNextWaveEarly. Vốn120 và vàng diệtquái, khôngcấp thêm vàng/HP/damage trong hai trận. Đối chứng chỉ tắt Enable Shield trên instance, không sửaasset.

| Kết quả | Tắt Hộ Giáp | Bật Hộ Giáp |
|---|---:|---:|
| Wave / quái |10 /150|10 /150|
| Mạng / sao |20 /3|20 /3|
| Vàng cuối |134|134|
| Số lần kích hoạt |0|1|
| Thời gian thực, giây |189,27|189,65|
| Boss sống, giây gameplay |30,72|31,61|
| Boss sau quái cuối, giây |4,000|4,001|
| Đạn nhắm boss P4/P1/P3/P2 |12/19/19/0|13/21/20/0|
| Tổng lính chết |9|9|
| Lính chết khi boss còn sống |1|1|

Đạn nhắm boss là ShotFired, không khẳng định mọi viên đều trúng. Số lính chết khi boss sống không chứng minh toàn bộ do boss gây ra. Khác biệt thời gian trận có sai số lịch frame, không dùng làm benchmark hiệu năng. Hai trận cho thấy mục tiêu3sao vẫn khả thi với kinh tế hiện tại; không bảo đảm mọi đội hình đều thắng.

Giữ0,8s/4s/20% sau thử. Fullrun log: Library/BossLevel02Acceptance-result.txt và bản sao Library/BossLevel02-fullrun.txt; ảnh hiệuứng: Library/BossLevel02-shield.png. Chưa fullwaveEasy/Hard/Normal1×/Windowsbuild; chưacommit/push.


## Hồi quy và hoàn tất

Sau chỉnh căn vòng giáp khi flip, fixture-only chạy lại PASS cả hai hướng, cùng các cơ chế damage/pause/cleanup. Báo cáo: Library/BossLevel02Acceptance-fixtures.txt. Hai fullrun không cần chạy lại vì thay đổi này chỉ dịch childVFX, không có collider/root/combat change.

Hồi quy Phép/Lính/path Level02/03/04 PASS: UI mua/nâng hai loại,4vaiquái×2tuyến, di chuyển, MagicProjectile làm mấtHP, sốlính2/3. Hash toàn bộData/Scenes, prefabBG3 và Enemy_Normal/Enemy_Runner người dùng đang sửa giống đầu tác vụ. PNG import giống byte nguồn; prefabbossBG2 giữ GUID. Profile/difficulty/background khôi phục, Editor trở lạiLevel04EditMode. Không commit/push.
