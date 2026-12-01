# DATN Tower Defense — ngữ cảnh dự án và hướng dẫn làm level tiếp theo

Cập nhật: 01/12/2026. Đọc file này trước khi tiếp tục dự án; đối chiếu scene/code vì người dùng có thể đã chỉnh thêm. Đây là tài liệu lưu trong repo, không phải cam kết bộ nhớ tự động giữa các cuộc trò chuyện.

## Tổng quan hiện tại — bản lưu 01/12/2026

- Có bốn level gameplay, nối từ MainMenu → Levels → Difficulty. Lv2/Lv3/Lv4 dùng cấu hình và prefab BG2/BG3/BG4 riêng; không sửa prefab gốc rồi cho rằng mọi bản sao sẽ đổi theo.
- Lv3: quái thường MonsterCharacter_10, nhanh MonsterCharacter_08, giáp MonsterCharacter_07. Lv4: thường MonsterEnemy_04, nhanh MonsterEnemy_01, giáp MonsterEnemy_03. Boss và lính vẫn dùng asset tạm; xem tài liệu từng level.
- Các scene giao diện chính và HUD_Level01–04 đã có prefab trong Prefabs/UI/Screens; overlay chỉnh được trực quan. SettingsOverlay đồng bộ bố cục SettingsScreen, giữ hành vi quay lại Pause/gameplay.
- Menu xây bốn HUD dùng bố cục/icon người dùng chỉnh ở HUD_Level03. Giá màu vàng lấy từ catalog; thiếu vàng làm mờ cả icon con. Chọn loại tháp lần đầu hiện tick, mô tả, chỉ số và phạm vi; bấm tick lần nữa mới xây và trừ tiền một lần.
- Xác nhận đang chờ bị hủy khi đổi điểm, bỏ chọn, Pause, Restart, kết thúc trận hoặc tắt HUD. Không thay giá, combat, wave hay vị trí bản đồ trong thay đổi menu này.
- Đã compile và kiểm tra Play Mode UI bốn level; kiểm tra chuột thật ở Lv3 thấy tick, mô tả, giá và mua đúng một tháp. Đã sửa/lưu CanvasRenderer cho tick ở cả bốn prefab. Chưa có kiểm chứng toàn bộ wave hoặc Windows build sau thay đổi UI mới nhất.
- Các mục ghi “chưa commit/push” bên dưới là nhật ký tại thời điểm kiểm thử. Tác vụ lưu bản này được người dùng yêu cầu commit/push toàn bộ thay đổi hiện tại lên nhánh integration/level01-basic-loop; kết quả Git được báo sau thao tác.

Tài liệu mới cần đọc: Docs/BUILD_CONFIRMATION_UI.md, Docs/ALL_UI_PREFABS.md, Docs/LEVEL03_BG3.md, Docs/LEVEL04_BG4.md, Docs/LEVEL_PATH_MAGIC_BARRACKS_FIX.md.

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

Scene build hiện có: MainMenu, Levels, Difficulty, Settings, Help, Registration, Level01, SampleScene, Level02, Level03, Level04. `New Scene.unity` là scene người dùng đã tạo, không tự xóa. Không có Shop/Achievement và không có scene Upgrade thường trực theo yêu cầu người dùng. Nâng cấp tháp trong trận vẫn có.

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

Đạn Cung dùng quỹ đạo đạn đạo trong mặt phẳng XY: vận tốc ban đầu được giải từ thời gian bay, gia tốc trọng trường `9.81` và vồng cung tối thiểu `0.8` Unity unit; hướng sprite bám vector vận tốc tức thời. Pivot sprite đặt tại đầu nhọn bên phải. Điểm rơi dự đoán trên spline của quái, để tên đón đầu lúc nó đang chạy. Prefab đạn Cung dùng scale `0.5`. Đạn Phép vẫn tự hướng tới mục tiêu; đạn Đá giữ quỹ đạo riêng và điểm rơi cố định. Thay đổi này chưa được xác nhận bằng Play Mode.

