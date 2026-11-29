# DATN Tower Defense — ngữ cảnh dự án và hướng dẫn làm level tiếp theo

Cập nhật: 29/11/2026. Đọc file này trước khi tiếp tục dự án; đối chiếu scene/code vì người dùng có thể đã chỉnh thêm. Đây là tài liệu lưu trong repo, không phải cam kết bộ nhớ tự động giữa các cuộc trò chuyện.

## Môi trường và nguyên tắc làm việc

- Unity 6000.3.11f1; dự án Unity 2D. Repo: https://github.com/nduc8868x-tech/DATN-TOWER-DEFENSE.
- Máy hiện tại: `D:/DATN/DATN-TOWER-DEFENSE`. Không hardcode đường dẫn máy này vào runtime.
- Tại thời điểm ghi: nhánh `integration/level01-basic-loop`. Luôn kiểm tra nhánh/status trước khi làm; không tự đổi nhánh, reset hoặc ghi đè thay đổi chưa commit của người dùng.
- Giữ camera, map, spline, BuildPoint/BuildAnchor, vị trí và kích thước prefab đã được người dùng căn. Chỉ sửa khi tác vụ yêu cầu.
- Chỉ commit/push khi người dùng yêu cầu. Chạy kiểm tra phù hợp và nói rõ phần chưa kiểm chứng.
- Có Unity MCP HTTP tại `http://127.0.0.1:8080/mcp` khi Editor/server đang mở. Kiểm tra trạng thái, compile và Console trước/sau thao tác; nếu mất kết nối, không khẳng định đã chạy Play Mode.
- Bộ Craftpix gốc ngoài Assets là tài liệu/nguồn làm việc trên máy (~1,9 GB), không thuộc phần runtime phải clone. Asset cần thiết đã import vào `Assets/_GAME/Art`; giữ file `.meta` và GUID khi đổi tên/di chuyển asset.

## Bản đồ thư mục

| Nơi | Vai trò |
|---|---|
| `Assets/_GAME/Scenes` | Scene UI và gameplay |
| `Assets/_GAME/Scripts/Core` | GameSession, FlowBootstrapper, LevelRules |
| `Assets/_GAME/Scripts/Building` | BuildPoint, BuildManager, giao dịch xây/nâng/bán |
| `Assets/_GAME/Scripts/Towers` | Tower, TowerData, Factory/Handle, bệ đá và lính |
| `Assets/_GAME/Scripts/Projectiles` | Projectile thường, đá, phép |
| `Assets/_GAME/Scripts/Enemies` | Enemy, health, movement, spawn, melee |
| `Assets/_GAME/Scripts/Waves` | WaveData, lịch spawn, route và countdown |
| `Assets/_GAME/Scripts/UI` | HUD, cảnh báo wave, menu, lưu hồ sơ |
| `Assets/_GAME/Data/Levels/BG2` | Toàn bộ cấu hình riêng Level02 |
| `Assets/_GAME/Prefabs/BG2` | Prefab gameplay riêng Level02 |
| `Assets/_GAME/Prefabs/Towers` | Bộ prefab tháp gốc; sửa bộ này không tự cập nhật bản sao BG2 |
| `Assets/_GAME/Editor` | Công cụ thiết lập; không chạy cấu hình lại scene chỉ để sửa một tham chiếu |
| `Docs` | Tài liệu chi tiết và báo cáo kiểm thử |

Scene build hiện có: MainMenu, Levels, Difficulty, Settings, Help, Registration, Level01, SampleScene, Level02. `New Scene.unity` là scene người dùng đã tạo, không tự xóa. Không có Shop/Achievement và không có scene Upgrade thường trực theo yêu cầu người dùng. Nâng cấp tháp trong trận vẫn có.

Hồ sơ Registration lưu cục bộ, không phải tài khoản máy chủ. `PlayerProgress` dùng PlayerPrefs key `DATN.PlayerProgress.v1`; giữ hồ sơ và best stars của người dùng khi test. Difficulty được chốt khi restart: Easy HP ×0,8; Normal ×1; Hard ×1,3.

## Luồng gameplay dùng chung

