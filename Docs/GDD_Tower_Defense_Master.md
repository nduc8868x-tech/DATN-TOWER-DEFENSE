# GUARDIANS OF DAWN — GAME DESIGN DOCUMENT

**Tài liệu thiết kế tổng thể · Bản làm việc theo khung GDD 15 chương**  
**Dự án:** DATN Tower Defense · **Engine:** Unity 6 · **Cập nhật:** 12/12/2026

> **Quy ước trạng thái:** **Đã triển khai** = có trong project và đã quan sát/kiểm tra; **Prototype** = UI hoặc logic thử nghiệm, chưa phải dịch vụ phát hành; **Định hướng** = đề xuất chưa được nhóm chốt; **Cần xác minh** = thiếu dữ liệu kiểm chứng. Số liệu cân bằng phải lấy từ scene, ScriptableObject, prefab hoặc script hiện hành; không dùng giá trị minh họa làm mặc định toàn game.

## 1. TỔNG QUAN TRÒ CHƠI (GAME OVERVIEW)

### 1.1. Tên trò chơi (Game Title)

- **Tên làm việc trong bộ GDD màn chơi:** Guardians of Dawn.
- **Tên đang xuất hiện trên giao diện/project:** Tower Defense / DATN Tower Defense.
- **Trạng thái:** cần nhóm chốt một tên thương hiệu thống nhất trước khi đóng gói phát hành.

### 1.2. Ý tưởng chủ đạo (High Concept)

Game thủ thành fantasy 2D, nơi người chơi bố trí và nâng cấp các tháp để chặn nhiều đợt quái trên các tuyến đường có địa hình, cửa spawn và điểm xây khác nhau. Chiến dịch PvE là trụ cột; đấu hạng đối kháng 1v1 là nhánh online đang được tích hợp.

### 1.3. Giới thiệu ngắn về trò chơi (Elevator Pitch)

Đọc đường tiến quân, quản lý vàng và chọn đúng vị trí tháp để bảo vệ căn cứ qua các wave. Mỗi màn tạo thử thách bằng tuyến quái, nhịp wave và boss riêng; người chơi có thể tiếp tục chiến dịch hoặc thử sức trong đấu hạng 1v1.

### 1.4. Thể loại trò chơi (Genre)

- Chính: Tower Defense thời gian thực, chiến thuật bố trí công trình.
- Phụ: đấu chiến thuật đối kháng 1v1.
- Góc nhìn 2D cố định theo bản đồ; thao tác qua chuột/HUD trên bản PC hiện tại.

### 1.5. Nền tảng phát triển và phát hành (Platform)

- Engine hiện tại: Unity 6.3 LTS.
- Bản phát hành mục tiêu, cấu hình tối thiểu và cửa hàng phân phối: **Cần nhóm chốt**.
- Tài liệu không coi mobile là nền tảng đã cam kết; cần kiểm tra lại input, aspect ratio, hiệu năng và UI nếu chọn mobile.

### 1.6. Đối tượng người chơi (Target Audience)

Người chơi phổ thông thích chiến thuật nhịp vừa, thử nhiều cách bố trí/ nâng cấp và theo dõi diễn biến trận mà không cần điều khiển nhân vật trực tiếp. Độ tuổi mục tiêu và phân loại nội dung: **Cần nhóm chốt**.

### 1.7. Mục tiêu thiết kế (Design Goals)

1. Người chơi nhận biết ngay mục tiêu, đường quái, máu căn cứ, vàng và trạng thái wave.
2. Tháp có vai trò dễ phân biệt và tạo lựa chọn chiến thuật đáng kể.
3. Bản đồ và wave mới tăng thử thách bằng cơ chế được giới thiệu có chủ đích.
4. Thắng/thua, phần thưởng và hành động tiếp theo được giải thích rõ.
5. UI dùng đúng tài nguyên và phong cách hoạt hình fantasy của game, đồng nhất phân cấp thông tin.
6. Tính năng online hoặc giao dịch chỉ báo thành công khi có xác nhận từ dịch vụ tương ứng.

### 1.8. Trải nghiệm người chơi (Player Experience)

Người chơi quan sát → dự đoán hướng áp lực → đặt/nâng tháp → theo dõi hiệu quả → điều chỉnh trước wave tiếp theo → nhận kết quả và tiến triển. Cảm xúc mong muốn: làm chủ chiến trường, căng thẳng tăng dần khi wave/boss đến, thỏa mãn khi cấu hình phòng thủ hiệu quả.

### 1.9. Điểm khác biệt của sản phẩm (USP)

- Bản đồ có thể có nhiều cửa vào, nhiều nhánh và điểm hợp tuyến.
- Có chiến dịch thủ thành PvE cùng mode đối kháng 1v1 sử dụng cùng chủ đề tháp/quái.
- Bản đồ doanh trại và giao diện dùng chất liệu gỗ, sắt, giấy cùng nét vẽ 2D hoạt hình.
- USP cần được kiểm chứng bằng playtest so sánh; chưa tuyên bố độc quyền hoặc lợi thế thị trường.

### 1.10. Phạm vi sản phẩm (Game Scope)

**Phạm vi đang có trong project:** menu, doanh trại, hồ sơ, shop prototype, chọn mode/độ khó, chiến dịch và level PvE, đấu hạng 1v1 UI/logic, một số module tài khoản/social dạng prototype.  
**Chưa xác nhận hoàn thiện:** auth và cloud save thật, chat/bạn bè online, matchmaking giữa hai client, Elo server-authoritative, giao dịch thật, PvP 5v5, mobile release và chống gian lận.

### 1.11. Các chế độ chơi (Game Modes)

| Mode | Mô tả | Trạng thái |
|---|---|---|
| Phó bản / Chiến dịch | Chọn độ khó, bản đồ, level; chống các wave quái và đánh boss | Đã có scene/data; mức kiểm thử khác nhau theo level |
| Đấu hạng 1v1 | Hai người xây tháp, điều quân trên sân đối xứng; kết quả có thể ảnh hưởng Elo | Luật/UI và Photon Fusion đã tích hợp; chưa nghiệm thu hai client |
| Phòng riêng | Tạo hoặc tham gia phòng bằng mã; không tính Elo theo thiết kế hiện tại | Prototype/đang tích hợp |
| 5v5 | Chưa xác định luật, vai trò và kiến trúc trận | Định hướng, không thuộc scope đã xác nhận |

**Đầu ra chương:** game là tower defense fantasy 2D, dành cho người thích chiến thuật bố trí; khác biệt hiện hướng vào bản đồ nhiều tuyến và nhánh 1v1. Tên cuối, nền tảng và scope online cần phê duyệt.

## 2. CỐT TRUYỆN VÀ THẾ GIỚI (GAME STORY & WORLD)

### 2.1. Tổng quan cốt truyện (Story Overview)

Vệ Binh Bình Minh phát hiện một dòng năng lượng cổ đang thức tỉnh và làm biến dạng các vùng đất. Người chơi chỉ huy lực lượng phòng thủ, bảo vệ các tuyến dân cư, thu thập dấu vết và lần theo nguồn năng lượng về Lòng Núi Lửa. Mạch này là bản tóm lược từ các GDD level hiện có; cần biên tập kịch bản liên chương trước khi phát hành.

### 2.2. Bối cảnh trò chơi (Setting)

Thế giới fantasy gồm rừng, tàn tích, hẻm núi, sa mạc, đèo tuyết, đầm lầy và vùng núi lửa. Các khu vực được thể hiện qua map, sprite nền, công trình và loại quái từng màn.

### 2.3. Thế giới trong trò chơi (Game World)

Chiến dịch hiện có GDD cho Level 01–14. Level 01–09 là tuyến nội dung chính đang có scene/data; Level 10–14 có tài liệu màn riêng nhưng phải audit scene, mở khóa và runtime trước khi gọi là playable. World Map trong game là bản đồ chọn màn; cấu trúc chapter cuối cần thống nhất.

### 2.4. Các phe phái (Factions)