Quái được `Enemy` thêm `EnemyVisualEffects` lúc runtime: bóng ellipse mờ nằm dưới chân và tồn tại tới hết animation/xóa xác; mỗi lần nhận damage có cụm giọt máu bắn ra. `WaveManager.BuildPacks` gom cùng loại quái trên cùng route thành pack tối đa5, các thành viên cách nhau0,12 giây và pack tiếp theo cách1,2 giây. Việc gom pack giữ nguyên tổng số, loại quái và phân tuyến trong WaveData. Chưa xác nhận bằng Play Mode.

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


## Level03 đã triển khai ngày 29/11/2026

Đọc `Docs/LEVEL03_BG3.md` và `Docs/LEVEL03_TESTS.md` trước khi sửa hoặc làm level tiếp. Scene `Level03.unity` đã có gameplay, BuildSettings và ô3 trong Levels. Không chạy Configure Level03 lại: công cụ chủ động chặn ghi đè scene đã có Systems.

- Lựa chọn cuối của người dùng là nền `game_background_3 (2)`: A vào mép phải phía trên, B vào mép phải phía dưới. Đã đổi lại sprite, giữ Transform nền/camera, chỉnh riêng9 knot nhánh B theo đường trên nền (2), giữ nguyên đoạn chung và bốn ô xây. Không tự đổi về nền thường theo GDD. Hai tuyến trùng đoạn về Exit phía trái.
- Bốn ôP1–P4; P3 có RallyAnchor. Cùng cơ chế Lv2:20 mạng,120 vàng, tất cả ô/tháp/nâng mở W1, không clear reward, Speed/pause/resume/restart/sao giữ nguyên.
- Data BG3 riêng; hiện dùng8 prefab tháp độc lập trong Assets/_GAME/Prefabs/BG3 (đã tách ngày30/11/2026). Boss có prefab BG3 tạm riêng dùng Monster04 nhuộm xám.
- Quái cuối đã cân theo Lv2: Normal60/1,15; Runner40/1,85; Armored200/0,70/giáp30%; boss950/0,58/giáp20%. Không áp số HP70/45/250/1250 ban đầu trong Word vào asset mà không playtest lại. Không thêm slow cap20% hay làm tròn giáp kiểu khác; vẫn theo combat Lv2.
- 10 wave,63N+39R+45G+1boss=148. W1 giãn4giây, bốn Normal trước Runner; các wave còn lại giữ quota và nhịp GDD. W10 boss ởB sau quái cuối4giây. Cảnh báo UI riêng: IncomingWaveWarning_A_Right/B_LowerRight.
- Bounty W1N30/R14; W2N8/R6; W3+N4/R3; G10/Boss40. Tổng1246 vàng tính cả vốn120; đội hình bốn loại max1000 còn246 lý thuyết. Đội hình đã thắng dùng2 Cung+Phép+Đá max860, còn386 thực tế.
- Đã chạy tự nhiên Normal2× đầy đủ10 wave,20 mạng/3 sao,210,5giây thực; spawn count đúng148, boss delay4,000732giây. UI events dùng để mua/nâng/gọi wave, không cấp vàng/HP/damage trong trận thử. Profile đã khôi phục.
- Đã kiểm tra Speed/Pause/Resume/Restart, khóa Speed khi Victory/Defeat, fixture boss lọt gây Defeat từ20 mạng, restart dọn tháp/đạn/lính. Chưa fullrun Hard/Easy/1×, chơi tay hoặc Windows build. Chưa có asset Golem/lính chính thức và cutscene riêng cho lời thoại kết thúc.
- Lần triển khai này chưa được người dùng yêu cầu commit/push; không tự commit thay đổi Lv3.

Lượt xác nhận cuối sau khi chọn nền `(2)`: Normal2× đủ10 wave,20 mạng/3 sao,còn386 vàng,220,68 giây thực; spawn148. Giữ sprite `(2)` và nhánh B phải dưới trong các lần làm tiếp, không dùng lại nhánh B mép dưới của bản nền thường.


