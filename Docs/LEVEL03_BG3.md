# Level03 Hẻm Núi Tử Ảnh

Scene: `Assets/_GAME/Scenes/Level03.unity`. Dữ liệu riêng: `Assets/_GAME/Data/Levels/BG3`.

## Cơ chế kế thừa Level02

- 20 mạng, 120 vàng; cả bốn ô và bốn loại tháp mở từ W1, tối đa Lv2.
- Không thưởng tiền cuối wave; thu nhập chỉ từ hạ quái, được chốt khi spawn.
- Giữ nguyên giá/damage/cooldown/range, đạn sét làm chậm, bệ đá, đội lính, tỷ lệ bán của Level02. Không thêm sét lan, không đổi làm tròn giáp, không thêm thao tác kéo rally trong trận.
- Dùng tám prefab tháp độc lập trong Assets/_GAME/Prefabs/BG3 (bốn loại, hai cấp), cùng đạn/lính/quái riêng; TowerData BG3 đã nối các bản sao. Xem Docs/BG3_BG4_PREFABS.md.
- Giữ Speed1×/2×, pause/resume, restart và combat cleanup dùng chung. Chuẩn bị15 giây, hai icon cảnh báo gọi wave sớm qua cùng cổng StartNextWave.
- Sao:20=3,16–19=2,1–15=1. Boss lọt đích là Defeat, không phụ thuộc mạng còn lại.

## Scene và đường đi

Bốn BuildPoint theo sơ đồ GDD: P1(1654,445), P2(1260,774), P3(820,732), P4(310,337) trên ảnh1920×1080. Dùng cấu trúc BuildPoint/BuildAnchor giống Lv2. P3 có RallyAnchor trên đoạn chung.

A vào mép phải phía trên, B vào mép phải phía dưới; hợp lưu tại khoảng(1055,637), thoát phía trái trên. Hai spline có cùng các knot và tangent ra trên đoạn chung, không đổi route khi quái bị chặn. Theo lựa chọn cuối của người dùng, dùng nền `game_background_3 (2)`; giữ camera và Transform nền đã căn. Nhánh B đã chỉnh theo lối dưới trên biến thể (2), thay cho cửa dưới của GDD. Bản scene trước thiết lập nằm trong Temp/Level03-before-wiring.unity trên máy hiện tại, không phải asset runtime.

Hai cụm UI trong LevelHUD: IncomingWaveWarning_A_Right, IncomingWaveWarning_B_LowerRight. Gán route theo tham chiếu trong LevelFeedback; chỉnh RectTransform của đối tượng cha ngoài Play và nhìn Game View. Canvas Overlay không cùng tọa độ thế giới với map.

## Quái và wave

Normal HP60/speed1,15; Runner40/1,85; Armored200/0,70/giáp30%; Golem950/0,58/giáp20%. Giữ cơ chế giáp làm tròn xuống của BG2. HP Normal/Runner/Boss dựa trên Lv2; Armored giảm từ250 trong GDD xuống200 vì mật độ giáp tăng lên45 con và chỉ có4 ô. Các cấu hình GDD được coi là giá trị khởi đầu để playtest, không ghi đè cơ chế Lv2. Boss dùng tạm Monster04 nhuộm xám trong prefab BG3 riêng; cần asset Golem chính thức sau này. Lính giữ hình tạm kế thừa BG2, prefab đã tách riêng cho BG3.

Tổng:63 Normal,39 Runner,45 Armored,1 boss =148. Mỗi nhóm hiện có một quái, delay từ nhóm trước; không cộng thêm interval hai lần.

| W | A N/R/G | B N/R/G | Giãn sinh giây |
|---|---|---|---:|
| 1 | 5/1/0 | 3/1/0 | 4,00 |
| 2 | 5/1/0 | 2/2/1 | 1,90 |
| 3 | 5/1/0 | 2/2/2 | 1,80 |
| 4 | 6/0/0 | 1/3/3 | 1,75 |
| 5 | 0/4/2 | 6/0/2 | 1,70 |
| 6 | 3/2/2 | 3/2/3 | 1,60 |
| 7 | 5/0/3 | 1/4/3 | 1,55 |
| 8 | 1/4/3 | 5/1/4 | 1,50 |
| 9 | 0/5/4 | 5/0/4 | 1,45 |
| 10 | 4/1/4 | 1/5/5 | 1,40 |