- `FlowBootstrapper` nối Economy, GameSession, SpawnService, TowerFactory, CombatResolver và WaveManager; khởi tạo/restart một session mới.
- `GameSession` giữ trạng thái Preparing/Running/Paused/Victory/Defeat, mạng, wave và SelectedSpeed. HUD chỉ gọi API và hiển thị.
- Speed 1× ↔ 2× qua timeScale; pause = 0, resume khôi phục tốc độ đã chọn; restart = 1×. Victory/Defeat khóa Speed. Dùng deltaTime/gameplay time cho quái, cooldown, spawn, đạn, bệ đá, hiệu ứng; không nhân đôi thêm damage/speed/cooldown trong dữ liệu.
- SpawnInfo chốt bounty và leak damage khi spawn. CombatResolver xử lý hit và cleanup; GameSession chống xử lý trùng kết quả quái. Không cộng vàng/damage thêm bằng callback VFX.
- Tháp được xây ở BuildAnchor. BuildManager quản lý mua/nâng/bán và gold reservation; Tower/TowerHandle không tự trừ vàng.
- Wave tự chạy sau countdown; bấm icon đầu lâu gọi wave kế tiếp sớm trong thời gian chuẩn bị. Icon chỉ hiện cho route có quái trong wave sắp tới, rồi ẩn khi wave bắt đầu.
- Sao hiện dùng toàn dự án: 20 mạng trở lên = 3; 16–19 = 2; 1–15 = 1; 0 = không sao/Defeat. Mốc người dùng muốn cho màn bắt đầu 20 mạng là giữ trọn 20 mới đạt 3 sao. Không tự thay ngưỡng theo tỷ lệ cho level mới. Best stars cũ không bị hạ.

## Level02 / BG2 hiện tại

- Scene `Level02.unity`, nền Rừng Nấm Pha Lê, hai đường `Spline A`/`Spline B` do người dùng căn.
- Bốn điểm `BuildPoint_01`..`04`, ID `P1`..`P4`. Mở tất cả ô, loại tháp và nâng cấp từ W1: `LevelRules_BG2.useWaveUnlocks=false`. Giá tiền vẫn giới hạn xây/nâng.
- 20 mạng, **120 vàng ban đầu**, đủ Cung Lv1 giá100, còn20. Không tự tăng lại 360/450 vàng. Không thưởng tiền dọn wave BG2.
- 10 wave, tổng150 quái gồm149 thường/nhanh/giáp và1 boss. W10 có24 quái thường chia A/B=12/12; boss đường B sau4 giây. Giữ lịch spawn/pattern đã cấu hình.
- Bounty W1 Normal30; W2 Normal/Runner12; W3 Normal/Runner8; W4+ Normal4, Runner3, Armored10, Boss20. `EnemyData.openingWaveBounties` index0=W1, sau mảng dùng bounty mặc định; bounty được chốt khi spawn.
- Tổng tiền lý thuyết khi hạ hết:120+934=1054. Hai Cung + Phép + Lính đều Lv2 tốn920, dư134. Chi tiết từng wave và đội hình tham chiếu ở `Docs/LEVEL02_ECONOMY.md`.
- Giá xây/nâng: Cung100/100; Đá140/140; Phép90/90; Lính160/180. Không đổi giá, sát thương hoặc wave để sửa lỗi hiển thị.
- Boss dùng tạm Monster04 phóng lớn, nhuộm tím; lọt đường là Defeat. Lính dùng animation Monster04 nhuộm xanh, không mang Enemy component. Cần asset boss/lính chính thức sau này.
- Lính Lv1/Lv2:2/3 quân, HP90/130, damage8/12, nhịp1,1/1 giây, hồi sinh12/9 giây. RallyAnchor trên BuildPoint được ưu tiên; thiếu thì chọn điểm spline gần nhất. Không tự di chuyển RallyAnchor.
- Phép BG2 hiện giữ cơ chế một mục tiêu + làm chậm: damage6/10; cooldown1/0,9; chậm30%/1,5s và40%/1,8s. Ngoại hình đạn đã sửa thành sét `Lightning/23.png` và `24.png`; chưa chuyển BG2 thành tháp sét lan theo note tham khảo. Không nhầm hình ảnh sét với cơ chế chain damage.

## Prefab tháp Lv1/Lv2 và vị trí đạn

Trong `Assets/_GAME/Prefabs/BG2` có tám prefab:

- `Tower_BG2_arrow_Lv1`, `Tower_BG2_arrow_Lv2`.
- `Tower_BG2_rock_Lv1`, `Tower_BG2_rock_Lv2`.
- `Tower_BG2_magic_Lv1`, `Tower_BG2_magic_Lv2`.
- `Tower_BG2_barracks_Lv1`, `Tower_BG2_barracks_Lv2`.

Mỗi TowerData BG2 có `Level Prefabs`: index0=Lv1, index1=Lv2. Prefab gốc trong TowerData vẫn trỏ Lv1 để tương thích. Dữ liệu cũ không có mảng này dùng luồng cũ. Giá/damage/range/cooldown/projectile được giữ trong Levels; ngoại hình, scale, bộ phận, Muzzle chỉnh trong prefab từng cấp. Body Sprite cũ vẫn cần giữ hợp lệ cho validation, nhưng không ghi đè sprite của prefab đã có Level Prefab.

Nâng cấp dùng TowerHandle ổn định, thay instance theo prefab cấp mới, giữ vị trí dựng, tỷ lệ cooldown, shot count/trạng thái hoạt động. Chuyển windup/shot snapshot đá đang chờ và đội lính; giữ HP theo tỷ lệ, rally và hồi sinh. Đạn đã phóng giữ snapshot cũ. Tháp đá phải có thân/cột đứng yên, bệ và loaded stone riêng, Muzzle con của bệ; không làm cả thân nhún để giả lập.

Đổi chỗ phát sét: chỉnh Muzzle trong prefab tháp tương ứng. Đổi đuôi/tâm hình sét: chỉnh `LightningVisual` trong prefab `Projectile_BG2_Magic_Lv1/Lv2`. Projectile.Initialize hiện quay về mục tiêu trước Update đầu tiên để tránh chớp nằm ngang. Giữ rotation/offset do người dùng đã căn.

## Cảnh báo wave: trạng thái mới nhất và lỗi từng gặp

- Level02 có **hai cụm UI thật dưới LevelHUD**: `IncomingWaveWarning_Left` → Spline A; `IncomingWaveWarning_Right` → Spline B. Mỗi cụm gồm SkullPulse/Background/Skull, Arrow, CountdownRing.
- `LevelFeedback.routeWarningOffsets` gán route và warning theo tham chiếu, không theo thứ tự xuất hiện của wave. Đã gỡ hai world anchor `WaveWarning_Left/Right`, nhóm WaveWarningAnchors và script preview; không tạo lại cách đó trừ khi người dùng yêu cầu.
- `WaveEntryWarning.useScenePosition=true` giữ RectTransform của cụm UI; không tự đặt lại từ spline. Arrow vẫn hướng về điểm vào đường; ring phản ánh countdown. Level01 chưa cấu hình hai cụm dùng fallback tự chiếu điểm đầu spline.
- Canvas hiện là Screen Space Overlay, CanvasScaler Scale With Screen Size, reference1920×1080. UI không dùng chung tọa độ thế giới với map. Căn vị trí bằng RectTransform Pos X/Y của đối tượng cha, xem Game View và Ctrl+S ngoài Play. Chỉnh khi Play sẽ bị mất sau Stop. Không kéo UI theo tọa độ map rồi lưu các số hàng chục nghìn.
- Đã từng xảy ra hai cụm ở tọa độ27000–36000 nên vô hình; đã đưa lại trong Canvas và xác nhận hiện trên Game View. Không suy đoán mọi trường hợp mất icon đều do wave đang chạy: kiểm tra alpha, reference, active, bounds, vị trí và trạng thái countdown trước.
- Trước/sau Play gần nhất, root giữ tọa độ như nhau; nhìn Scene View cạnh bản đồ khác Game View là do hai hệ tọa độ. Nếu cần đổi cách căn UI, phải giữ yêu cầu dùng hai cụm thật, không đưa world anchors cũ trở lại.

## Quy trình thêm Level03 và các level sau

