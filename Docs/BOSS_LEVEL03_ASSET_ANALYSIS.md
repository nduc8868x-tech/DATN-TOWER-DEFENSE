# Boss Level03 — Thạch Vệ Tử Ảnh

Phân tích ngày 02/12/2026. Đây là hồ sơ thiết kế dựa trên asset và cấu hình hiện có; chưa import, thay prefab hoặc lập trình kỹ năng mới.

## Ngoại hình và vai trò

Tên đề xuất: **Thạch Vệ Tử Ảnh**. Golem đá cổ phủ rêu, thân ghép từ các khối đá xám, mắt xanh phát sáng, tay lớn và dáng nặng nề. Không thấy tinh thể tím trên hình gốc; không gọi asset này là golem pha lê nếu chưa đổi hình.

Mô tả dùng trong game: “Người canh giữ hẻm núi đã thức tỉnh. Lớp đá cổ giúp hắn chống chịu hỏa lực, còn cơ thể có thể cuộn thành một tảng đá lăn để áp sát phòng tuyến.”

Vai trò: boss cuối màn chịu đòn, tạo áp lực trên đoạn đường chung. Điểm mạnh: nhiều máu, giáp, không bị lính giữ đứng yên. Cách đối phó hiện tại: tập trung hỏa lực ở đoạn chung, tận dụng làm chậm của Phép và thời gian tiếp xúc của lính.

## Kiểm kê asset thực tế

Nguồn: craftpix-net-519305-tower-defense-2d-game-kit/Boss/Boss LV 3.

170 PNG, tổng 29.453.579 byte (~28,1 MiB), kích thước canvas 1100 × 1100 px. Số frame là số file nguồn, chưa suy ra tốc độ phát vì không có dữ liệu FPS kèm theo trong thư mục.

| Nhóm | Frame | Quan sát / mục đích |
|---|---:|---|
| 0_boss_idle | 20 (000–019) | Đứng nghỉ |
| 0_boss_walk | 20 (000–019) | Đi bộ |
| 0_boss_run | 10 (000–009) | Chạy; số frame ít hơn các clip khác |
| 0_boss_attack | 20 (000–019) | Chuyển động tay/thân để đánh; không kèm projectile |
| 0_boss_hurt | 20 (000–019) | Phản ứng trúng đòn |
| 0_boss_die | 20 (000–019) | Ngã xuống; xác còn trong các frame cuối, code phải dọn sau animation |
| 0_boss_jump | 20 (000–019) | Nhún/nhảy; cần code quyết định tác động gameplay |
| 0_boss_specialty | 20 (000–019) | Cuộn thân thành khối đá; chuyển động lớn bên trong canvas |
| 0_boss_specialty_2 | 20 (000–019) | Khối đá xoay, phù hợp làm vòng lặp lăn |

Đã xem bảng frame 0/4/8/12/16/19 của các nhóm 20 frame, và 0/4/8 của Run; xem phóng lớn Attack/Specialty/Specialty_2. Không có âm thanh, VFX bụi, projectile, controller hoặc mô tả cơ chế trong thư mục này. Chưa kiểm tra seam của vòng lặp bằng clip Unity.

## Chỉ số đang cấu hình trong Lv3

Đọc từ Assets/_GAME/Data/Levels/BG3/EnemyData_boss.asset và Prefabs/BG3/Enemy_BG3_Golem.prefab, không phải chỉ số lấy từ hình ảnh.

| Thuộc tính | Giá trị hiện tại |
|---|---|
| HP cơ sở (Normal) | 950 |
| Tốc độ | 0,58 đơn vị Unity/giây |
| Giáp | 20%; giữ cách làm tròn của combat hiện tại |
| Tiền thưởng | 40 vàng |
| Cận chiến với lính | 30 damage / 1,8 giây, một mục tiêu mỗi nhịp |
| Đối thủ lính cùng lúc | Tối đa 3; boss tiếp tục di chuyển |
| Lọt đích | Defeat ngay, dù còn mạng; leakDamage cấu hình 20 |
| Xuất hiện | Wave10, tuyến B, sau quái cuối 4 giây theo lịch hiện tại |

Prefab hiện vẫn là hình tạm Monster04 nhuộm xám. Asset golem mới chưa được gắn vào EnemyData/prefab. EnemyAnimationDriver hiện điều khiển Moving/Running/Alive/Hurt; chưa tự nối Attack/Jump/Specialty vào combat.

## Kỹ năng đề xuất từ asset — chưa triển khai

**Cuộn đá:** dùng Specialty để báo trước/chuyển dạng, Specialty_2 lặp khi lăn. Có thể kích hoạt một lần khi HP dưới 50%. Bản đầu nên chỉ đổi hình và animation, giữ tốc độ, giáp và khả năng bị lính làm chậm để giữ độ khó đã kiểm thử. Nếu muốn tăng tốc khi lăn, cần một lượt cân bằng riêng; chưa chốt hệ số hoặc thời lượng bằng suy đoán từ ảnh.

**Đấm lính:** nối Attack vào nhịp đánh cận chiến sẵn có, giữ damage30 và nhịp1,8s. Mỗi đòn chỉ xử lý damage một lần; không để cả animation event lẫn timer cũ cùng gây damage.

**Dậm đất:** Jump có thể dùng cho đòn diện rộng lên lính sau này. Chưa đề xuất bật ngay vì sẽ thay đáng kể vai trò tháp Lính và cân bằng màn. Asset không chứng minh có sẵn stun, shockwave hoặc damage vùng.

## Lưu ý khi tích hợp

- PNG có nhiều khoảng trong suốt: không suy ra kích thước boss từ canvas1100px. Attack frame000 có vùng alpha x166,y415,w463,h435; Specialty frame019 x460,y425,w432,h426. Điểm nhìn thấy dịch ngang đáng kể giữa các clip.
- Cần căn mốc chân/điểm cuộn ở visual child hoặc chuẩn hóa frame. Không di chuyển Enemy root theo hình vì sẽ làm lệch collider, vị trí spline và tính damage.
- Giữ pivot/khung hình nhất quán; không tự crop từng frame rồi dùng pivot mặc định riêng, tránh boss giật khi đổi animation.
- Hình chủ yếu một góc nhìn; dùng cơ chế quay trái/phải hiện có, không giả định có đủ hướng nhìn.
- Duy trì prefab BG3 độc lập, tham chiếu EnemyData, đường B, HP950, bounty40 và defeatOnEscape; chỉ thay hình trước khi mở rộng kỹ năng.
- Death phát một lần rồi cleanup; animation/VFX không cộng bounty hoặc xử lý chết lần hai. Hurt không được khởi động lại liên tục làm kẹt Walk/Attack.
- Pause/2×/Restart dùng thời gian gameplay hiện có; hủy kỹ năng chờ khi chết/restart. Không thêm nhân tốc độ trong dữ liệu chỉ để hỗ trợ2×.

## Trạng thái kiểm chứng

Đã đọc asset và đối chiếu dữ liệu/code đang lưu. Chưa sửa scene, prefab hoặc gameplay; chưa compile/Play Mode vì tác vụ này chỉ phân tích và viết hồ sơ boss. Chưa commit/push.
