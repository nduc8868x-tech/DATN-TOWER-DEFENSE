# Prototype menu trong Unity

Mở **DATN → Prototype → Menu scenes**.

- **CHẠY TOÀN LUỒNG TỪ MENU CHÍNH**: Play từ MainMenu; nút Play đi vào Doanh trại chỉ huy.
- **Chạy thử** bên cạnh tên màn: vào riêng scene đó để kiểm tra giao diện và nút.
- **DỪNG PROTOTYPE** hoặc nút Stop của Unity: trở về scene đang chỉnh. Cửa sổ dùng playModeStartScene tạm thời, khôi phục thiết lập cũ sau Stop, không tự lưu/ghi đè scene đang mở.

Các scene hiện có: MainMenu, CommandCamp, CommanderProfile, Shop, ModeSelect, Difficulty, CampaignMap, CampaignStageDetails, RankedOverview, RankedLeaderboard, RankedLobby, Settings, News, Help, AboutUs, Levels.

## Luồng chính

MainMenu → Play → CommandCamp.

Doanh trại → Hồ sơ / Shop / Tin tức / Cài đặt → Back về Doanh trại.
Túi đồ → Shop tab Vật phẩm. Dấu + → Shop kèm popup nạp thử.
Tấn công → ModeSelect; Back về Doanh trại.

ModeSelect → Phó bản → Difficulty → CampaignMap → CampaignStageDetails.
Back từ chi tiết → bản đồ → chọn chế độ → doanh trại.

ModeSelect → Đấu hạng → RankedOverview → RankedLobby.
Back từ phòng → tổng quan → chọn chế độ → doanh trại.
RankedLeaderboard có thể mở riêng bằng cửa sổ prototype và Back về tổng quan.

## Dữ liệu và phạm vi

Dùng đúng scene, prefab, asset và chức năng hiện có; không dựng lại giao diện hoặc thay bố cục đã căn.
Hồ sơ/Shop vẫn dùng save local thực. Khi bạn thử mua, nạp thử, đổi tên hoặc đổi avatar, game vẫn lưu như bình thường.
Nạp Shop là nạp thử, chưa thanh toán thật. Thư/bạn bè/nhiệm vụ vẫn là thông báo hiện có. Các nút khóa của chiến dịch giữ theo tiến độ; không mở khóa hàng loạt để prototype.
Màn chiến đấu không được thay đổi trong tác vụ menu này. Nếu bấm bắt đầu trận, code game hiện có vẫn chạy; kiểm thử menu tự động không vào trận hay yêu cầu ghép trận.

Báo cáo kiểm thử: `Docs/Validation/menu-prototype-tests.txt`.