| Phe/nhóm | Vai trò | Mức đặc tả |
|---|---|---|
| Vệ Binh Bình Minh | Lực lượng người chơi điều khiển/phòng thủ | Tên xuất hiện trong tài liệu cốt truyện; mô tả nhân vật cần hợp nhất |
| Quái bị ảnh hưởng bởi năng lượng cổ | Lực lượng tấn công theo wave | Có nhiều loại và boss theo level; động cơ/lịch sử chưa chốt |
| Cư dân/người đưa tin | Nhân vật hoặc mục tiêu cần bảo vệ trong một số màn | Có đề cập ở GDD màn; cần xác nhận xuất hiện trong build |

### 2.5. Nhân vật và vai trò người chơi

Người chơi nhập vai chỉ huy, ra quyết định xây/nâng/bán tháp và điều hành trận qua HUD. Chưa có hồ sơ nhân vật chính, ngoại hình, giọng thoại hoặc danh sách nhân vật đồng hành được chốt trong master GDD.

### 2.6. Động cơ và mục tiêu của người chơi

Bảo vệ căn cứ và tuyến mục tiêu, đánh bại các đợt quái, tìm hiểu nguồn năng lượng cổ, mở khóa màn kế tiếp và hoàn thành chiến dịch. Trong đấu hạng, mục tiêu là phá căn cứ đối phương hoặc dẫn trước theo luật hết giờ.

### 2.7. Xung đột chính (Main Conflict)

Các vùng đất bị đe dọa bởi lực lượng quái và năng lượng cổ. Xung đột trận đấu thể hiện qua việc bảo vệ căn cứ trước áp lực tăng dần; nguyên nhân và phản diện trung tâm cần được xác nhận theo kịch bản chính thức.

### 2.8. Tiến trình cốt truyện (Story Progression)

| Chặng | Level | Vai trò hiện tại |
|---|---|---|
| Mở đầu và học thủ thành | 01 – Tàn Tích Cổ Ngữ | Làm quen đường, điểm xây và wave |
| Rừng và hẻm núi | 02 – Rừng Nấm Pha Lê; 03 – Hẻm Núi Tử Ảnh | Nhiều tuyến, boss và bảo vệ đường trinh sát |
| Phong ấn chương đầu | 04 – Tàn Tích Cổ Ngữ | Quay lại khu vực mở đầu, kết chặng đầu |
| Tuyến giới tuyến và vùng hoang mạc | 05 – Làng Giới Tuyến; 06 – Sa Mạc Xương Trắng | Hộ tống/giữ tuyến và phòng thủ theo địa hình |
| Vùng tuyết, đầm lầy, núi lửa | 07 – Đèo Tuyết; 08 – Đầm Lầy Độc; 09 – Lòng Núi Lửa | Tăng độ phức tạp tuyến và tiến tới kết thúc hiện có |
| Mở rộng | 10–14 | Có GDD level riêng; liên kết cốt truyện và trạng thái build cần kiểm tra |

### 2.9. Kết thúc trò chơi

Level 09 được mô tả là chặng kết thúc của chiến dịch hiện đang được kiểm tra; kết thúc cốt truyện, cinematic, trạng thái hậu game và vai trò Level 10–14 chưa được chốt. Không coi đây là kết thúc phát hành cuối cùng nếu Level 10–14 vẫn thuộc scope.

### 2.10. Storyboard

Storyboard tổng thể chưa có bản duyệt. Khung đề xuất để nhóm hoàn thiện: (1) phát hiện năng lượng cổ; (2) quái tấn công Tàn Tích; (3) truy dấu qua rừng/hẻm núi; (4) bảo vệ giới tuyến; (5) lần theo tinh thể qua sa mạc và đèo; (6) phong tỏa đầm lầy; (7) đối đầu nguồn năng lượng tại núi lửa. Mỗi beat cần ảnh, thoại, trigger trong game và điều kiện bỏ qua.

**Đầu ra chương:** tóm lược thế giới và mạch level ở trên; còn thiếu storyboard hình ảnh, phe/quái trung tâm và kết thúc được duyệt.

## 3. THIẾT KẾ LỐI CHƠI (GAMEPLAY DESIGN)

### 3.1. Tổng quan Gameplay

Thủ thành thời gian thực. Quái tự di chuyển theo tuyến; tháp tự tìm mục tiêu và tấn công; người chơi tác động chủ yếu bằng xây, nâng cấp, bán, gọi/điều phối wave hoặc dùng năng lực nếu level hỗ trợ.

### 3.2. Mục tiêu của người chơi

- PvE: giữ căn cứ qua các wave, hoàn thành điều kiện màn và tối đa hóa kết quả theo luật sao.
- Ranked 1v1: phá nhà địch hoặc thắng khi hết giờ theo lượng HP còn lại.

### 3.3. Vòng lặp cốt lõi (Core Gameplay Loop)

```text
Đọc bản đồ và wave → chọn vị trí → xây/nâng tháp → quan sát combat
→ điều chỉnh tài nguyên/đội hình → chặn wave → nhận kết quả
→ nâng tiến trình và mở thử thách tiếp theo
```

### 3.4. Vòng lặp trong màn chơi (Level Loop)

1. Xem mục tiêu, đường đi, cửa spawn, điểm xây và tài nguyên.
2. Chọn điểm xây hợp lệ, chọn loại tháp, xem giá/chỉ số và xác nhận.
3. Theo dõi quái, mục tiêu tháp, đạn và máu căn cứ.
4. Nâng/bán/đổi chiến thuật trong ngân sách.
5. Bắt đầu hoặc chờ wave kế theo luật level.
6. Kết màn bằng thắng/thua; xem sao/phần thưởng; chơi tiếp, chơi lại hoặc thoát.

### 3.5. Vòng lặp tiến trình dài hạn (Progression Loop)

Hoàn thành level → nhận kết quả/phần thưởng → mở khóa màn hoặc nội dung → thử bản đồ và độ khó mới. Hồ sơ, shop, tiền tệ, Elo và cloud save có phần đang local/prototype; không coi dữ liệu đó là progression server đã hoàn thiện.

### 3.6. Các giai đoạn trong màn chơi (Gameplay Phases)

- Chuẩn bị/đầu màn: xác định đường và điểm xây.
- Giao tranh: spawn quái, tự động combat, người chơi thay đổi bố trí.
- Chuyển wave: dọn nhóm hiện tại, nhận bounty và chuẩn bị wave mới.
- Kết thúc: thắng khi đủ điều kiện chiến dịch; thua khi căn cứ/mục tiêu thất bại.
- Ranked: chuẩn bị, giao tranh, phân định nhà bị phá/hết giờ, xác nhận kết quả.

Tên phase và điều kiện chính xác phụ thuộc từng scene/level; không phải level nào cũng có phase chuẩn bị giống nhau.

### 3.7. Cơ chế điều khiển (Player Controls)

| Input | Hành động hiện tại |
|---|---|
| Click điểm xây | Chọn điểm xây hoặc công trình |
| Click lựa chọn trong HUD | Chọn tháp, xác nhận xây/nâng/bán, điều khiển menu |
| Click nút wave | Gọi wave sớm khi level hỗ trợ |
| Click Pause/Speed/Restart | Tạm dừng, đổi tốc độ, khởi động lại theo UI level |
| Click/drag UI online | Chọn tháp, gọi quân, đổi tuyến theo giao diện đấu hạng |

Phím tắt, tay cầm, thao tác cảm ứng và remapping: **Cần xác minh/chốt**.

### 3.8. Góc nhìn và Camera

2D top-down/xiên nhẹ tùy artwork map, camera gameplay cố định theo scene. Ranked battle dùng sân đối xứng với hướng nhìn được điều chỉnh theo bên người chơi. Camera pan/zoom theo tay: chưa xác nhận là tính năng chung.

### 3.9. Luật chơi (Game Rules)

- Chỉ điểm xây hợp lệ mới nhận tháp; chi phí phải đủ và chỉ trừ khi giao dịch được xác nhận.
- Mục tiêu tháp, sát thương, tốc độ, tuyến và wave lấy từ data/prefab/script của level.
- Quái lọt căn cứ gây thiệt hại theo luật level.
- Các hành động đang mở phải được hủy hoặc khóa khi pause/restart/kết thúc để tránh trạng thái cũ còn hoạt động.
- Ranked match mô phỏng bởi host theo logic hiện tại; luật disconnect/forfeit còn cần nghiệm thu.