## Level04 đã triển khai ngày 30/11/2026

Đọc Docs/LEVEL04_BG4.md và Docs/LEVEL04_TESTS.md. Scene Level04.unity đã nối BuildSettings và ô4 Levels; giữ các thay đổi Lv3 chưa commit. Không chạy lại Configure Level04 lên scene đã có Systems.

- Nền game_background_4.png; A vào trái thấp vòngP1, B từ phải vòngP2/P4. Chung5 knot cuối tại(948,721) đi xuống Exit. P1(718,647),P2(1366,529),P3(1027,881),P4(1467,220) theo ảnh1920×1080; P4 cóRallyAnchor trênB. Hai cụm cảnh báo UI riêng A_Left/B_Right; W1 chỉA, W2+ hai tuyến.
- Kế thừa Lv2/Lv3:20 mạng,120 vàng, mở hết4 ô/tháp/nâng từW1, không clear reward, tốc độ1×/2×/pause/resume/restart/sao. Data BG4 riêng,8 prefab tháp độc lập trong Assets/_GAME/Prefabs/BG4 (đã tách ngày30/11/2026), boss BG4 tạm riêng từMonster04.
- Stats Normal60/speed1,2; Runner40/1,9; Armored200/.72/giáp30%; boss1100/.56/giáp20%. Không dùng ngay bộ80/52/270/1400 trongGDD. Không thêm slow capboss20%, không đổi làm tròn giáp hoặc khóaSellLv1; combat giữLv2/Lv3.
- 10wave:68N+58R+42G+1boss=169. W1giãn4s,bốnNormal trướcRunner. W7cả5giápA; W10cả9giáp+bossB,7RunnerA. BossB xuất hiện sau quái cuối4s,khoảng36,2s từđầuW10.
- BountyW1N30/R14; W2N8/R6; W3+N4/R3; G10/Boss40. Tổng1281 gồm vốn120. Bộ4loại max1000 dư281 lý thuyết; đội hình đã thắng3Cung+Đá max880 dư401.
- Test tự nhiên Normal2×:10wave,20mạng/3sao,178,13giây thực; đủ169spawn. Đội hình P1Cung2W1,P2Cung2W2,P3Cung1W3/lên2W5,P4Đá1W6/lên2W8. UIevents, không tiền/HP/damagecheat; profileđãkhôi phục. PhépP3 cũng thắng19mạng, không phải mọiđộihình đều3sao.
- Đã thử Speed/Pause/Resume/Restart, SpeedkhóaVictory/Defeat,bosslọtDefeat,cleanup0tháp/đạn/lính,menuLevels→Difficulty→Level04. Chưa Hard/Easy/1×fullrun/Windowsbuild/chơitay toàntrận.
- GameGuiCoordinator cófield victoryEnding mặc định rỗng, giữUIcũ của Lv1–3. SceneLv4 gán lời kếtphongấn, hiện CAMPAIGN COMPLETE khi không có mànkế. Không cócutscene/voiceovermới.
- Chưa commit/push các thay đổi Lv4 trong tác vụ này.


## Prefab BG3/BG4 độc lập — 30/11/2026

Xem Docs/BG3_BG4_PREFABS.md. Mỗi thư mục Assets/_GAME/Prefabs/BG3 và BG4 có19 prefab:8 tháp (Cung/Đá/Phép/Lính × Lv1/Lv2),6 đạn,1 lính,4 quái (giữ boss riêng có sẵn). Tất cả là prefab thường, không variant; không còn phụ thuộc prefab sang BG khác. TowerData/EnemyData và tham chiếu lính đã nối đúng bản sao từng BG. Sprite/PNG/material/controller/script vẫn dùng chung.

