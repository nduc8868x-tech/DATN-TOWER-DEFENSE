# Level05–09 — kế hoạch và cấu hình GDD

> Cập nhật 06/12/2026: người dùng đã sửa đường. Cấu hình gameplay hiện tại và nghiệm thu mới xem [đợt điều chỉnh đường](LEVEL05_09_ROUTE_REBALANCE_20261206.md). Các tọa độ/đường và kết quả02/12 dưới đây là lịch sử triển khai ban đầu.

Nguồn: năm GDD Làng Giới Tuyến, Sa Mạc Xương Trắng, Đèo Tuyết, Đầm Lầy Độc và Lòng Núi Lửa do người dùng cung cấp. Tọa độ thiết kế, quota và chỉ số được lưu tại Assets/_GAME/Editor/Level05_09.json.

## Kế hoạch thực hiện
1. Dùng camera/HUD/combat Lv4 làm nền, tạo scene05–09 riêng, nhập ảnh nền Craftpix gốc, dựng đường và đủ7/9/7/8/8ô xây theo GDD.
2. Tạo BG5–9 với catalog, TowerData, EnemyData,10WaveData và bản sao prefab tháp cấpI/II, đạn, lính và quái độc lập.
3. Nhập TD01/09/10 và boss01–04 được GDD chỉ định; dùng sprite/controller MC/ME có sẵn cho các quái còn lại. Không thêm poison/freeze hay kỹ năng boss mới vì GDD không quy định damage của chúng.
4. Giữ120vàng/20mạng, giá và combat BG4, mở mọi ô/towerW1, chuẩn bị15s/clickgọi sớm; bounty mở đầu30/14 rồi8/6, từW3 4/3, giáp10,boss40, thưởngclear0.
5. Gắn menu9màn bằng phân trang8ô hiện có; nối tiếp04→05→…→09. Lv8 dùng chung một cảnh báo cửa vào có nhãnA/B.
6. Compile, kiểm tra tham chiếu và PlayMode, thửUIxây/nâng, Pause/Restart/tốc độ, spawn/cổngboss/kết thúc và chạy thử wave. Ghi rõ kết quả thực tế sau kiểm thử.

Chưa commit/push. Không chạy lại builder khi scene đã tồn tại: công cụ từ chối ghi đè bố cục đã chỉnh.

## Kết quả cấu hình đã tạo

| Scene | Tên | Ô xây | Tuyến | N/R/G cơ bản | Boss | Tổng spawn |
|---|---|---:|---|---|---|---:|
|Level05|Làng Giới Tuyến|7|A cầu trên trái, B dưới phải → chung ra dưới trái|69/59/35|TD09, Kẻ Phá Cầu, tuyến A|164|
|Level06|Sa Mạc Xương Trắng|9|Một tuyến A vòng ốc đảo|68/50/39|Boss03, Cự Thú Xương Trắng, A|158|
|Level07|Đèo Tuyết|7|A phải trên, B phải dưới → chung ra dưới|68/76/38|Boss04, Hộ Vệ Băng, B|183|
|Level08|Đầm Lầy Độc|8|Cửa chung trái dưới → A nam/B bắc cây → chung ra phải|68/44/45|Boss01, Mộc Ma Đầm Độc, B|158|
|Level09|Lòng Núi Lửa|8|A phải dưới, B cầu bắc → vòng tượng → ra dưới|79/67/48|Boss02, Hộ Vệ Lò Nung, B|195|

Mỗi màn có10wave,120vàng/20mạng, chuẩn bị15giây. W1 sinh N trước R, W2–10 luân phiên tuyến và N–R–G đúng quota. Boss sau quái thường cuối W10 khoảng4giây; lọt boss mất20mạng và Defeat. Chỉ thắng khi lịch spawn hoàn tất và không còn quái sống. Sao dùng chung20/16–19/1–15mạng.

### Vị trí và dữ liệu cần chỉnh sau này