### 3.10. Điều kiện chiến thắng (Victory Conditions)

- PvE: hoàn tất wave/mục tiêu và không còn điều kiện thất bại; xác nhận từng level.
- Ranked: nhà đối thủ về 0 HP trong khi nhà mình còn HP; hoặc dẫn trước HP khi hết giới hạn 7 phút. Bằng HP là hòa theo `RankedRules` hiện được mô tả.

### 3.11. Điều kiện thất bại (Defeat Conditions)

- PvE: HP căn cứ/mục tiêu về mức thất bại hoặc điều kiện màn quy định.
- Ranked: nhà mình bị phá trước; xử lý rời trận/mất kết nối cần kiểm chứng theo trạng thái session.

### 3.12. Cơ chế tính điểm (Scoring System)

- PvE có sao/kết quả theo điều kiện level; tiêu chí và phần thưởng tra trong data/GDD riêng, không áp công thức chung khi chưa đối chiếu.
- Ranked có Elo cục bộ khởi tạo 1000, K hiện được mô tả là 24. Công thức authoritative, placement, season và chống chỉnh sửa cần chốt trước online public.
- Chỉ số trận có thể gồm HP còn lại, số tháp, thời lượng và kết quả; không phải tất cả đã lưu cloud.

### 3.13. Đường cong độ khó (Difficulty Curve)

Độ khó dựa trên số lượng/loại quái, HP/speed/armor, số cửa và nhánh, khoảng cách wave, quota xây và boss. Các mode độ khó Easy/Normal/Hard xuất hiện trong flow; hệ số thay đổi cụ thể phải trích từ data từng level. Chưa đưa ra đường cong tổng hợp cho cả chiến dịch vì chưa có bảng cân bằng tập trung đã xác minh.

**Đầu ra chương:** Core Loop và level loop đã định nghĩa; cần hoàn thiện sơ đồ điều khiển theo từng platform, luật level exceptions và chart difficulty bằng dữ liệu runtime.

## 4. THIẾT KẾ CƠ CHẾ TRÒ CHƠI (GAME MECHANICS)

### 4.1. Hệ thống bản đồ và ô lưới

Map dùng nền 2D, route/spline cho quái, cửa spawn, đích và các BuildPoint/BuildAnchor. Tọa độ và scale đang được đặt theo scene; không tự di chuyển khi sửa UI. Quy tắc snap/grid và kích thước ô: **Cần xác minh theo scene**.

### 4.2. Cơ chế xây dựng công trình phòng thủ

Chọn BuildPoint hợp lệ → chọn tower type → xem giá/thông tin → xác nhận → tạo công trình và trừ vàng. Điểm đã có công trình không cho xây mới trừ khi bán/nâng theo rule. Các loại tháp khả dụng phụ thuộc level.

### 4.3. Cơ chế nâng cấp công trình

Chọn tháp đã xây → xem cấp/chỉ số/giá → xác nhận nâng → cập nhật cấp và tài nguyên. Số cấp, thay đổi chỉ số, chi phí và nhánh nâng phải lấy từ tower data; master GDD không giả định bảng chung.

### 4.4. Cơ chế bán công trình

Chọn tháp → chọn bán → xác nhận nếu UI yêu cầu → xóa công trình và hoàn lại phần vàng theo logic level. Tỷ lệ hoàn lại cần lấy từ cấu hình triển khai.

### 4.5. Cơ chế phát hiện và lựa chọn mục tiêu

Tháp quét mục tiêu trong tầm và chọn theo target priority của loại tháp/logic scene. Ưu tiên (đầu/cuối đường, gần nhất, mạnh nhất) phải xác minh theo `Targeting` implementation; không tự ghi là một lựa chọn người chơi nếu UI không có.

### 4.6. Hệ thống chiến đấu (Combat System)

Combat tự động sau khi mục tiêu hợp lệ. Tower quyết định cooldown/bắn, projectile hoặc phép gây damage/status; enemy có HP, tốc độ, giáp/kháng và state theo dữ liệu. Có tower kiểu Cung, Đá, Phép và Barracks/lính ở các level hỗ trợ.

### 4.7. Cơ chế tính sát thương

Damage cuối phụ thuộc attack base, cấp tháp, armor/resistance, trạng thái và quy tắc riêng của projectile/area effect. Công thức chính xác cần trích từ source code hiện tại trước khi ghi bảng số; không mặc định `damage - armor` cho toàn bộ game.

### 4.8. Cơ chế đạn và va chạm

Arrow/Rock và projectile khác có hành vi bay/trúng/area theo từng implementation. Collision có thể xử lý va chạm mục tiêu, hết tầm hoặc lifetime. Mọi skin projectile tương lai phải đi kèm tower skin; không bán projectile như vật phẩm độc lập nếu design yêu cầu gắn với skin tháp.

### 4.9. Cơ chế di chuyển của kẻ địch

Enemy đi theo route/spline của màn, có thể rẽ/nhập nhánh và tiếp tục đến đích. Speed, path selection, stop/attack behavior và xử lý chết phải đối chiếu từng prefab/level.

### 4.10. Cơ chế sinh kẻ địch (Spawning System)

Spawner phát enemy theo nhóm, thời điểm, cửa vào và tuyến được cấu hình. Nhiều spawn point có thể hoạt động đồng thời. Cần giữ quota/timing theo wave data và không thay đổi route khi tinh chỉnh mỹ thuật.

### 4.11. Cơ chế đợt tấn công (Wave System)

Wave gồm cấu hình enemy, số lượng, spawn delay, cửa/tuyến và điều kiện kết thúc. Một số màn cho gọi sớm wave qua UI. Điều kiện chuyển wave thường chờ lịch spawn hoàn tất và enemy còn sống được xử lý; xác minh theo level cụ thể.

### 4.12. Cơ chế phòng thủ căn cứ

Base có HP/điều kiện mục tiêu; enemy lọt đích gây damage hoặc kích hoạt thất bại. Bảng HP ban đầu, damage mỗi quái và ngưỡng thua thay đổi theo mode/level.

### 4.13. Cơ chế hiệu ứng trạng thái (Status Effects)

Có thể có slow, poison, stun, burn, armor hoặc hiệu ứng đặc biệt theo enemy/tower data. Danh mục, stacking, duration, immunity và icon HUD **Cần xác minh từ source** trước khi coi là đặc tả chuẩn.

### 4.14. Cơ chế đặc biệt và điểm khác biệt của game

- Nhiều route/cửa spawn có thể buộc người chơi chia hỏa lực.
- Một số wave có boss/đặc tính riêng.
- Ranked 1v1 thêm tài nguyên, sức chứa, điều quân và đổi tuyến; thông số ở Chương 6.
- Cơ chế riêng từng màn được mô tả trong GDD level, không nhồi hết thành luật global.

**Đầu ra chương:** đặc tả luồng cơ chế đã có; công thức damage, targeting, status và collision cần rà source/data để thay các mục “Cần xác minh”.

## 5. THIẾT KẾ ĐỐI TƯỢNG (GAME ELEMENTS DESIGN)

### 5.1. Thiết kế công trình phòng thủ (Tower Design)

#### 5.1.1. Phân loại công trình

Cung (đơn mục tiêu/nhịp nhanh), Đá (đạn nặng hoặc diện theo cấu hình), Phép (sát thương/hiệu ứng phép), Barracks (sinh lính/cận chiến ở level hỗ trợ). Shop có thêm tên skin tower; skin không đồng nghĩa tower type mới.

#### 5.1.2. Vai trò của từng loại công trình

| Loại | Vai trò chiến thuật khái quát | Cần xác minh |
|---|---|---|
| Cung | Gây sát thương tầm xa, xử lý mục tiêu đơn | Damage, range, cooldown, ưu tiên mục tiêu |
| Đá | Đòn nặng/diện, xử lý nhóm theo cấu hình | Splash radius, projectile, tốc độ |
| Phép | Damage phép và/hoặc status | Damage type, status, kháng |
| Barracks | Triển khai lính chặn/đánh gần | Số lính, HP, respawn, rally |