LevelPrefabIsolation.cs cung cấp menu DATN/Integration/Make BG3 BG4 Prefabs Independent; Level03Setup/Level04Setup gọi Ensure sau khi tạo data. Bản sao đã có sẽ không bị ghi đè bằng nguồn BG2. Không chạy lại setup toàn scene chỉ để tách prefab.

Audit Unity: đủ16 tham chiếu tháp hai cấp, không missing script, giữ toàn bộ local transform (gồm Muzzle), giữ damage/cost/cooldown; không sửa bố cục scene. Play Mode: qua pointerClick UI event mua đủ4 loại rồi nâng Lv2 cả hai scene, đúng tên prefab BG, giữ vị trí sau nâng; lính sinh đúng prefab riêng. Fixture cấp vàng3000 chỉ để kiểm tra thao tác, không dùng làm bằng chứng cân bằng. Console0 error; hồ sơ và runInBackground đã khôi phục, trở lại Level03 Edit Mode. Chưa chạy lại10 wave sau lần tách prefab; các kết quả fullrun ở trên thuộc trước lần tách này. Không commit/push.


## Hai bộ quái mới — 30/11/2026

Xem Docs/MONSTER_PACKS.md. Thêm20 prefab độc lập: Enemies/MonsterCharacters/Enemy_MonsterCharacter_01–10 và Enemies/MonsterEnemies/Enemy_MonsterEnemy_01–10; EnemyData, clip và override controller riêng. Nhập1990 PNG, tái sử dụng combat/healthbar/cleanup và controller nền. MonsterCharacters thiếuIdle, quái08 thiếuJump (dùng frameWalk tĩnh); MonsterEnemies đủ7trạng thái. Data chỉ là mặc định60HP/1.2speed/8bounty, chưa gán vào wave hiện tại, không đổi cân bằng BG1–4. Công cụ Editor: MonsterPacksSetup.cs và MonsterPacksSmokeTest.cs. Không commit/push.

Kết quả kiểm tra20quái mới: Unity compile0lỗi; đủ20prefab/20data/140clip/20overridecontroller. PlayMode20/20Walk chuyểnframe,Pause(timeScale0)dừng,Die/ẩnbar đúng,20xác tựDestroy. Scene trống,khôngthayprofile/wave;đãtrởLevel03EditMode. Chưa thử đủ20trênspline/fullwave.

Sửa lỗi20prefabquái mới hiện ảnh mẫu giống nhau: hiện mỗi quái dùng AnimatorController thường riêng,Sprite gán sauController;đãxóa20overridecontroller cũ khôngdùng. Playtestbổsung xácnhận20/20prefab/runtime/mọi frameclip đúngfoldernguồn,Walk/Pause/Die/ẩnbar/dọnxácPASS. Testtrướcđó chỉ xácnhậnanimationchạy,chưa kiểmđúnghình. GiữGUIDprefab/data,scene/wave.


## Đổi quái Lv3/Lv4 theo lựa chọn người dùng

Lv3: normal=Enemy_MonsterCharacter_10 (lựa chọn cuối, thay07), runner=Enemy_MonsterCharacter_08, armored=Enemy_MonsterCharacter_07. Lv4: normal=Enemy_MonsterEnemy_04, runner=Enemy_MonsterEnemy_01, armored=Enemy_MonsterEnemy_03. Boss giữ nguyên.

Đã áp dụng vào prefab riêng BG3/BG4 được EnemyData của level tham chiếu. GUID prefab/EnemyData giữ nguyên. Controller riêng theo vai trò trong Assets/_GAME/Animations/Enemies/BG3 và BG4; clips/sprite dùng asset nguồn đã nhập. Giữ chiều cao world của quái và world transform thanh máu khi đổi kích thước canvas. Không đổi HP/speed/armor/bounty/leakDamage, wave, scene hay bố cục. LevelEnemyVisualSetup.cs cung cấp menu DATN/Integration/Apply Selected BG3 BG4 Enemy Visuals.

