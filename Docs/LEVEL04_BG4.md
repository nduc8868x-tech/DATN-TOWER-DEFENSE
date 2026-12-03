# Level04 Tàn Tích Cổ Ngữ

## Đánh giá và lựa chọn triển khai

Lv4 là màn kết chiến dịch: hai đường trái/phải nhập một đoạn chung đi xuống điện ấn. So Lv3, tổng quái tăng148→169, Runner39→58, Armored45→42. Áp lực chính là đổi tuyến cần phòng thủ: W1 chỉ A; W7 toàn bộ5 giáp ở A; W10 có9 giáp và boss ở B nhưng7 Runner ở A. Không tăng số ô xây.

Bảng GDD240 vàng đầu, thưởng20 mỗi wave và bounty cao cho dư1430 sau đội hình1000; phần mô tả lại chỉ thưởngW1–W9, chênh20 so bảngW10. Bản triển khai dùng kinh tế và combat Lv2/Lv3 để tránh tăng vốn đầu hoặc thay giá tháp chỉ nhằm qua màn.

## Cấu hình hiện tại

- Scene `Assets/_GAME/Scenes/Level04.unity`, data riêng `Assets/_GAME/Data/Levels/BG4`, prefab boss riêng BG4.
- Nền `Assets/_GAME/Art/Maps/game_background_4/game_background_4.png`; camera được giữ nguyên. Trước thiết lập scene chỉ có camera; bản sao nằm trong Temp/Level04-before-wiring.unity trên máy hiện tại.
- BuildPoint P1(718,647),P2(1366,529),P3(1027,881),P4(1467,220) theo ảnh1920×1080. P4 có RallyAnchor trên B. Cùng cấu trúc BuildAnchor/collider/marker của Lv2, không có khóa ô/tháp/nâng từW1.
- A từ trái thấp, vòng trên P1; B từ phải vòng giữa P2/P4; nhập(948,721), dùng chung5 knot cuối đi xuống Exit. Đoạn chung cùng Position/TangentOut và TangentIn sau nút nhập.
- Hai cụm UI IncomingWaveWarning_A_Left/B_Right gán spline riêng. Chỉnh RectTransform cha ngoài Play và nhìn Game View. W1 chỉ hiện A; từW2 có cảA/B. Chuẩn bị15 giây, tự gọi wave hoặc bấm icon gọi sớm.
- 20 mạng,120 vàng; không thưởng hết wave. Sao20=3,16–19=2,1–15=1. Boss lọt là Defeat qua pipeline combat; không thưởng bounty khi lọt.
- Dùng tám prefab tháp độc lập trong Assets/_GAME/Prefabs/BG4 (bốn loại, hai cấp), cùng đạn/lính/quái riêng; TowerData BG4 đã nối các bản sao. Xem Docs/BG3_BG4_PREFABS.md. Giữ giá, damage, tầm, nhịp, projectile, bệ đá, lính, HP-ratio/rally/respawn khi nâng,70% tiền bán. Không thêm sét lan hoặc sửa timeScale/multipliers.
- Không áp các quy tắc khác với Lv2 trong Word: vẫn làm tròn giáp xuống, dùng Slow mạnh nhất theo hệ thống hiện tại, không tự thêm boss Slow cap20%, không chỉ khóa Sell ởLv1, không thêm thao tác dời rally trong trận.

| Quái | HP | Speed | Giáp | Lọt |
|---|---:|---:|---:|---|
| Normal | 60 | 1,20 | 0% | 1 mạng |
| Runner | 40 | 1,90 | 0% | 1 mạng |
| Armored | 200 | 0,72 | 30% | 2 mạng |
| Hộ Vệ Nứt Ấn | 1100 | 0,56 | 20% | Defeat |

Đây là mức kế thừa Lv3 để playtest, không phải HP80/52/270/1400 gốc. Boss tăng từ950 củaLv3 lên1100. Boss hiện dùng tạm Monster04 nhuộm xám/phóng lớn; lính giữ hình tạm kế thừa BG2 nhưng prefab đã tách riêng BG4.

## Wave và ngân sách