#### 5.1.3. Bảng thuộc tính công trình

| Trường dữ liệu đề xuất | Ý nghĩa | Nguồn xác nhận |
|---|---|---|
| TowerId / tên | Định danh và nhãn UI | Tower data/prefab |
| Cost / upgrade cost | Giá xây và giá nâng | Catalog/scriptable/data level |
| Damage / damage type | Damage và loại damage | Combat implementation |
| Range / attack cooldown | Tầm và nhịp đánh | Tower stats |
| Projectile / area | Cách bắn và vùng tác động | Prefab/script |
| Level / upgrade path | Cấp và nhánh nâng | Upgrade config |

Chưa chép số chỉ số vào master cho đến khi xuất bảng runtime đáng tin cậy.

#### 5.1.4. Cơ chế tấn công

Tower tự tìm mục tiêu hợp lệ trong tầm, chờ cooldown, rồi bắn projectile hoặc gọi hiệu ứng phép/lính. Quy tắc ưu tiên mục tiêu phải ghi riêng theo tower.

#### 5.1.5. Hệ thống cấp độ nâng cấp

Cấp và thay đổi chỉ số phải lấy từ config của từng tower. Cần bổ sung bảng Level → cost → damage/range/cooldown → thay đổi ngoại hình sau khi export dữ liệu.

#### 5.1.6. Hồ sơ thiết kế từng công trình

Tạo một hồ sơ riêng cho mỗi tower type với: fantasy/role, strengths, counters, stats từng cấp, cost, target rule, projectile/VFX/audio, icon HUD, footprint, điểm đặt và test cases. Hiện hồ sơ master mới có role khái quát; dữ liệu chi tiết nằm trong project.

### 5.2. Thiết kế kẻ địch (Enemy Design)

#### 5.2.1. Phân loại kẻ địch

Các level có nhiều archetype quái; taxonomy global (thường/nhanh/giáp/kháng/bay/hỗ trợ) cần tổng hợp từ enemy catalog. Không suy rộng toàn bộ taxonomy từ tên sprite.

#### 5.2.2. Bảng thuộc tính kẻ địch

Trường cần quản lý: EnemyId, HP, speed, armor/resistance, base damage, bounty, route tags, size/collision, status immunity và animation set. Số liệu: **Cần export từ data hiện hành**.

#### 5.2.3. Hành vi và trạng thái

Spawn → di chuyển theo route → chịu tấn công/status → đến đích hoặc bị tiêu diệt. Boss có thể có state/phase riêng; chi tiết được đặt trong GDD level tương ứng.

#### 5.2.4. Khả năng đặc biệt

Ghi theo prefab/data thực tế, ví dụ kháng, tăng tốc, chia nhánh, gọi hỗ trợ hoặc kỹ năng boss. Danh sách global chưa được xác minh đầy đủ.

#### 5.2.5. Hồ sơ thiết kế từng kẻ địch

Mỗi hồ sơ cần: vai trò wave, silhouette/độ đọc, stats, route, counter phù hợp, animation, VFX, audio, bounty và hành vi tại base.

### 5.3. Thiết kế Boss (Boss Design)

#### 5.3.1. Danh sách Boss

Có boss được mô tả trong GDD/implementation Level02–04 và các GDD Level05–09. Danh sách canonical, tên và level xuất hiện cần hợp nhất từ `Docs/BOSS_*` và từng GDD màn.

#### 5.3.2. Thuộc tính và kỹ năng

HP, speed, armor, damage-to-base, resistances, kỹ năng và trigger phải trích theo boss cụ thể.

#### 5.3.3. Hành vi chiến đấu

Boss di chuyển theo route; có thể thay đổi áp lực bằng kỹ năng hoặc đặc tính. Mỗi boss cần telegraph rõ ràng để người chơi có cơ hội phản ứng.

#### 5.3.4. Các giai đoạn chiến đấu

Chỉ đặc tả nhiều phase nếu boss thực sự có phase trong implementation. Không thêm phase cho boss chưa có.

#### 5.3.5. Điểm yếu và điều kiện tiêu diệt

Điểm yếu/kháng và điều kiện defeat phải dựa trên code/data; chưa có bảng tổng hợp.

#### 5.3.6. Phần thưởng

Bounty và thưởng màn được xác định bởi config level/economy; cần đối chiếu source trước khi lập bảng tổng hợp.

#### 5.3.7. Hồ sơ thiết kế từng Boss

Mỗi boss: narrative hook, map/wave, stats, phase/state, telegraph, counterplay, VFX/audio, defeat condition, bounty và regression checks.

### 5.4. Thiết kế căn cứ (Base Design)

Base là mục tiêu cần bảo vệ trong PvE và điểm HP đối kháng trong Ranked. Ngoại hình, HP, damage khi lọt, UI hiển thị và điều kiện thua phụ thuộc scene/mode.

### 5.5. Thiết kế đạn (Projectile Design)

Projectile có hình, tốc độ/quỹ đạo, va chạm, damage, VFX trúng và lifetime riêng. Skin tháp có thể đi kèm skin projectile/hiệu ứng đồng bộ; nguyên tắc shop là bán gói skin tháp, không tách riêng đạn.

### 5.6. Thiết kế vật phẩm và đối tượng tương tác

Có điểm xây, công trình, cửa spawn, đường, mục tiêu, vật thể môi trường và vật phẩm Shop prototype. Tác dụng vật phẩm ngoài combat, stacking, thời lượng và giới hạn sử dụng phải lấy từ Shop/catalog.

### 5.7. Thiết kế chướng ngại vật và môi trường

Địa hình cần phân biệt phần chỉ trang trí với vật cản gameplay. Mỗi map phải ghi rõ route, footprint cấm xây, điểm xây, vùng va chạm, lớp sorting và phần tử có thể phá nếu có.

**Đầu ra chương:** khung hồ sơ object đã xác định; bảng stats và catalog canonical còn cần xuất từ data project.

## 6. HỆ THỐNG KINH TẾ VÀ CÂN BẰNG (ECONOMY & GAME BALANCE)

### 6.1. Các loại tài nguyên trong game

- PvE: vàng xây/nâng; HP căn cứ; sao/kết quả sau màn.
- Ranked: HP nhà, vàng, năng lượng, sức chứa quân và Elo.
- Meta/shop: tiền tệ và ownership hiện local/prototype; không phải giao dịch online đã xác nhận.

### 6.2. Nguồn thu tài nguyên

PvE nhận vàng khởi đầu và có thể nhận bounty khi hạ quái; phần thưởng hoàn màn theo config. Ranked bắt đầu bằng tài nguyên theo rules và nhận hồi năng lượng/thu nhập theo tick. Giá trị từng mode phải tách riêng.

### 6.3. Cơ chế tiêu hao tài nguyên

Vàng dùng xây/nâng; ranked energy dùng gọi quân/đổi tuyến theo rule; capacity giới hạn số quân đồng thời. Shop prototype trừ số dư local khi mua. Không dùng số dư local làm bằng chứng thanh toán.

### 6.4. Chi phí xây dựng

Lấy theo tower catalog/data level. Chưa đưa một bảng giá toàn cục vì giá có thể khác theo level/tower.

### 6.5. Chi phí nâng cấp

Lấy từ upgrade config; cần xuất theo tower type, level và mode.

### 6.6. Phần thưởng tiêu diệt kẻ địch

Bounty theo enemy config, có thể khác theo level/mode. Cần xác minh cách cộng vàng khi enemy bị tiêu diệt và không tính nhầm khi enemy thoát/fixture.

### 6.7. Phần thưởng hoàn thành màn chơi

Sao, mở khóa, tiền và vật phẩm theo điều kiện level/progression. Cần ghi rõ first-clear/replay và độ khó sau khi kiểm tra PlayerProgress.

### 6.8. Công thức tính sát thương

Chưa chốt công thức tổng quát trong tài liệu này. Tách damage cơ bản, armor/resistance, multiplier, area falloff và status theo implementation; lập unit table sau khi rà code.