- Scene: `Assets/_GAME/Scenes/Level05.unity` … `Level09.unity`.
- Dữ liệu riêng: `Assets/_GAME/Data/Levels/BG5` … `BG9`: TowerCatalog,4TowerData,EnemyCatalog,4EnemyData,LevelRules và10WaveData.
- Prefab độc lập: `Assets/_GAME/Prefabs/BG5` … `BG9`: mỗi nhóm19prefab gồm8tháp cấpI/II,6đạn,1lính và4quái. Sửa đúng nhóm BG của màn đang chơi; sửa BG4 không tự thay các bản sao này. Sprite, material, script và animation nguồn được dùng chung có chủ đích.
- HUD riêng: `Assets/_GAME/Prefabs/UI/Screens/HUD_Level05.prefab` … `HUD_Level09.prefab`. Tham chiếu tới Systems/camera/route được giữ dưới dạng override trong từng scene vì prefab asset không lưu được scene-object reference.
- Art nền gốc: `Assets/_GAME/Art/Maps/Level05` … `Level09`; không dùng ảnh chú thích GDD làm nền.
- Template TD01/TD09/TD10, Boss01–04: `Assets/_GAME/Prefabs/Enemies/Campaign`, dữ liệu nguồn riêng tại `Data/Enemies/Campaign`, hình tại `Art/Enemies/Campaign`, animation tại `Animations/Enemies/Campaign`. Quái MC/ME tái sử dụng nguồn đã có, được sao chép thành prefab BG riêng khi tích hợp.
- Chỉnh điểm xây trong scene bằng `BuildPoint_01` … tương ứng P1…Pn; Giữ BuildAnchor, Collider2D và layer BuildPoint. `MenuAnchor` riêng đã được thêm cho39ô mới: menu được đưa vào trong mép màn hình, không dịch thân tháp, BuildAnchor hoặc spline. RallyAnchor mẫu nằm dưới P4 của Lv5/6/7/9 và P2 của Lv8. Có thể chọn loại tháp bất kỳ ở mọi ô từ W1.
- Chỉnh spline ở `Spline A`/`Spline B`. Không chỉ kéo một nhánh của đoạn chung: cần giữ các knot và tangent chung trùng nhau. Lv8 có cả đoạn vào chung và đoạn ra chung đã kiểm tra bằng từng Bezier control point.
- Dữ liệu GDD gốc đã chép thành `Assets/_GAME/Editor/Level05_09.json`. Đây là nguồn của công cụ tạo mới, không phải file runtime tự nạp; muốn cân bằng màn đã tạo, sửa các asset BG tương ứng.

### Giao diện và tiến trình

Giữ8ô/menu và nút chuyển trang hiện có: trang1 là màn1–8, trang2 có màn9. Mở khóa dựa vào kết quả thắng màn trước; không đặt unlocked tất cả. Next ở Lv4–8 đi tới Difficulty của màn kế; Lv9 tắt Next và hiện Campaign Complete. Hồ sơ cục bộ cũ dùng nguyên SaveKey.

Lv8 có một cảnh báo ở cửa chung, nhãn A hoặc A+B theo các tuyến wave sắp dùng. Những màn hai cửa có cảnh báo riêng cho từng cửa. Cảnh báo vẫn có vòng countdown và click gọi wave sớm. Nhãn chỉ hiện A/B, không hiện tên component kỹ thuật. Viền chữ giúp đọc được trên nền tuyết.

Bộ đếm Wave của HUD_Level06 đặt ngang hàng trên cùng để không che P5(160,212). Cảnh báo Lv5 hạ dưới HUD tài nguyên; cửa trên Lv7 và cầu bắc Lv9 đặt thấp hơn hàng nút điều khiển. Chỉ chỉnh các HUD mới; HUD_Level04 chỉ đổi câu kết dẫn sang Lv5.

Không tự thêm sát thương độc, đóng băng, giảm tốc môi trường hay kỹ năng boss đặc biệt khi GDD chưa có thông số. Boss mới dùng di chuyển/combat nền, melee30/1,8giây, HP/giáp/tốc độ/bounty theo GDD; animation không tự gây damage. Với Boss04 chỉ dùng frame `0_boss_*`; frame `0_specialty_*` là đối tượng khác, không trộn vào clip boss.

## Nghiệm thu đã chạy

