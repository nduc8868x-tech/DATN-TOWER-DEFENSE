# Boss Lv3 — gameplay đã triển khai

Cập nhật 02/12/2026. Gắn trên prefab `Assets/_GAME/Prefabs/BG3/Enemy_BG3_Golem.prefab`.

## Hành vi hiện tại

- `BossGolemCombat` điều khiển animation riêng, thay `EnemyAnimationDriver` chỉ trên boss này. Root vẫn là vị trí spline; `Golem Visual` là con hiển thị, nhận hướng flip từ renderer gốc. Renderer gốc giữ cho API cũ nhưng không vẽ.
- Cận chiến vẫn do `EnemyMelee` gây damage một lần:30 mỗi1,8s, chuẩn bị đấm0,5s trước điểm hit. Event `AttackStarted` chỉ phát animation; clip không có damage event. Khi đang cuộn/lăn, nhịp cận chiến cũ vẫn là damage tiếp xúc, không sinh thêm đòn, AOE, đẩy lính hoặc stun.
- Lần đầu HP còn50% hoặc thấp hơn: dừng tiến dọc spline, phát Specialty trong0,75s; lăn bằng Specialty_2 trong2s với hệ số tốc độ1,4; sau đó trở lại Walk/Idle. Chỉ dùng một lần mỗi instance. Boss vẫn nhận damage và slow bình thường.
- Sprite cuộn/lăn được căn pivot theo vùng alpha của mỗi frame, không dịch root. Không có root-motion curve. Thanh máu, vị trí scene, root scale và collider giữ nguyên.
- Hệ số lăn kết hợp với slow bằng `baseSpeed × rollMultiplier × (1 − strongestSlow)`. BaseSpeed lấy lại từ EnemyData khi Initialize đường đi. Khi hết lăn chỉ bỏ hệ số1,4; slow chưa hết vẫn giữ. Không thêm cap/miễn slow.
- Pause dùng deltaTime/Animator Normal nên dừng animation, lấy đà và lăn. Resume giữ1×/2× từ GameSession. Chết, lọt đích hoặc Restart hủy kỹ năng, trả hệ số1; không có coroutine phóng/damage chờ riêng.
- Không thay950HP,0,58speed,20%giáp,40vàng, lịchW10/đườngB hoặc điều kiện lọt boss là Defeat.

## Chỉnh Inspector

Mở prefab BG3 `Enemy_BG3_Golem`, component **Boss Golem Combat**:

- Enable Roll: bật/tắt kỹ năng; mặc định bật.
- Trigger Health Fraction:0,5.
- Windup Seconds:0,75.
- Roll Seconds:2.
- Roll Speed Multiplier:1,4.
- Visual: tham chiếu `Golem Visual` đã gán.

`EnemyMelee.attackWindup` của boss là0,5; các prefab quái khác mặc định0 để giữ nhịp cũ. Thời gian dùng giây gameplay, không nhân thêm hệ số2× vào các ô Inspector. Controller riêng `Boss_Level03_Gameplay.controller`; các state do code chuyển để Hurt không ngắt đấm/cuộn rồi gây hit lặp.

## Kiểm thử gameplay

Fixture hiện đã đạt: ngưỡng50% dùng một lần; Pause/Resume2× ở cả hai pha; slow40% kết hợp đúng và hết hạn; chết trong hai pha chỉ trả40vàng một lần và dọn xác; Restart dọn instance đang lấy đà/lăn; đấm đúng30/1,8s với windup0,5s; bán Lính không làm boss kẹt; lăn tới đích vẫn Defeat.

Hai lượt tự nhiên Normal2× đủ10wave đã đạt với cùng đội hình: Cung P4 mua/nâng W1; Cung P2 W2; Phép P3 muaW3/nângW4; Đá P1 muaW6/nângW8. Bấm nút UI để mua/xác nhận/nâng; gọi wave sớm qua nút cảnh báo nếu tìm thấy, nếu không dùng cùng API TryCallNextWaveEarly. Không cấp vàng/HP/damage hoặc sửa wave trong hai trận. Bản đối chứng chỉ tắt Enable Roll trên instance runtime, không sửa asset.

| Kết quả | Tắt lăn | Bật lăn |
|---|---:|---:|
| Wave / tổng quái |10 /148|10 /148|
| Mạng / sao |20 /3|20 /3|
| Vàng cuối |386|386|
| Số lần lăn |0|1|
| Thời gian trận thực, giây |203,42|201,98|
| Boss sống, giây gameplay |35,64|34,97|
| Thời gian boss có Progress≥0,5, giây |14,46|13,83|
| Đạn nhắm boss P4/P2/P3/P1 |16/21/19/0|15/22/19/0|