### 6.9. Cân bằng sức mạnh công trình

Đánh giá theo damage/giây, cost efficiency, range, coverage tuyến, crowd control và khả năng nâng. Cần benchmark cùng map/wave, không chỉ so base damage.

### 6.10. Cân bằng sức mạnh kẻ địch

Đánh giá theo thời gian sống dưới DPS chuẩn, thời gian tới căn cứ, số tháp cần để xử lý, armor/status interaction và phần thưởng.

### 6.11. Cân bằng độ khó theo Level và Wave

Độ khó được điều chỉnh bằng composition, quota, spawn interval, cửa vào, nhánh route, boss và tài nguyên. GDD Level01–14 là nguồn cụ thể; master cần bổ sung Beat/Wave Chart đồng nhất sau khi kiểm tra phiên bản runtime.

### 6.12. Bảng thông số cân bằng tổng hợp

| Nhóm dữ liệu | Trạng thái | Việc cần làm |
|---|---|---|
| Tower cost/stats | Nằm trong data/script/prefab | Export theo type và upgrade level |
| Enemy stats/bounty | Nằm trong data/level | Export catalog và khác biệt từng level |
| Wave composition/quota | Có GDD/test records theo level | Hợp nhất chart và đối chiếu scene build |
| Ranked resources | Có `RankedRules` | Tách version, kiểm tra cross-client và balance |
| Shop price/wallet | Prototype/local | Ghi rõ currency và ownership demo |

**Đầu ra chương:** quy tắc đo cân bằng đã xác định; các số cụ thể chờ trích dữ liệu, tránh ghi sai/đã lỗi thời.

## 7. THIẾT KẾ MÀN CHƠI (LEVEL DESIGN)

### 7.1. Tổng quan hệ thống màn chơi (World Overview)

Chiến dịch là chuỗi map riêng, mỗi map có route, build points, spawn configuration, wave, boss/mục tiêu và điều kiện kết quả. `CampaignMap` và `CampaignStageDetails` là các màn chọn/đọc thông tin trước level.

### 7.2. Phân chia khu vực và chương (Worlds & Chapters)

Chapter grouping chưa được chốt. Tạm dùng vùng/narrative beats Level01–04 (tàn tích/rừng/hẻm núi), Level05–09 (giới tuyến đến núi lửa), Level10–14 (mở rộng) để tổ chức tài liệu, không phải tên chapter phát hành.

### 7.3. Quy tắc thiết kế màn chơi

- Mỗi map dạy hoặc kiểm tra một lựa chọn chiến thuật chính.
- Route, cửa spawn, điểm xây, đích và quota phải đọc được.
- Thử thách mới cần telegraph trước khi đòi phản ứng.
- Map art không che click target, enemy hoặc projectile.
- Cấu hình level và bố cục scene đã căn được coi là nguồn chuẩn; thay đổi phải giữ vị trí/kích thước đã duyệt.

### 7.4. Tiến trình giới thiệu cơ chế mới

Level đầu giới thiệu đặt tháp và wave; các màn sau mở rộng nhiều tuyến, loại enemy, boss và terrain. Thứ tự chính xác cần so với Level01–14 runtime và nội dung hướng dẫn hiện có.

### 7.5. Tiến trình tăng độ khó

Tăng dần số tuyến/áp lực, composition, tốc độ/HP, khoảng cách spawn và yêu cầu phân bổ tower. Cân bằng phải được xác nhận bằng natural playtest; fixture dùng để kiểm tra cơ chế, không thay thế cảm nhận độ khó.

### 7.6. Bảng tiến trình màn chơi (Beat Chart)

| Level | Bối cảnh | Beat/cơ chế được ghi nhận | Trạng thái |
|---|---|---|---|
| 01 | Tàn Tích Cổ Ngữ | Mở đầu, học tuyến/điểm xây | Scene có; cần regression mới |
| 02 | Rừng Nấm Pha Lê | Hai tuyến và boss Pha Lê theo GDD | GDD phục dựng một phần |
| 03 | Hẻm Núi Tử Ảnh | Hai cửa nhập tuyến, giữ đường trinh sát | Có GDD/implementation notes |
| 04 | Tàn Tích Cổ Ngữ | Trở lại khu vực, kết chương đầu | Có scene/test lịch sử |
| 05 | Làng Giới Tuyến | Hai tuyến nhập; hộ tống người đưa tin | Fixture/natural test records |
| 06 | Sa Mạc Xương Trắng | Tuyến dài quanh ốc đảo | Fixture/natural test records |
| 07 | Đèo Tuyết | Tuyến/đội hình theo GDD màn | Có natural test records |
| 08 | Đầm Lầy Độc | Route tách A/B rồi nhập | Có natural test records |
| 09 | Lòng Núi Lửa | Hai tuyến; chặng kết thúc hiện tại | Có fixture/natural test records |
| 10–14 | Các vùng mở rộng | Có GDD riêng mỗi level | Cần kiểm tra playable/build scope |

### 7.7. Thiết kế bản đồ (Map Design)

Mỗi map spec cần nền, kích thước/camera, cửa spawn, đường, build footprint, vùng cấm, base, sorting layers, route IDs và ảnh kiểm chứng. Không tự suy ra world scale từ screenshot.

### 7.8. Thiết kế đường đi của kẻ địch

Đường đi được cấu hình bằng route/spline và có thể có nhánh/điểm nhập. Mỗi route cần đánh dấu thứ tự node, lựa chọn nhánh, cổng đến, loại enemy được phép và các edge case khi chết/đổi tuyến.

### 7.9. Thiết kế vị trí phòng thủ

BuildPoint là vị trí chiến thuật định sẵn. Mỗi điểm cần ghi tower types allowed, coverage, khoảng cách tới route, layer/footprint và khả năng cản artwork. Test placement trong Editor phải giữ nguyên tọa độ đã căn.

### 7.10. Thiết kế các đợt tấn công (Wave Design)

Wave chart cần: wave ID, spawn door/route, enemy type/count, delay/interval, quota, warning, early call, boss trigger, expected pressure, rewards và expected clear time. Bảng nguồn nằm trong GDD/test records theo level.

### 7.11. Thiết kế chi tiết từng Level

Hồ sơ level chuẩn: pitch/goal, narrative beat, map diagram, routes, buildpoints, initial resources, tower availability, wave chart, enemy/boss, victory/defeat, star/reward, tutorial moment, screenshot và test notes. Tài liệu riêng nằm tại `Docs/Map05-09/`, `Docs/Map10-14/` và GDD Level01–04.

### 7.12. Điều kiện mở khóa màn chơi

Campaign progress lưu cục bộ hiện tại; level kế mở sau điều kiện hoàn thành theo PlayerProgress/config. Cần xác minh lại yêu cầu difficulty, replay và reset save trước khi chốt bảng.

### 7.13. Định hướng mở rộng hệ thống Level

Hoàn thiện Level01–14 trước khi thêm chương mới; bổ sung biome, route topology, enemy counters và boss mechanic nhưng tái sử dụng các nhóm tower có thể hiểu được. Scope level 10–14 phải được nhóm quyết định.

**Đầu ra chương:** có Beat Chart cấp cao; cần gắn sơ đồ map/wave chart canonical và ảnh cho từng level.

## 8. HỆ THỐNG TIẾN TRÌNH (GAME PROGRESSION)

### 8.1. Tiến trình người chơi

Tiến trình gồm campaign unlock/stars, profile, shop inventory/currency thử, và Ranked Elo/history local. Chỉ campaign/profile data có triển khai cục bộ; cloud progression chưa xác nhận.

### 8.2. Hệ thống mở khóa

Level unlock theo điều kiện trong progression config. Skin/vật phẩm shop có trạng thái chưa sở hữu/đã sở hữu/đang trang bị hoặc số lượng. Nguồn tin cậy hiện local prototype.

### 8.3. Hệ thống đánh giá màn chơi

Kết quả PvE có thắng/thua và sao; điều kiện sao theo level data, không dùng một công thức chung khi chưa đối chiếu. Ranked có thắng/thua/hòa, HP còn lại và Elo local.