- Unity Editor6000.3.11f1 compile; Play Mode không có Error/Exception trong lượt fixture cuối.
- Audit native5scene và dependency:0lỗi tham chiếu,7.301serializedobjects/2.727dependency paths được rà soát.
- Đối chiếu độc lập50WaveData với quota GDD: tổng164/158/183/158/195, đúng tuyến boss/delay4s, W1 N trước R và clearReward0.
-39ô xây ×4loại tháp: click nút chọn → tick → xây đúng1 → nâng cấpII → bán. Kiểm tra thêm raycast UI không che tâm ô, collider và layer trỏ đúng BuildPoint. Vàng thêm chỉ dùng trong fixture chức năng này. Lượt fixture cuối còn kiểm tra bốn góc của mỗi nút xây nằm trong Canvas, gồm các ô sát mép dưới; preview HUD mới là120vàng/20mạng/1trên10wave.
- Auto-wave bằng chuột thật ở Lv5: bấm Restart rồi không gọi wave sớm; wave1 tự sinh đủ10quái, hoàn tất rồi tự chuẩn bị wave2 với cả2cảnh báo. Ca này cố ý không xây tháp nên quái lọt, không dùng làm kết quả cân bằng; xem Docs/Validation/LEVEL05_AutomaticWaveUI.txt.
- Nút Speed/Pause/Resume và nút Restart thật trên PauseOverlay:2× → Pause0 → Resume2×, restart từ pause về1× và120vàng.
- Boss từng màn đúng HP/tuyến/flag; chết dọn xác, cộng40vàng đúng1lần khi gửi hit trùng; boss thật đi hết spline gây Defeat và khóa Speed. Animation chết cần thời gian clip cộng hold/fade; fixture đợi3giây, không bỏ qua coroutine.
- Fixture Victory: lưu3sao, mở màn kế, nút Next thật đi tới Difficulty đúng PendingLevel; Lv9 Next tắt, CampaignComplete hiện. Nút chuyển trang menu hoạt động.
- Chuột thật ở Game View Lv5: chọn P1, click Cung thấy mô tả/phạm vi và chưa trừ tiền; click tick mới tạo1tháp,120→20vàng. Click Speed chọn2×. Không có lỗi runtime; đã khôi phục hồ sơ/difficulty/background/scene ban đầu sau fixture.

### Lượt chơi tự nhiên — đã hoàn tất

Normal 2×, bắt đầu120vàng, không thêm vàng/HP, không giết quái bằng fixture. Lượt thử dùng nút cảnh báo thật để gọi wave sớm. Đã có phương án thắng đủ20mạng/3sao ở cả5màn:

|Scene|Wave hoàn thành|Quái spawn|Mạng|Sao|Vàng cuối|Delay boss (giây gameplay)|Thời gian thực (giây)|
|---|---:|---:|---:|---:|---:|---:|---:|
|Level05|10|164|20|3|58|4.003|177.61|
|Level06|10|158|20|3|182|4.005|188.46|
|Level07|10|183|20|3|178|4.005|205.14|
|Level08|10|158|20|3|65|4.004|207.78|
|Level09|10|195|20|3|171|4.001|226.41|

Đội hình và thứ tự mua được lưu trong `Assets/_GAME/Editor/Level05_09PlaytestStrategies.json`. Wave trong file này là mốc sớm nhất; chỉ mua khi đủ tiền hạ quái. Những bước mua cuối cùng có thể không thực hiện nếu boss đã chết trước lúc đủ tiền; vàng cuối là số đo thực tế, không phải phép tính giả định mọi bước mua đều diễn ra.

- Lv5: Cung P1/P3/P6, Đá P2, Phép P4, thêm Cung P7 cuối trận.
- Lv6: Cung P1/P6/P3, Đá P7, Phép P2. Thắng trước khi đủ tiền cho Lính P4 trong phương án này.
- Lv7: Cung P1 rồi Cung P4 trước lượt B; Phép I P6 từW3; bổ sung Cung P3 và Cung P7, Đá P5 cuối trận. Giảm tốc ở đoạn chung giúp xử lý giáp B kịp trước đích.
- Lv8: Cung P1 rồi Cung P4 ở đoạn ra chung trước W2, Cung P6 từ W3; Đá P3, Phép P7 và Lính P2.
- Lv9: Cung P1/P3/P5, Đá P6, Phép P2, thêm Cung P8. Thắng trước khi đủ tiền cho Lính P4 trong phương án này.

Các lượt chưa đạt được giữ nguyên trong `Docs/Validation/LEVEL05_09_Natural_FirstRun.txt`: Lv7 đặt Cung thứ hai ở P3 làm lọt Runner A và boss còn24HP tới đích; Lv8 ưu tiên P6 trước đoạn chung làm lọt1giáp A ở W2. Lượt Lv7 ưu tiên P4 đã thắng nhưng còn18mạng; sau đó dùng Phép giá90 ở P6 sớm để chặn giáp B lọt còn8HP, đạt20mạng. Một lượt thử mở đầu bằng Cung P6 bị dừng do lọt Runner W1; không dùng kết quả này làm nghiệm thu. Không chỉnh vàng, giá, damage, HP hay quota để sửa kết quả các lượt này.

Chi tiết cuối: `Docs/Validation/LEVEL07_Natural_Final.txt`, `LEVEL08_Natural_Final.txt`, `LEVEL05_09_FinalNaturalRuns.txt`. Đây là chứng minh có chiến thuật đạt3sao; không cam kết mọi cách xây đều thắng.

Chưa nghiệm thu Windows build, full Dễ/Khó/Thường1×, mọi chiến thuật hoặc màn hình khác1920×1080. Không cam kết mọi đội hình đều đạt3sao. Chưa commit/push trong tác vụ này.