Đã kiểm tra qua Unity Editor: đủ6sprite và mọi frameclip đúng nguồn, EnemyHealth trỏ đúngEnemyData của level, dữ liệu EnemyData không đổi, compile thành công. Chưa chạy lại PlayMode/fullwave sau lần thay này. Không commit/push.


## Sửa xây Cung BG3/BG4 — 01/12/2026

Bốn prefab Cung Lv1/Lv2 bịTower.body=null,Factory từchối tạo. Đãgán rendererBody (BG3Lv2 tên11_0),giữtransform/Muzzle/kíchthước/data. Chi tiếtDocs/ARROW_BUILD_FIX.md. TestPlayMode qua pointerClickUI: cảP1–P4 ởLevel03vàLevel04 muaLv1 bằng120vàng đầu trận và nângLv2 (cấp100fixturechỉcho nâng) đềuPASS;4prefabcombatvalidationPASS;khônglỗicompile. Hồsơ/background đãkhôiphục,trởscene gốc;chưa fullwave. Khôngcommit/push.


## Audit tham chiếu Lv2–4 — 01/12/2026

XemDocs/LEVEL_REFERENCES_AUDIT.md. Chỉkiểmtra,chưasửa: Lv3WaveManager2routecontainer=null + LevelFeedback2route=null; Tower.body=null ởBG3barracksLv1/Lv2, BG4barracksLv1/magicLv1. Tổng8ôbắtbuộcthiếu,4prefabthápvalidationFAIL. Lv2khôngmấtthamchiếubắtbuộc,8cấptháppass;12data-mismatchLv2làthamchiếumẫucòntồntại,runtimeInitializeghiđèđúngcatalogBG2,khônggộpvàoMissing. Audit2288serializedobjects/1532dependency paths,khôngmissingScript/unresolvedGUID/danglinglocalfileID. ChưaPlayModefullwave. Khôngcommit/push.


## Đã sửa lỗi audit và thử Phép/Lính/đường đi — 01/12/2026

Theo yêu cầu sửa tiếp:đãkhôiphục8ômissing (4Body,2routeWaveManager,2routeLevelFeedbackLv3),gánBarracksCombat.bodyđồngbộ. Khôngđổiknot/tangent/transformscene.24/24tháppass,BG3/4audit0issue;12datamẫumismatchBG2giữnguyên. PlayModeLevel02/03/04 quaUI mua/nângPhépP1/LínhP2đềuPASS;spawn+movement4loại×2tuyếnPASS,Lính2/3đơnvịLv1/2,rallyP2khớpspline;MagicProjectilevàmục tiêu giảmHPPASS. Fixture1000vàng,spawnthủcôngvàcôlậpmụctiêu,khôngphảifullwave/cânbằng. Khôiphụcprofile/background,trởLevel04EditMode. Chi tiếtDocs/LEVEL_PATH_MAGIC_BARRACKS_FIX.md. Chưacănlạiđườngtheonền,chưafull10wave. Khôngcommit/push.


## Kiểm tra liên kết scene3/4 và giao diện — 01/12/2026

SceneLevel03/04 đãgắnBG3/BG4,BuildSettingsenabled,LevelsMenu slot3/4 đúng;khôngcầnđổilinkscene. Giữkhóa theo tiếntrình(thắng2mở3,thắng3mở4). TestUI đầyđủMainMenuPlay→Levels→slot3→DifficultyNormal→Level03;Pause/Resume,Settings/Help,Restart/DefeatRetry,Victorysao/Next→Difficulty→Level04;Lv4UI tươngtự,CampaignCompleteNextdisabled,LevelSelect→slot4→Difficulty→Level04đềuPASS. FixtureVictory/Defeat vàtạmkếtquảLevel02,khôngfullwave;profile/backgroundđãkhôiphục. XemDocs/LEVEL03_LEVEL04_GUI_LINKS.md. Khôngcommit/push.


## Pause overlay chỉnh trực quan — 01/12/2026