### 8.4. Hệ thống thành tích (Achievements)

Achievement system chưa được xác nhận là module hoàn chỉnh. Đề xuất: thành tựu chiến dịch, không mất HP base, hạ boss, dùng tower archetype, hoàn thành không bán tower; phần thưởng/anti-farming cần nhóm duyệt.

### 8.5. Hệ thống nhiệm vụ (Quest System)

UI nhiệm vụ ở CommandCamp hiện là thông báo/placeholder theo kiểm thử. Daily/weekly quest, progress tracking, claim và reset server time chưa được xác nhận.

### 8.6. Hệ thống phần thưởng

Thưởng có thể gồm sao, currency, unlock, shop items và Elo. Điều kiện thưởng phải hiển thị trước khi nhận; chưa có payment/leaderboard server authority.

### 8.7. Hệ thống lưu và tải dữ liệu (Save/Load)

Save cục bộ được dùng cho campaign/profile/shop/rank tùy module. Cloud sync qua Supabase là phần đang triển khai, cần xác minh schema, RLS, migration, conflict resolution, backup và sign-out. Không lưu password thô hoặc secret key trong client.

### 8.8. Hồ sơ người chơi (Player Profile)

Hồ sơ có avatar/icon game, tên, rank/Elo, thống kê, lịch sử và thông tin chiến dịch. Đổi tên có xác nhận và cooldown 30 ngày theo UI/logic cục bộ. UID/cloud status và cross-device restore cần backend thật.

**Đầu ra chương:** mô tả các progression local/prototype; cần chốt reward table, achievement/quest scope và cloud data contract.

## 9. THIẾT KẾ LUỒNG TRÒ CHƠI VÀ GIAO DIỆN (GAME FLOW & UI/UX)

### 9.1. Tổng quan luồng trò chơi

```text
MainMenu → (Authentication nếu chưa đăng nhập) → Play → CommandCamp
CommandCamp → Tấn công → ModeSelect
ModeSelect → Phó bản → Difficulty → CampaignMap → StageDetails → Level → Victory/Defeat
ModeSelect → Đấu hạng → RankedOverview → RankedLobby → RankedBattle → Result → Về sảnh
CommandCamp → Shop / Profile / News / Settings / Social
```

### 9.2. Sơ đồ luồng màn hình (Screen Flow)

- Back/Close trở về scene/context nguồn, trừ các flow explicitly chọn home/lobby.
- Nút `Tấn công` mở `ModeSelect`.
- Kết quả online chỉ có `Về sảnh`, không có `Trận mới`.
- Shop nhận tab mục tiêu từ Túi đồ/Tháp/Quái.
- Authentication: login/register/reset email-code-new password-confirm-login theo prototype; backend chưa xác minh.

### 9.3. Thiết kế các màn hình (Screen Design)

#### 9.3.1. Splash Screen

Chưa có splash phát hành được xác nhận. Nếu cần, hiển thị logo/loading và kiểm tra tài nguyên cấu hình trước MainMenu.

#### 9.3.2. Main Menu

Logo, Play, bảng tên/account, profile, social links và nút phụ. Khi guest, tên/account là entry authentication theo yêu cầu; khi signed-in, mở profile. Auth backend hiện prototype.

#### 9.3.3. Level Select

`CampaignMap` hiển thị các màn/mốc tiến trình; `CampaignStageDetails` hiển thị chi tiết màn và tab nội dung. `Levels` là danh sách/pagination phụ.

#### 9.3.4. Loading Screen

Màn loading riêng chưa xác nhận. Cần progress/status timeout/retry cho load scene và online connection nếu triển khai.

#### 9.3.5. Gameplay Screen

Hiển thị bản đồ, căn cứ, quái, tower/build points, tài nguyên, wave và thao tác combat. Thứ tự HUD cụ thể theo level scene, giữ layout đã căn.

#### 9.3.6. Pause Screen

Pause overlay có tiếp tục/restart/thoát theo scene. Khi pause, gameplay phải thực sự dừng theo luật thời gian, không để projectile/enemy tiếp tục ngoài ý muốn.

#### 9.3.7. Victory Screen

Hiện trạng thái thắng, sao/phần thưởng và hành động tiếp tục hoặc quay về. Ranked result cần hiển thị hai phía, thông số đã xác nhận và Elo nếu có authoritative data.

#### 9.3.8. Defeat Screen

Hiện trạng thái thua, nguyên nhân/summary phù hợp và chơi lại/quay về. Online result không cung cấp nút trận mới; chỉ về sảnh.

#### 9.3.9. Settings Screen

Music/SFX toggle, quality controls và close/sign out tùy trạng thái. Audit gần đây ghi cảnh báo rect cho nhãn `SOUND EFFECTS`, cần sửa/kiểm tra layout.

#### 9.3.10. Player Profile

Avatar/icon, tên, rank/Elo, stats, match history, campaign details; vùng vượt viewport cuộn. Đổi tên phải xác nhận và áp dụng cooldown.

#### 9.3.11. Credits Screen

Credits scene hoàn chỉnh chưa xác nhận. Credits phát hành phải ghi nhóm, vai trò, asset/license và third-party notices.

### 9.4. Thiết kế HUD

#### 9.4.1. Hiển thị máu căn cứ

HP hiện tại/tối đa, trạng thái cảnh báo và feedback damage; vị trí/skin theo scene.

#### 9.4.2. Hiển thị tài nguyên

Vàng/energy/capacity theo mode; giá phải nhìn thấy trước khi xác nhận mua.

#### 9.4.3. Hiển thị Wave

Wave hiện tại/tổng, trạng thái spawn, cảnh báo cửa/tuyến và nút gọi sớm nếu hỗ trợ.

#### 9.4.4. Giao diện lựa chọn công trình

Hiện tower khả dụng, cost, role và trạng thái không đủ tài nguyên/điểm không hợp lệ.

#### 9.4.5. Giao diện thông tin công trình

Hiện tên, level, stats hữu ích, range/target và hành động khả dụng; tránh che battlefield quan trọng.

#### 9.4.6. Giao diện nâng cấp và bán công trình

Hiện cost/refund và kết quả dự kiến; xác nhận đúng một lần, không trừ tiền lặp.

#### 9.4.7. Hệ thống thông báo

Phân biệt status, warning, success/error, đủ thời gian đọc; không báo giao dịch/network/auth success khi chưa được backend xác nhận.

### 9.5. Quy tắc tương tác giao diện

- Phân cấp thông tin: tiêu đề → mục tiêu/trạng thái → số liệu → mô tả → hành động.
- Mọi nút hiển thị phải có hit area, phản hồi và disabled reason rõ.
- Không để chữ, icon, price và ornament đè nhau; phần vượt viewport phải cuộn.
- Scene Game View phải giữ vị trí/scale đã căn trong Editor.
- Panel đang active phải nằm trên panel khác; close/outside click phải hoạt động.
- Dùng asset game hiện có trước; asset mới phải đúng style và có nguồn/license được ghi.

### 9.6. Wireframe các màn hình

Wireframe nằm trong Unity scenes/prototypes và ảnh kiểm thử; một bộ wireframe chuẩn duyệt cho từng screen chưa được gom trong GDD. Bổ sung ảnh `MainMenu`, `CommandCamp`, `Shop`, `Profile`, `ModeSelect`, `Level Select`, `Gameplay`, `Pause`, `Victory`, `Defeat`, `Ranked Lobby`, `Ranked Result` cùng annotation click target.

**Đầu ra chương:** screen flow và hierarchy đã có; cần ảnh wireframe/annotated interaction map để khóa UI.

## 10. THIẾT KẾ HÌNH ẢNH (ART DIRECTION)

### 10.1. Phong cách đồ họa (Art Style)

2D hand-painted/cartoon fantasy, silhouette rõ, outline đậm, khối màu ấm và texture nhẹ. Main menu/camp dùng phong cách rừng và doanh trại; UI shop/profile dùng gỗ, sắt và giấy parchment.

### 10.2. Định hướng màu sắc (Color Palette)