1. Đọc scene/data mới của người dùng trước; ghi nhận map, camera, spline, BuildAnchor và prefab đã căn. Sao lưu hoặc kiểm tra diff trước khi cấu hình.
2. Lưu scene đúng tên `Level03`, `Level04`... trong Scenes; không ghi đè Level01/02.
3. Tạo data riêng `Data/Levels/BG3` tương ứng: EnemyData/Catalog, TowerData/Catalog, LevelRules và WaveData. Có thể tái sử dụng prefab khi phù hợp; không sửa asset dùng chung chỉ để cân bằng một màn.
4. Nối Systems: GameSession/Economy/CombatResolver/EnemySpawnService/TowerFactory/FlowBootstrapper/WaveManager; gán đúng catalogs và starting lives/gold. Giá trị mặc định trong code không phải cấu hình của scene.
5. Nối routes trong WaveManager theo routeId ↔ SplineContainer; mỗi WaveGroup phải tham chiếu ID đã đăng ký. Giữ count, interval, delayBeforeGroup rõ ràng, không cộng delay hai lần. Không duplicate lịch spawn.
6. Đặt BuildPoint ID duy nhất, BuildAnchor/RallyAnchor đúng chỗ; gán rules/catalog cho BuildManager và HUD. Nếu tiếp tục không khóa ô/tháp thì đặt useWaveUnlocks=false; các mảng ID vẫn phải chứa đúng loại/điểm.
7. Gán LevelHUD input/builds/flow/waves và nút Speed hiện có. Với nhiều cửa vào, tạo cụm IncomingWaveWarning riêng, gán route+warning trong LevelFeedback và useScenePosition=true; giữ vòng đếm, nút gọi sớm và arrow refs.
8. Đăng ký scene trong Build Settings, cấu hình ô tương ứng trong scene Levels/component LevelsMenu (`sceneName`); kiểm tra GuiNavigation → Difficulty → đúng scene. GameGuiCoordinator kiểm tra scene kế tiếp có trong build để bật Next Level. PlayerProgress mở màn sau khi màn trước có sao.
9. Cân bằng ngân sách từ startingGold + tổng bounty + clear reward; ghi thu/chi theo wave. Giữ vàng đầu đủ đội hình khởi đầu mong muốn, dựa vào kills để nâng tiếp. Kiểm chứng trận thật, không chỉ cộng số lý thuyết.
10. Kiểm tra compile/Console; dùng UI xây/nâng/bán, đủ các tuyến spawn, số lượng quái, victory/defeat, sao, boss leak, pause1×/2×/resume/restart, projectile/VFX/lính cleanup và chuyển menu. Với đá: nâng lúc windup/bán trước release không bắn trùng; với lính: giữ HP/rally/respawn. Phân biệt test fixture có cấp vàng với một lượt chơi cân bằng tự nhiên.
11. Cập nhật tài liệu này và tài liệu level với dữ liệu thực, tests đã chạy/chưa chạy, placeholder còn thiếu. Không ghi kết quả trận cũ như kiểm chứng cho code mới.

## Bằng chứng và giới hạn hiện tại

- Đã có lượt chơi tự nhiên Normal2× đủ10 wave:20 mạng,3 sao,còn134 vàng với vốn120, không cộng vàng/damage/HP. Lượt này **trước khi tách prefab từng cấp**; chưa chạy lại full10 wave sau các thay đổi prefab/UI mới.
- Sau tách prefab: kiểm tra mua/nâng4 loại bằng sự kiện click UI, giữ vị trí/cooldown; lính45/90→65/130 cùng instance/rally/respawn; nâng Đá trong windup thật phóng đúng1 đạn snapshot damage30; restart về120 và dọn tháp/đạn/lính.
- Hướng projectile đã kiểm tra ở ShotFired trước Update: sai lệch0°, lifetime chưa tick. Compile/Console không lỗi tại các lượt thử này.
- Hai cảnh báo UI đã thử di chuyển trái không ảnh hưởng phải, gọi wave sớm, và nhìn thấy trên Game View sau sửa tọa độ. Không phải kiểm thử chơi tay đầy đủ mọi tỷ lệ màn hình.
- Chưa có full regression mới cho Hard, toàn trận1×, tất cả aspect ratio và build Windows sau các sửa gần nhất. Không khẳng định mọi đội hình đều đạt3 sao.

Tài liệu liên quan: `Docs/LEVEL02_BG2.md`, `Docs/LEVEL02_ECONOMY.md`, `Docs/BG2_TOWER_PREFABS.md`, `Docs/TD_GUI_INTEGRATION.md`, `Docs/Contracts.md`. `Docs/LEVEL02_TESTS.md` là báo cáo lịch sử trước cân bằng vàng, không dùng các số cũ thay cấu hình mới nhất.