| W | A N/R/G | B N/R/G | Giãn giây | Thu kills | Tổng kể cả vốn120 |
|---|---|---|---:|---:|---:|
| 1 | 7/3/0 | 0/0/0 | 4,00 | 252 | 372 |
| 2 | 2/2/1 | 5/2/0 | 1,90 | 90 | 462 |
| 3 | 1/3/1 | 5/2/1 | 1,85 | 59 | 521 |
| 4 | 2/4/2 | 5/1/1 | 1,75 | 73 | 594 |
| 5 | 2/5/0 | 5/0/4 | 1,65 | 83 | 677 |
| 6 | 2/4/2 | 4/2/3 | 1,60 | 92 | 769 |
| 7 | 0/3/5 | 7/4/0 | 1,55 | 99 | 868 |
| 8 | 4/4/3 | 3/3/3 | 1,50 | 109 | 977 |
| 9 | 3/3/4 | 4/5/3 | 1,45 | 122 | 1099 |
| 10 | 4/7/0 | 3/1/9 | 1,40 | 182 | 1281 |

W10 thêm1 boss B sau quái cơ bản cuối4 giây, khoảng36,2 giây từ đầu wave. Tổng68N+58R+42G+1boss=169. W1 giãn4 giây, bốn Normal trước Runner để một Cung khởi đầu có thời gian kiếm tiền nâng.

BountyW1 N30/R14; W2 N8/R6; W3+ N4/R3; G10/Boss40. Tổng1161 tiền kills+120 vốn=1281. Đội hình mỗi loại một tháp max1000 còn281; hai Cung+Phép+Đá max860 còn421 nếu hạ hết và không bán; ba Cung+Đá max880 còn401. Đây là kiểm toán, không bảo đảm mọi đội hình thắng.

## Nội dung và điều hướng

Lời nhắc trướcW1, sauW5 (chuẩn bịW6), trướcW10 được đặt trong LevelRules_BG4. VictoryEnding riêng trên GameGuiCoordinator Lv4 hiển thị lời kết phong ấn và nhãn CAMPAIGN COMPLETE. Field rỗng giữ nguyên giao diện các màn trước; không có cutscene/voiceover mới.

Scene đã thêm BuildSettings và ô4 trong Levels. Mở theo tiến trình sau khi thắngLv3 hoặc mở scene trực tiếp trong Editor. Công cụ `DATN/Integration/Configure Level04 BG4` chỉ dựng scene chưa có Systems; không tự chạy và không dùng để ghi đè bố cục đã căn.

Kết quả kiểm thử ghi tại LEVEL04_TESTS.md. Không commit/push trong tác vụ này.

Đã kiểm chứng: đội hình ba Cung(P1/P2/P3)+Đá(P4) thắngNormal2× đủ10 wave,20 mạng/3 sao,còn401 vàng. Xem LEVEL04_TESTS.md cho trình tự nâng, log và các giới hạn.


## Hình quái mới theo lựa chọn cuối

Thường: MonsterEnemy_04; nhanh: MonsterEnemy_01; giáp: MonsterEnemy_03. Boss giữ nguyên. Đã thay sprite/animation trong prefab riêng của BG, giữ EnemyData và thông số cân bằng. Đã kiểm tra tham chiếu trong Editor, chưa chạy lại toàn wave sau lần thay.


## Boss chiến binh khiên — 02/12/2026

Đã thay hình tạm Monster04 bằng asset Boss LV 4 trong Enemy_BG4_SealGuardian, giữ nguyênGUID/data/geometry. Phản Kích Cổ Ấn một lần khiHP≤50%: Guard0,6s → Counter1s với một hit ở0,6s → recovery0,1s. Hit15damage lên tốiđa3lính trongradius1,1; VFXkhôngdamage; khôngbuffgiáp hoặc đánhtháp/căncứ. Melee30/1,8sgiữnguyên, animationwindup0,5s. Hai fullrunNormal2× tắt/bật đều169quái/10wave/20mạng/3sao/401vàng bằnglineup3Cung+Đá; damagevớiLínhkiểm riêng fixture. Xem BOSS_LEVEL04_IMPLEMENTATION.md. Các dòng boss dùng hình tạm phía trên là lịch sử.
