# Map 5–9: điều chỉnh gameplay theo đường người dùng sửa ngày 06/12/2026

## Phạm vi giữ nguyên

Giữ toàn bộ spline, knot/tangent, transform đường, bản đồ, lớp trang trí mới, camera và vị trí BuildPoint/BuildAnchor mà người dùng đã sửa. So sánh trực tiếp JSON lấy mẫu 2.001 điểm mỗi tuyến và tọa độ mọi ô xây trước/sau: khớp hoàn toàn. Giữ 120 vàng, 20 mạng, giá tháp, chỉ số tháp/quái, tiền thưởng và tổng quota từng loại quái của cả 50 wave. Không chạy lại builder bản đồ gốc, không commit/push.

## Phân luồng mới

|Map|Đường mới và nhịp đưa vào trận|
|---|---|
|5|Ba đường A/B/C vào từ bên trái trên rồi tách ba cửa ra phía dưới. W1 dùng A; W2 thêm B; W3–10 dùng cả ba. Boss vẫn ở A. Một cảnh báo chung hiển thị A, A+B hoặc A+B+C theo wave.|
|6|A là đường vòng dài; B là nhánh tắt ngắn. W1–3 chỉ A; W4 giới thiệu B với quái thường; W6 thêm giáp B; W7 mới thêm quái nhanh B. Quái B xuất hiện sau nhóm A để người chơi kiếm tiền và chuẩn bị khu phòng thủ thứ hai. Boss ở A.|
|7|A vào từ dưới, đi ngắn sang phải; B vào từ trên phải, đi vòng dài. W1 bắt đầu bằng B để một tháp cung mở trận đủ khả năng phòng thủ; W2 thêm A. Ưu tiên nâng P4 ở nhánh ngắn trước P1. Boss ở B.|
|8|Hai cửa vào gần nhau bên phải, chạy sang các cửa ra phía trái dưới. Giữ nhịp A ở W1, thêm B từ W2; dùng cảnh báo chung A/B. Ưu tiên vùng giao nhau ở P4 rồi bổ sung P1/P7. Boss ở B.|
|9|A từ phải dưới, B từ cầu phía trên; đều vòng về lối ra dưới trái. Giữ hai hướng tấn công và boss B, điều chỉnh đội hình theo vùng phủ mới của P6/P1/P5 và tuyến ra.|

Chiều dài xấp xỉ đo từ spline thật, đơn vị Unity:

|Map|Tuyến|
|---|---|
|5|A ≈ 28.36, B ≈ 26.1, C ≈ 27.41|
|6|A ≈ 34.41, B ≈ 8.38|
|7|A ≈ 13.17, B ≈ 27.5|
|8|A ≈ 24.45, B ≈ 23.49|
|9|A ≈ 28.87, B ≈ 31.61|

## Tích hợp

- WaveManager được gán đủ spline: map 5 có route_c, map 6 có route_b. 50 WaveData vẫn giữ đúng quota từng loại theo từng wave; boss cách phát sinh quái thường cuối W10 khoảng 4 giây gameplay.
- Cảnh báo được đặt lại theo cửa vào hiện tại, lưu override ngay trong scene để chỉnh tiếp ở Hierarchy. Map 6 dùng thêm bản sao icon hiện có cho B, dùng chung Canvas hiện tại. Cảnh báo chung hỗ trợ thêm nhánh C, không có ba icon chồng lên cùng cửa.
- RallyAnchor được căn lên đường gần ô xây; không di chuyển BuildAnchor/thân tháp. Các ô không có RallyAnchor tiếp tục dùng thuật toán chọn đường gần nhất hiện có.
- Thứ tự mua thử nằm trong `Assets/_GAME/Editor/Level05_09PlaytestStrategies.json`. Mốc wave là thời điểm sớm nhất; chỉ mua/nâng khi đủ vàng kiếm được. Đây là đội hình tham chiếu, không phải cách chơi duy nhất hoặc cơ chế tự xây cho người chơi.
- `RouteRebalancePlan.json` là hồ sơ Editor cho lần điều chỉnh này; runtime đọc WaveData, không tự đồng bộ lại JSON hoặc GDD.

## Kiểm chứng Play Mode mới

Lượt tự nhiên Normal 2×: sử dụng nút UI thật qua ExecuteEvents cho chọn tháp, tick xác nhận, nâng cấp và gọi wave. Không thêm vàng/HP hoặc gửi sát thương từ fixture trong các fullrun. Hồ sơ và scene trước thử được khôi phục sau khi thoát Play Mode.

|Map|Wave|Quái sinh|Mạng|Sao|Vàng cuối|Delay boss (s gameplay)|Thời gian thực (s)|
|---|---:|---:|---:|---:|---:|---:|---:|
|5|10|164|20|3|58|4.003|236.38|
|6|10|158|20|3|82|4.005|177.42|
|7|10|183|20|3|178|4.005|251.36|
|8|10|158|20|3|125|4.002|228.12|
|9|10|195|20|3|171|4.002|252.39|

Kiểm tra riêng: 50 tổ hợp cảnh báo cho wave kế; tâm icon không bị UI che khi raycast; cả 11 spline sinh quái/di chuyển; Speed 2×, Pause đứng yên, Resume về 2× và Restart về 1×/120 vàng/20 mạng, dọn quái cũ; tháp Lính tại mọi ô xây/nâng II/bán và vị trí tập kết nằm trên đường mới. Fixture Lính được cấp tiền riêng để kiểm tra chức năng, không dùng làm kết quả cân bằng. Audit scene/dependency không có tham chiếu hỏng.

Ảnh Game View của đợt kiểm tra lưu trong Library/RouteRebalance-*.png. Nhật ký nghiệm thu mới nằm trong Docs/Validation/LEVEL05_09_RouteRebalance_*.txt; nhật ký ngày 02/12 được giữ làm lịch sử.

Kiểm tra UI bổ sung đã đạt: 39 ô × 4 loại tháp, chọn → tick → xây → nâng II → bán; giá và hoàn tiền; boss chết chỉ cộng bounty một lần; boss lọt gây Defeat; lưu sao/Next và trang chọn màn. Fullrun và fixture UI đều ghi nhận runtimeErrors=0. Compile không còn lỗi CS. Audit cuối quét 7.425 serialized object và 2.737 dependency path, issues=0.

Các lượt kiểm tra cảnh báo ban đầu phát hiện vị trí cũ/chồng UI được giữ trong nhật ký `Warnings_first` và `Warnings_second`; kết quả `Checks` là lượt đạt trên bố cục đã sửa và tải lại scene. Bước mua cuối trong đội hình có thể chưa thực hiện nếu boss chết trước khi người chơi kiếm đủ tiền.

## Giới hạn

Đã chứng minh có đội hình đạt 3 sao ở Normal 2× theo đường mới. Chưa nghiệm thu lại toàn chiến dịch bằng chuột thủ công, đầy đủ Easy/Hard/Normal 1×, mọi độ phân giải hoặc Windows build. Không khẳng định mọi cách đặt tháp đều thắng.