Palette theo asset thực tế: xanh lá/rừng và đất ấm cho gameplay; gỗ nâu và sắt xám cho khung UI; cam/vàng cho hành động chính; xanh/đỏ/tím cho currency/rarity theo hệ thống. Bảng mã màu chuẩn: **Cần trích từ palette/asset project**.

### 10.3. Thiết kế môi trường

Environment gồm nền từng map, cây/đá/vật cản, doanh trại modular, đường quái và props. Cần tách decoration khỏi collision/build space và duy trì sorting đúng.

### 10.4. Thiết kế công trình

Các tower type phải đọc được qua silhouette, đầu vũ khí, banner và hiệu ứng. Nâng cấp/skin cần giữ gameplay readability; projectile đi theo skin tower.

### 10.5. Thiết kế nhân vật và kẻ địch

Enemy sprite/animation cần thể hiện loại, hướng di chuyển, trạng thái trúng/đang chết và kích thước hitbox. Avatar/profile sử dụng icon game có sẵn hoặc asset được tạo theo cùng style.

### 10.6. Thiết kế Boss

Boss cần silhouette nổi bật, telegraph dễ nhận biết, animation/impact/VFX riêng và không làm mất khả năng đọc tuyến.

### 10.7. Phong cách giao diện

Giao diện 2D hoạt hình theo asset game: gỗ, sắt, da/vải, parchment; hierarchy rõ; không dùng panel/ornament giả chỉ để phủ lỗi layout. Dùng font thống nhất theo `Docs/TYPOGRAPHY.md`.

### 10.8. Hệ thống Animation

Danh mục animation cần có theo entity: idle, move, attack, hit, death, spawn/telegraph; UI có hover/pressed/selected/disabled. Clip cụ thể cần rà Animator Controller.

### 10.9. Hiệu ứng hình ảnh (VFX)

VFX cho bắn/trúng, splash, phép/status, boss cue, base damage, thắng/thua và feedback UI. Cần đảm bảo tương phản với nền map và không che enemy.

### 10.10. Quy chuẩn tài nguyên đồ họa

Ghi source/owner/license, resolution, PPU, pivot, alpha, naming, atlas, compression, sorting layer và phiên bản chỉnh sửa. Không thay asset game bằng hình AI không cùng style; nếu thiếu thì tạo theo reference/style sheet được duyệt.

**Đầu ra chương:** art direction mô tả theo asset đang dùng; cần style sheet và asset register có license.

## 11. THIẾT KẾ ÂM THANH (SOUND DESIGN)

### 11.1. Định hướng âm thanh

Âm thanh phản hồi hành động và tăng nguy cơ theo wave/boss; ưu tiên phân biệt sự kiện mà không gây mệt khi lặp.

### 11.2. Nhạc nền (Background Music)

Menu, camp, campaign biome và ranked có thể dùng theme riêng nếu asset hiện có. Danh sách clip, loop points và license: cần kiểm kê Audio project.

### 11.3. Âm thanh chiến đấu

Callout wave, projectile launch/impact, damage base, boss cue, victory/defeat; mapping event-clip cần audit.

### 11.4. Âm thanh công trình

Build, upgrade, sell và attack theo tower archetype. Không lặp quá dày; volume cân theo loại.

### 11.5. Âm thanh kẻ địch và Boss

Spawn, move/ambient khi cần, attack/skill, hit, death và boss phase cues. Bảo đảm âm thanh quan trọng không bị nhạc nền lấn.

### 11.6. Âm thanh giao diện

Hover/select/confirm/cancel/error/back và thông báo. Settings hiện có Music/Sound controls; hành vi/mapping cần kiểm tra.

### 11.7. Âm thanh môi trường

Ambience riêng cho rừng, sa mạc, tuyết, đầm lầy, núi lửa và doanh trại nếu thư viện có.

### 11.8. Danh mục tài nguyên âm thanh

Tạo bảng AudioId, file, event, scene, loop, volume, mixer group, source/license, localization và trạng thái tích hợp. Hiện chưa có danh mục master đã kiểm tra hết.

**Đầu ra chương:** sound event list định nghĩa; clip list cần kiểm kê project và license.

## 12. THIẾT KẾ TÍNH NĂNG TRỰC TUYẾN (ONLINE FEATURES)

> Nhóm này chỉ mô tả phần đã quyết định/đang tích hợp. Mọi mục chưa được xác nhận cần được duyệt scope; prototype UI không có nghĩa service đã chạy.

### 12.1. Hệ thống tài khoản người chơi

UI login/register/forgot-password có flow email, xác minh mã, đặt mật khẩu mới và quay về login. Supabase Auth/DB đang được tích hợp; production email/session/security, RLS, reset và sign-out cần nghiệm thu. Không lưu mật khẩu thô hoặc client secret.

### 12.2. Đồng bộ dữ liệu người chơi

Supabase/PostgreSQL là backend được chọn; cần chốt schema, RLS, policies, migration và sync strategy. Player profile, progress, inventory và rank phải dùng owner ID; giải quyết conflict/offline merge chưa chốt.

### 12.3. Bảng xếp hạng (Leaderboard)

UI/rank data hiện có phần local/prototype. Server-authoritative rating, season, pagination, tie-break, reset, moderation và anti-cheat chưa xác nhận.

### 12.4. Hệ thống Multiplayer

Photon Fusion 2 được import/cấu hình cho Ranked 1v1. `RankedSession` mô phỏng luật host-authoritative và sử dụng Fusion transport; chưa có bằng chứng test thành công giữa hai client độc lập. 5v5 không thuộc scope đã xác nhận.

### 12.5. Hệ thống tạo và tham gia phòng

UI có matchmaking, tạo phòng riêng/mã và join theo ID. Cần kiểm tra hai client: room creation, join, ready/accept, timeout, cancel, privacy, duplicate name, version compatibility và cleanup.

### 12.6. Hệ thống thông báo

Thông báo dự kiến gồm mời bạn, chấp nhận trận, mất kết nối, kết quả và lỗi dịch vụ. Push notification/email chưa xác định; UI placeholder không phải dịch vụ live.

### 12.7. Hệ thống mua vật phẩm (In-App Purchase)

Shop hiện local/demo currency, không có thanh toán thật. Nếu đưa IAP vào scope: dùng store receipt validation/server fulfillment, transaction history, refund/restore và chống cấp trùng; backend không tin giá/receipt do client tự khai.

### 12.8. Quy tắc xử lý mất kết nối

UI cần trạng thái reconnecting, retry, cancel, timeout, host loss, room expired và kết quả chưa xác nhận. Ranked forfeit/disconnect grace time và authoritative result chưa được chốt.

**Đầu ra chương:** online feature map và dependencies đã định hướng; cần nghiệm thu Supabase/Photon trên môi trường test, hai client và không chứa secrets trong client.

## 13. YÊU CẦU KỸ THUẬT (TECHNICAL REQUIREMENTS)

### 13.1. Công cụ phát triển

Unity 6.3 LTS, Git, Photon Fusion 2; Supabase/PostgreSQL là backend đã chọn để tích hợp. Phiên bản package và build target phải được khóa trong release checklist.

### 13.2. Ngôn ngữ lập trình và thư viện

C#; Unity UI/2D packages; Photon Fusion 2 cho multiplayer; Supabase Auth/Data API client theo module hiện có. Cần lập package/license inventory từ `Packages/manifest.json` và lock file.

### 13.3. Tổng quan kiến trúc hệ thống

Client Unity chứa gameplay, UI, local save và transport/session integration. Supabase chịu identity/persistence khi hoàn thiện; Photon Fusion chịu realtime session transport. Kinh tế/rank/ownership online cần trusted authority, không giao quyền quyết định cho client production.

### 13.4. Các Module chính

MainMenu/Auth, CommandCamp/Social, Profile/Progress, Shop/Inventory, Campaign/Level runtime, Tower/Enemy/Wave combat, Ranked rules/session, Settings/Audio, Data/Backend integration.

### 13.5. Hệ thống quản lý tài nguyên

Dùng asset database/Resources/Addressable theo cấu trúc hiện có; quản lý Sprite/Prefab/Audio, reference null, memory và unload khi đổi scene. Chiến lược Addressables cuối cùng: cần xác minh.