Boss thêm ở B W10 sau quái cuối4 giây: khoảng30,6 giây gameplay kể từ đầu W10. W1 sửa nhịp mở màn so với GDD: bốn Normal đầu trước Runner; giãn4 giây để một Cung với vốn120 có cơ hội kiếm vàng nâng cấp. Không tăng vốn đầu hoặc damage để bù.

## Kinh tế

Bounty: W1 Normal30/Runner14; W2 Normal8/Runner6; từ W3 Normal4/Runner3. Armored10, Golem40. Không có tiền dọn wave.

Với Armored10/Golem40: tổng bounty1126 + vốn120 =1246. Một Cung/Đá/Phép/Lính đều Lv2 đầu tư1000, còn246 nếu không lọt và không bán đổi. Đây là kiểm toán lý thuyết, không bảo đảm đội hình bất kỳ thắng. Các số khác với bảng GDD vì kế thừa chủ trương ít vốn đầu, nâng bằng tiền hạ quái của Lv2.

## Thiết lập và phạm vi kiểm chứng

`DATN/Integration/Configure Level03 BG3` chỉ chạy khi scene chưa có Systems. Không chạy lại để sửa một tham chiếu: công cụ từ chối ghi đè bố cục đã thiết lập. Chỉnh trực tiếp asset/scene khi đã có gameplay. Scene được thêm Build Settings và ô3 trong Levels; mở theo tiến trình sau khi thắng Level02.

Đã kiểm toán WaveData đủ quota,148 quái, thời điểm boss và tham chiếu cả4 loại tháp hợp lệ. Đã thắng Normal2× đủ10 wave với20 mạng/3 sao, còn386 vàng. Đội hình đã thử: Cung P4 lênLv2 ởW1; Cung P2 lênLv2 ởW2; Phép P3 muaW3, nângW4; Đá P1 muaW6, nângW8. Đây là đội hình đối chứng, không bắt buộc bốn ô theo vai trò gợi ý GDD. Xem LEVEL03_TESTS.md để biết log, kiểm tra controls/boss và giới hạn kiểm chứng.


## Hình quái mới theo lựa chọn cuối

Thường: MonsterCharacter_10; nhanh: MonsterCharacter_08; giáp: MonsterCharacter_07. Boss giữ nguyên. Đã thay sprite/animation trong prefab riêng của BG, giữ EnemyData và thông số cân bằng. Đã kiểm tra tham chiếu trong Editor, chưa chạy lại toàn wave sau lần thay.


## Cập nhật hình boss — 02/12/2026

Prefab Enemy_BG3_Golem đã dùng bộ golem đá phủ rêu do người dùng cung cấp tại Boss/Boss LV 3, thay hình Monster04 tạm. Giữ nguyên tham chiếu và chỉ số950HP/0,58/20%/40vàng. Chỉ thay hình/animation; kỹ năng lăn đang ở kế hoạch, chưa bật. Chi tiết triển khai và kiểm thử: BOSS_LEVEL03_IMPLEMENTATION.md. Các đoạn nói boss dùng hình tạm phía trên là nhật ký trước cập nhật này.


## Gameplay boss đã bật — 02/12/2026

BossGolemCombat đã gắn trong prefab BG3: lấyđà0,75s khiHP≤50%, lăn2s×1,4mộtlần rồi đi lại; vẫn nhận slow/damage, khôngtănggiáp/AOE. Đấm30/1,8s đồngbộ bằngwindup0,5s; chỉtimercombatgâydamage. Hai trậnNormal2× đối chứngtắt/bậtlăn đều20mạng/3sao/386vàng/148quái. Xem BOSS_LEVEL03_IMPLEMENTATION.md. Những dòng “kỹnăng chưa bật” ở nhật ký trước đã hết hiệu lực.