Progress≥0,5 là mốc đo theo nửa tuyến, chưa hiệu chuẩn đúng vị trí bắt đầu đoạn chung. Đạn nhắm boss là ShotFired, không đồng nghĩa mọi viên đều trúng. Đội hình đối chứng không có Lính nên số lính mất bằng0 ở cả hai, chưa đại diện cho mọi đội hình có Barracks; tương tác Lính được kiểm tra riêng bằng fixture. Khác biệt thời gian có sai số lịch frame; không khẳng định đây là benchmark hiệu năng.

Giữ nguyên bộ0,75s/2s/×1,4 sau thử vì vẫn thắng20mạng/3sao bằng kinh tế ban đầu. Fixture có cấp vàng riêng để cô lập melee; không trộn kết quả đó với các trận tự nhiên. Chưa kiểm chứng fullwave Easy/Hard/Normal1× hoặc Windows build.

Hồi quy bổ sung Level02/03/04 PASS: UI xây/nâng Phép+Lính Lv1/Lv2,8tổhợploại-quái/tuyến mỗi level, di chuyển cảhai tuyến, MagicProjectile và target mấtHP, sốlính2/3. Công cụ request file được thêm retry khi file còn bị giữ bởi tiến trình ghi; không liên quan gameplay. Hash toàn bộ EnemyData/TowerData/WaveData và scene, cùng Enemy_Normal/Enemy_Runner người dùng đang sửa, giữ nguyên so với đầu tác vụ.

Không tự commit/push trong tác vụ này.

---

# Thiết kế và báo cáo thay hình ban đầu (lịch sử)

Phần dưới ghi lại trạng thái trước khi triển khai gameplay. Những câu “chưa bật/chưa triển khai” ở phần lịch sử đã được thay thế bởi trạng thái hiện tại ở trên.

# Boss Lv3: prefab golem và kế hoạch gameplay

Cập nhật 02/12/2026. Hồ sơ asset: BOSS_LEVEL03_ASSET_ANALYSIS.md.

## Đã triển khai

- Thay hình tạm Monster04 trong Assets/_GAME/Prefabs/BG3/Enemy_BG3_Golem.prefab bằng golem đá phủ rêu. Giữ GUID và root prefab, vì vậy EnemyData_boss và wave dùng boss mới qua tham chiếu hiện có; không tạo bản boss thứ hai để scene tham chiếu nhầm.
- Import 170 PNG nguyên bản vào Assets/_GAME/Art/Enemies/Bosses/Boss_Level03.
- Tạo 9 AnimationClip và controller riêng trong Assets/_GAME/Animations/Enemies/BG3/Boss_Level03. Idle/Walk/Run/Hurt/Die dùng cơ chế animation hiện có. Attack/Jump là clip sẵn cho bước nối gameplay; Specialty/Roll là state xem thử, chưa tự kích hoạt trong trận.
- Tính PPU/pivot theo chiều cao và baseline hình cũ; giữ root transform, thanh máu và renderer sorting/material. Không gắn animation vào vị trí root/spline. Màu sprite trắng để hiển thị màu đá/rêu gốc.
- Giữ HP950, tốc độ0,58, giáp20%, bounty40; EnemyMelee30 damage mỗi1,8s; W10 đường B, boss lọt đích gây Defeat. Không thay wave, kinh tế hoặc dữ liệu level khác.
- Công cụ DATN/Assets/Install Level03 Golem Visual dùng cho thiết lập. Không chạy lại nếu đã tự chỉnh hình/pivot. Calibration trong Library chỉ phục vụ thao tác cài ban đầu; asset đã lưu không cần file này khi clone dự án.

## Kế hoạch thay gameplay — chưa bật

Mục tiêu: golem có một đòn đặc trưng từ asset lăn, vẫn cho người chơi có cơ hội thắng bằng kinh tế Lv3 hiện tại. Từng bước phải kiểm thử trước khi chuyển sang bước sau.

### Bước 1: đồng bộ đấm lính

Nối Attack với nhịp EnemyMelee đang có. Chọn đúng một nơi quyết định damage: bộ định thời combat hoặc AnimationEvent. Phần còn lại chỉ phát hình; không cộng thêm damage từ cả hai. Giữ30/1,8s, một mục tiêu mỗi đòn, tối đa3 lính giao chiến và quy tắc boss tiếp tục đi hiện tại. Hurt không được hủy rồi lặp lại hit một cách vô hạn.