ĐãchuyểnPause từT dGuiScreenOpenOverlay sangprefab Assets/_GAME/Prefabs/UI/PauseOverlay.prefab;Level01–04cóinstanceinactiveLevelHUD/Pause Overlay,GameGuiCoordinator.pauseOverlayref. PauseOverlayView serialized5buttonrefs,callbackbind/unbindOnEnable/Disable;chođổitên/layout/ảnh/chữ. CoordinatorAwakeẩnpreviewnếuuserbậtEditMode,PauseShowkhôngtạolạiUI. SettingsPauseẩnPause/tạoSettings,ClosequaylạiPausevẫntimeScale0. XemDocs/PAUSE_OVERLAY_EDITING.md. TestUI4level:2xPause/Close/Resume,Settingsreturn,Restart1session/về1x,3reopencycles,LevelSelectđềuPASS;profile/backgroundkhôiphục;prefabmởsẵn. Khôngđổibảnđồ/combat. ChưaWindowsbuild,khôngcommit/push.


## UI prefab mọi scene chính — 01/12/2026

XemDocs/ALL_UI_PREFABS.md:10CanvasproductionđãSaveAsPrefabAndConnect vàoPrefabs/UI/Screens (MainMenu,Levels,Registration,Settings,Help,Difficulty,HUD_Level01–04);SceneRefsUI/Systems/Camera/Splinegiữbằngoverride;khôngđổibảnđồ/combat. SharedOverlaysSettings/Help/Victory/Defeat+GameplayLinks+Loading,pausecũgiữriêng. Resources/UiPrefabLibrary.assetlàthamchiếuprefab. GameGuiCoordinator/GuiNavigationdùngviewprefab,TdGuiScreenauthoredLayout+ElementbindingskhôngBuildlạilayout. Registrationformstatusnullđãthêm/gánProfileStatusTextvàretest. BaSceneTestkhôngUICombatSandbox/SampleScene/NewScenegiữnguyên. TestMenuSettings/Help/Profileinvalid+validSave/Levels/LoadingPASS;Navslot3/4DifficultyVictoryDefeatNextEndPASS;Pause4level2x/Settingsreturn/Restart1callback/reopencycles/LevelsPASS. Audit4482objects/1547paths,BG3/4requiredrefs0issue;12BG2datamẫumismatchcũgiữnguyên. Khônglỗicompile/newruntimeRefErrors,diffcheckpass. Khôiphụcprofile/background;đãmởMainMenuScreenprefab vàfolderPrefabs/UI. ChưaWindowsbuild/fullwave,khôngcommit/push.


## SettingsOverlay theo SettingsScreen — 01/12/2026

Đãsyncbốcục/style20RectTransformtừSettingsScreenhiệntạiquaSettingsOverlay,thêmBoard(1),khôngthêmBackgroundfullscene;giữGUID/controlbindings/overlaymode. SettingsScreenkhôngđổi. MenuDATN/UI/Copy SettingsScreen Layout To Overlay đồngbộthủcônglạinếucần. Playtest13runtimecontrolRects,VOLUMEsliders/toggles,Quality+/−,Closegameplay→2x/ClosePause→Pause0/Resume→2xđềuPASS;profile/quality/backgroundkhôiphục;Overlayprefabmởsẵn. Khôngcommit/push. Chi tiếtDocs/ALL_UI_PREFABS.md.


## Menu xây tháp xác nhận — 01/12/2026

Xem Docs/BUILD_CONFIRMATION_UI.md. Đồng bộ riêng menu/icon HUD3 sang HUD1/2/4, thêm giá vàng từ catalog, CanvasGroup làm mờ toàn bộ nút khi thiếu vàng. Bấm chọn hiện tick/mô tả/thông số/phạm vi, bấm lần hai mới xây và trừ tiền một lần. Hủy pending khi đổi điểm/deselect/Pause/Restart/endgame/HUD disable. Không đổi giá/combat/wave/map. Play Mode UI bốn level PASS; chuột Game View Lv3 kiểm tra hình. Chưa Windows build/fullwave; không commit/push.
