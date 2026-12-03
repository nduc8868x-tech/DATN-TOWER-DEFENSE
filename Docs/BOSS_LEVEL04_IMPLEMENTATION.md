# Boss Lv4 — Hộ Vệ Nứt Ấn

Kế hoạch và triển khai ngày02/12/2026. Nguồn: Boss/Boss LV 4.

## Phân tích asset

190PNG1100×1100:9nhóm nhân vật×20frame (Idle,Walk,Run,Attack,Hurt,Die,Jump,Specialty,Specialty_2) và10frame0_path_path. Chiến binh giáp/sừng/khiên; Specialty nângkhiên vàgiữthế, Specialty_2 phátấnđỏ ởkhiên, pathlàvệtglowmặtđất. Framepath000trongsuốt. Tênfile không tự xác định gameplay; hànhvi dưới là thiết kế cho dựán.

## Kế hoạch

Thay asset ngay trong prefabBG4 hiện có, giữGUID/root/bar. Phản Kích Cổ Ấn mộtlần khiHP≤50%: báo vòngbánkính1,1, dừngđi/nângkhiên0,6s, Counter1s vớiđiểmhit ở0,6s (frame12), hồi0,1s rồiđi. Mộtxung15damage/tốiđa3lính gầnnhất trongvùng; khôngđánhtháp/căn cứ/quái, không hồiHP/miễnslow/giáptạm. Animation/VFXkhôngphátdamage. Cậnchiến30/1,8sgiữnguyên, damageAOElàmộtđònriêngcóhẹnchỉmộtlần. GiữHP1100/speed0,56/armor20%/bounty40, W10B+4s vàbosslọtDefeat.

## Triển khai và Inspector

Prefab: Assets/_GAME/Prefabs/BG4/Enemy_BG4_SealGuardian.prefab. Guardian Visual làphầnhiểnthị, rootrenderer disabled giữAPIflip. Guard metadata căn pivot đểnângkhiênkhông kéo root; Counter Pulse dùng10frameglowvớiPPU/pivot vàscale theo radius. Khôngcollider/damagecallbacktrênVFX.

Component Boss Seal Guardian Combat: Enable Counter, Trigger Health Fraction0,5, Windup Seconds0,6, Cast Seconds1, Impact Delay0,6, Recovery Seconds0,1, Radius1,1, Burst Damage15, Max Targets3. Cácthamchiếu Visual/Warning/Pulse/PulseFrames đãgán. Animations/Enemies/BG4/Boss_Level04 có9clip/controller/VFXmaterial; Art/Enemies/Bosses/Boss_Level04 có190frame.

EnemyMelee vẫn lànguồncậnchiến, AttackStarted chỉvẽAttack; AttackWindup0,5s. Khiđangtụlực/cast, đòncậnchiếncũnếucóhẹn vẫn theo timer; không thêm damage từclip. Xungphảnkích chỉgọi TakeDamage1lần/unit tạiimpact, cap3hitthật. Pause/2× theotimeScale; chết/escape/Restart/tắtcomponent hủybộđếm, warning/pulse; khôngpháthitmuộn. Slow vẫn giữ.

## Kiểm thử

Compile thành công. Fixture PASS: ngưỡng50% một lần; Pause/Resume2× ở windup/cast/pulse; slow40% giữ nguyên;3mục tiêu gần nhất nhận15mỗiunit, mục tiêu thứ4khôngbịhit; ngoài radius1,1khôngnhậndamage; VFXkhônglặphit. Chết/Restart ở windup, casttrướchit vàVFXsauhit hủy đúng, bounty40mộtlần vàdọnxác. Đấmcậnchiến30/1,8s vớiwindup0,5s, bánBarracks trướcburst khônghitrác/khôngkẹtboss. Fixture forcedescape hủypending, táchriêng actualroute-endescape xácnhậnDefeat. Khôngthêmgiáp/hồiHP/stun.

Ảnh Library/BossLevel04-warning.png và BossLevel04-counter.png đã xem: vòng báo vùngcam ở chân, pose khiên và ấn lửa theoasset, glowmặtđất vàchildvẽkhôngdịchroot. Khung path000 trong suốt làđúng nguồn, pulsephátsáng ởcácframe sau.

Hai fullrun Normal2× đã đạt, dùng cùng đội hình tham chiếu: CungP1 mua/nângW1; CungP2 mua/nângW2; CungP3 muaW3,nângW5; ĐáP4 muaW6,nângW8. Mua/xác nhận/nâng quaButtonUI; gọi wave sớm qua nút cảnh báo nếu tìm thấy, nếu không dùng cùngAPI TryCallNextWaveEarly. Vốn120 + vàngkill, khôngcấp thêm tài nguyên/HP/damage trong trận. Đối chứng chỉ tắt Enable Counter trên instance runtime, khôngsửaasset.

| Kết quả | Tắt phản kích | Bật phản kích |
|---|---:|---:|
| Wave / quái |10 /169|10 /169|
| Mạng / sao |20 /3|20 /3|
| Vàng cuối |401|401|
| Số phản kích |0|1|
| Mục tiêu phản kích |0|0|
| Thời gian thực, giây |173,52|173,54|
| Boss sống, giây gameplay |19,98|20,59|
| Boss sau quái cuối, giây |4,006|4,003|
| Đạn nhắm boss P1/P2/P3/P4 |5/26/8/7|4/27/6/8|

Đội hình tham chiếu không có Barracks nên phản kích không có mục tiêu và không có lính chết. Damage15×3, giới hạn phạm vi/cap và bán trại được xác nhận bằng fixture riêng có cấp vàng, không phải fullrun với Lính. Đây là bằng chứng một đội hình vẫn đạt3sao, không bảo đảm mọi đội hình hoặc difficulty đều thắng. ShotFired đếm đạn nhắm boss, không khẳng định mọi viên trúng; sốgiâycó sai sốlịchframe, khôngbenchmarkhiệunăng.

Giữ bộ0,6s+1s+0,1s, impact0,6s, radius1,1, damage15/cap3. Logs: Library/BossLevel04Acceptance-result.txt; ảnh: Library/BossLevel04-warning.png và BossLevel04-counter.png. Chưa fullwaveEasy/Hard/Normal1× hoặc Windowsbuild. Chưa commit/push.

Impact Delay là giây gameplay từ đầu clip Counter; nếu đổi Cast Seconds, cần chỉnh Impact Delay tương ứng để giữ hit ở frame mong muốn (mặc định0,6/1=frame12/20).


## Hồi quy và trạng thái cuối

LevelCombatReferenceSmoke chạy lại PASS Level02/03/04:4vai×2tuyến mỗi level, di chuyển cảA/B, UI xây/nâng Phép/Lính, MagicProjectile gây damage, lính2/3 theo cấp. Hash toàn bộData/Scenes, prefabBG2/BG3 và Enemy_Normal/Enemy_Runner người dùng đang chỉnh không đổi so với đầu tác vụ. PNG import190frame giống byte nguồn. Đã khôi phục profile/difficulty/background và sceneLevel02 ban đầu, kết thúc Play Mode. Không commit/push.