### Bước 2: Cuộn đá một lần

Thông số khởi điểm để thử, chưa phải cấu hình cân bằng đã xác nhận:

| Trạng thái | Điều kiện / thời gian | Hành vi |
|---|---|---|
| Đi bộ | HP trên50% hoặc đã dùng kỹ năng | Như boss hiện tại |
| Lấy đà | Lần đầu HP còn50% hoặc ít hơn;0,75s | Phát Specialty, dừng tiến dọc spline; vẫn nhận damage |
| Lăn | 2s gameplay | Lặp Specialty_2, tốc độ cơ sở×1,4 |
| Trở lại | Kết thúc lăn | Trở về Walk, tốc độ cơ sở; không hồi máu |

Chỉ dùng một lần trong mỗi lần spawn; không hồi lại khi Hurt hoặc HP bị cập nhật. Không tăng giáp, miễn làm chậm, đẩy lính, đánh lan hay gây damage cho căn cứ từ xa. Giữ xử lý giảm tốc hiện có; hệ số lăn cần kết hợp với slow thay vì ghi đè giá trị tốc độ cuối mỗi frame.

Lý do thử bộ0,75s/2s/×1,4: khi không có slow, dừng lấy đà mất0,435 đơn vị; lăn thêm0,464 đơn vị so với đi thường trong2s. Tổng độ lệch khoảng+0,029 đơn vị so với đi bình thường2,75s, để tạo nhịp nhìn rõ mà chưa tăng mạnh tốc độ qua tuyến. Đây chỉ là kiểm toán khoảng cách, không chứng minh độ khó không đổi vì thời gian chịu hỏa lực/lính thay đổi.

Asset Specialty dịch ngang đáng kể trong canvas, nên cần visual child và bù offset/pivot riêng cho các frame chuyển dạng. Không để root/collider đi theo chuyển động trong ảnh. Khi thoát lăn phải trả offset, hướng flip và tốc độ về đúng trạng thái.

### Bước 3: cân bằng và hoàn thiện

- Normal2×, vốn120 tự nhiên, đủ10 wave, không fixture cấp tiền/HP: kiểm đếm148 quái, boss đúng tuyến/thời điểm, mục tiêu20 mạng/3 sao vẫn khả thi.
- So sánh thời gian boss ở đoạn chung, số đòn mỗi tháp và số lính hy sinh với boss chỉ thay hình. Chỉ điều chỉnh bộ thời gian lăn trước; không tự tăng vàng hoặc giảm HP để bù.
- Kiểm Pause giữa lấy đà/lăn; Resume đúng2×; chết hoặc restart giữa kỹ năng phải dọn trạng thái và thao tác chờ; bán tháp không làm boss kẹt.
- Kiểm boss bị slow khi bắt đầu/kết thúc lăn; damage và bounty đúng một lần; lọt đích vẫn Defeat.
- Sau đó mới đánh giá Easy/Hard/1×. Dậm đất/Jump gây damage vùng để giai đoạn sau, chưa đưa vào bộ kỹ năng đầu.

## Kiểm chứng tác vụ thay hình

Compile thành công. Play Mode qua EnemySpawnService/catalog BG3 trên đường B: 8 state hiển thị đúng sprite golem và không dịch root, Walk chạy, Pause dừng sprite/route, Resume hoạt động, tỷ lệ tiến triển2×/1× đo được2,00. HP đúng950×hệ số difficulty hiện chọn (lượt thử dùng Easy nên760HP);100 raw gây80HP sau giáp. Hai yêu cầu kết liễu chỉ thưởng40 vàng một lần, Die dọn xác. Boss lọt đích gây Defeat; Restart về1×/20 mạng và dọn boss cũ. Đây là fixture kiểm tra, không phải lượt chơi đủ10 wave hay kiểm thử cân bằng kỹ năng lăn.

Hash EnemyData boss, scene01/03/04 và hai prefab Enemy_Normal/Enemy_Runner đã có chỉnh sửa của người dùng giữ nguyên so với đầu tác vụ. Diff prefab boss chỉ gồm sprite, màu và controller; root/thanh máu không đổi. PNG import khớp byte nguồn. Profile và scene Level04 ban đầu được khôi phục sau test.

Kết quả nằm tại Library/BossLevel03VisualSetup-result.txt, Library/BossLevel03VisualSmoke-result.txt; ảnh tại Library/BossLevel03-play.png. Chưa Windows build/fullwave; chưa triển khai kỹ năng gameplay mới và không commit/push.