### 13.6. Hệ thống quản lý dữ liệu

Tách static content (ScriptableObject/config) khỏi player state (save/backend). Có schema version, migration, validation, retry và reset/test isolation. Secrets chỉ nằm phía server/secret store.

### 13.7. Hệ thống kết nối Server-side

Supabase API/Auth cho account/profile persistence; Photon Cloud Fusion cho multiplayer session. Cần timeout, error mapping, retry/backoff, idempotency, request validation, RLS và logging có lọc PII.

### 13.8. Yêu cầu phần cứng

Minimum/recommended PC, OS, CPU/GPU/RAM, display và network chưa được xác lập bằng profiling; cần chốt theo platform cuối và benchmark build.

### 13.9. Yêu cầu hiệu năng

Đặt mục tiêu frame rate, load time, memory, concurrent entities và latency theo device baseline. Chưa ghi số cam kết khi chưa benchmark bản build đại diện.

### 13.10. Giới hạn kỹ thuật

Các scene/UI và nhiều tiến trình vẫn phụ thuộc local state; Unity build/editor hiện cần kiểm tra null references/layout. Online phụ thuộc internet, Photon App ID/config, Supabase project/network policy. Không xác nhận scalability, uptime hoặc security audit từ prototype.

**Đầu ra chương:** tổng quan toolchain/module; thông số phần cứng và SLO còn cần benchmark/chốt.

## 14. TÀI NGUYÊN VÀ BẢN QUYỀN (ASSET & LICENSING)

### 14.1. Danh mục tài nguyên sử dụng

Sprite/background, tower/enemy/boss, projectile/VFX, UI frames/buttons/icons, audio, font, scene/prefab và third-party packages. Danh mục master cần tạo từ project files.

### 14.2. Nguồn gốc tài nguyên

Mỗi asset phải ghi nguồn: tự vẽ/được tạo cho game, store package, open-source hoặc tài liệu tham khảo. Không suy ra license từ việc asset đã nằm trong repo.

### 14.3. Giấy phép sử dụng

Chưa kiểm kê đầy đủ. Cần lưu license, receipt, attribution requirement, redistribution constraints và phạm vi thương mại của từng nguồn.

### 14.4. Tài nguyên do nhóm tự phát triển

Ghi rõ creator, ngày, file path, công cụ và phiên bản source cho map, UI art, tower/enemy/boss art, icon/avatar và âm thanh do nhóm tạo.

### 14.5. Tài nguyên từ bên thứ ba

Liệt kê package/font/audio/art, author/vendor, license URL hoặc file license, version, attribution và thay đổi nhóm đã thực hiện.

### 14.6. Phạm vi đóng góp của nhóm

Nhóm phát triển gameplay, level data, UI integration, balancing và asset tùy theo phân công thực tế. Bảng tên thành viên/vai trò/ngày đóng góp cần nhóm xác nhận; không tự ghi cá nhân.

### 14.7. Credits

Credits screen/build cần tổng hợp nhóm, cảm ơn, third-party assets, packages, fonts, audio, SDK và giấy phép yêu cầu. Chưa xác nhận đã có màn credits phát hành.

**Đầu ra chương:** khung Asset Register; cần hoàn thành kiểm kê license trước khi phát hành hoặc nộp thương mại.

## 15. PHẠM VI VÀ KẾ HOẠCH PHÁT TRIỂN (PRODUCTION SCOPE)

### 15.1. Phạm vi phiên bản cơ bản (MVP)

Đề xuất MVP: MainMenu → Campaign → các level được duyệt → thắng/thua/replay; tower build/upgrade/sell; save local; settings cơ bản; credits/attribution. Ranked 1v1 chỉ đưa vào MVP nếu hai client, reconnect/result và data policy qua nghiệm thu. Scope cuối cần nhóm/giảng viên chốt.

### 15.2. Phạm vi phiên bản hoàn thiện

Campaign có nội dung và balance được regression; UI nhất quán; hồ sơ/progression; backend auth/save nếu được duyệt; Ranked 1v1 ổn định với kết quả server-authoritative; tài liệu/credits/license đầy đủ.

### 15.3. Các tính năng mở rộng

5v5, guild/friends/chat live, leaderboard/season, achievements/quests, IAP, mobile, spectator, replay, thêm chapter/level. Chỉ bắt đầu sau khi scope/architecture được duyệt.

### 15.4. Danh sách chức năng

| Nhóm | Chức năng | Mức hiện tại |
|---|---|---|
| Menu | MainMenu, Settings, Help, News, About | Scene hiện có; audit từng nút chưa hoàn tất tuyệt đối |
| Campaign | Map, difficulty, level, tower combat, result | Có; độ phủ kiểm thử khác theo level |
| Profile | Avatar, name, stats, history | UI/local; cloud identity cần verify |
| Shop | Enemy/tower skins, items, buy/equip/use/topup demo | Prototype/local; không IAP thật |
| Social | Friends/chat/world/direct | UI mẫu/local; một blocker close chat cần sửa |
| Ranked | Overview/lobby/private room/match | Fusion đã tích hợp, hai-client runtime chưa xác nhận |
| Account/DB | Email auth, profile sync | Đang tích hợp Supabase; cần test end-to-end và bảo mật |

### 15.5. Phân công công việc

Chưa có phân công thành viên được xác nhận trong nguồn GDD này. Điền owner, reviewer và deliverable theo phân công nhóm; không suy ra từ commit author.

### 15.6. Các mốc phát triển (Milestones)

| Mốc đề xuất | Đầu ra/tiêu chí qua |
|---|---|
| M1 — Chốt GDD | Tên game, scope, luật và TBD được duyệt |
| M2 — Content/Balance | Tower/enemy/wave tables và level charts đối chiếu runtime |
| M3 — Campaign QA | Từng level/difficulty có natural run, result capture và regression |
| M4 — Online QA | Hai client: auth/session, matchmaking/private room, ready, match, disconnect, result |
| M5 — Content/IP | Asset register, license/credits, UI/audio lists hoàn chỉnh |
| M6 — Release candidate | Build target, performance/security checklist, smoke/regression pass |

Ngày, owner và dependency cho từng mốc: **Cần nhóm lập lịch**.

### 15.7. Định hướng phát triển sản phẩm

Ưu tiên đóng các luồng campaign và UI đã có, sửa blocker, thống nhất thương hiệu và GDD; xác minh Supabase/Photon bằng môi trường test; sau đó quyết định 1v1 release scope, mở rộng 5v5 hoặc economy monetization. Không công bố backend, matchmaking hay thanh toán là hoàn tất trước khi có bằng chứng QA.

## PHỤ LỤC A. TÀI LIỆU NGUỒN

- GDD tổng thể trước đó: `Docs/GDD_Tower_Defense.docx`, `Docs/GDD_Tower_Defense.txt`.
- GDD Level01–04: `Docs/Level01.md`, `Docs/GDD_Level_03_04_Cot_Truyen_Chien_Dich.docx` và các GDD riêng.
- GDD Level05–09: `Docs/Map05-09/`, `Docs/LEVEL05_09_IMPLEMENTATION.md`.
- GDD Level10–14: `Docs/Map10-14/`.
- Ranked: `Assets/_GAME/Scripts/Ranked/RankedRules.cs`, `RankedField.cs`, `RankedSession.cs`.
- UI/economy/social: `Docs/SHOP_UNITY.md`, `Docs/CAMP_SOCIAL_UI.md`, `Docs/TYPOGRAPHY.md`.
- Online/database: `Docs/DB_IMPLEMENTATION_PLAN.md`, `Docs/SUPABASE_SETUP.md`, `PROJECT_CONTEXT.md`.

## PHỤ LỤC B. QUY TẮC CẬP NHẬT

Khi đổi luật, economy, tiến trình, win/lose, level data hoặc online contract, cập nhật master GDD và GDD level liên quan cùng thay đổi. Số liệu đưa vào tài liệu phải đối chiếu source/data hiện tại; nội dung chưa duyệt giữ nhãn **Định hướng** hoặc **Cần nhóm chốt**.
