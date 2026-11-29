# Kinh tế Level02 và điều kiện nhận sao

Cập nhật theo yêu cầu: bắt đầu chỉ đủ mua một Cung; xây/nâng tiếp bằng tiền diệt quái. Không khóa ô, loại tháp hoặc nâng cấp theo wave. Các nút vẫn khóa khi Pause/kết thúc trận hoặc thiếu vàng.

## Cấu hình hiện hành

- Khởi đầu 120 vàng, 20 mạng. Một Cung Lv1 giá 100, còn 20 vàng; chưa đủ mua tháp thứ hai.
- 20 mạng khi thắng: 3 sao. 16–19 mạng: 2 sao. 1–15 mạng: 1 sao. 0 mạng: thua, không sao. Quy tắc nhận sao áp dụng cho các lượt chơi mới qua PlayerProgress; không xóa thành tích cũ.
- Không có thưởng vàng dọn wave trong Level02. Level01 giữ nguyên kinh tế cũ.
- Thưởng W1 là 30/quái; W2 là 12/quái; W3 là 8/quái. Đây là phần hỗ trợ khởi động, trả khi diệt quái, không cấp miễn phí trước trận.
- Từ W4: Normal 4, Runner 3, Armored 10, Boss 20 vàng.
- Giá tháp, damage, HP, giáp, lịch spawn, đường đi và điều kiện boss không thay đổi.
- Bounty được chốt vào SpawnInfo khi spawn; mỗi EnemyResolved Dead chỉ được thưởng một lần. Quái thoát và lính đồng minh không thưởng vàng.

## Bảng ngân sách tối đa khi diệt hết quái

| Wave | Vàng từ quái | Thưởng dọn wave | Tổng tiền đã cấp, gồm 120 đầu trận |
|---|---:|---:|---:|
| 1 | 180 | 0 | 300 |
| 2 | 96 | 0 | 396 |
| 3 | 80 | 0 | 476 |
| 4 | 50 | 0 | 526 |
| 5 | 57 | 0 | 583 |
| 6 | 70 | 0 | 653 |
| 7 | 77 | 0 | 730 |
| 8 | 86 | 0 | 816 |
| 9 | 102 | 0 | 918 |
| 10 | 136 | 0 | 1054 |

## Chi phí đầu tư

| Tháp | Lv1 | Nâng Lv2 | Tổng đầu tư Lv2 |
|---|---:|---:|---:|
| Cung | 100 | 100 | 200 |
| Đá | 140 | 140 | 280 |
| Phép | 90 | 90 | 180 |
| Lính | 160 | 180 | 340 |

Một Cung + một Đá + một Phép + một Lính đều Lv2 tốn 1000: dư tối đa 54 vàng. Hai Cung + một Phép + một Lính đều Lv2 tốn 920: dư tối đa 134 vàng. Đây là ngân sách tham chiếu cho đội hình, không bảo đảm xây tùy ý sẽ thắng. Bán/đổi tháp mất 30% vốn làm giảm phần dự phòng.

## Tham chiếu chỉnh sửa

- Systems / FlowBootstrapper / Starting Gold: 120.
- LevelRules_BG2 / Use Wave Unlocks: tắt.
- EnemyData_BG2: Bounty và Opening Wave Bounties (index 0 là W1); các wave sau mảng dùng Bounty mặc định.
- WaveData BG2 / Override Clear Reward: bật, Clear Reward: 0.
- PlayerProgress.StarsForLives: ngưỡng sao. Các mốc 0, 15, 16, 19, 20 đã được kiểm tra.
- Level02Setup dùng cùng cấu hình này để không đưa khóa/vàng cũ trở lại khi thiết lập lại.

## Lượt chơi kiểm chứng với 120 vàng

Đã chạy Play Mode ở Normal, tốc độ 2×, đủ 10 wave: Victory, 20/20 mạng, 3 sao, còn 134 vàng; khoảng 194 giây thực khi gọi wave sớm. Không cộng vàng thử nghiệm, không sửa máu, damage hoặc lịch spawn. Thao tác tự động gửi sự kiện click đến các nút UI hiện có; chưa thay thế kiểm thử chơi tay.

Trình tự xây/nâng đã thắng (P1–P4 tương ứng BuildPoint_01–04):

| Thời điểm | Thao tác | Chi phí |
|---|---|---:|
| Đầu W1 | Cung Lv1 ở P4 | 100 |
| W1, sau 3 quái | Cung Lv1 ở P1 | 100 |
| Trước W2 | Nâng Cung P4 Lv2 | 100 |
| Trước W3 | Phép Lv1 ở P3 | 90 |
| Trong W4, đủ vàng | Nâng Cung P1 Lv2 | 100 |
| Trước W6 | Nâng Phép P3 Lv2 | 90 |
| Trong W8, đủ vàng | Lính Lv1 ở P2 | 160 |
| Trong W10, đủ vàng | Nâng Lính P2 Lv2 | 180 |

Vàng cuối từng wave: 100, 96, 86, 36, 93, 73, 150, 76, 178, 134. Tháp thứ hai được mua bằng tiền hạ quái W1, không có sẵn từ vốn ban đầu.

Compile hoàn tất, Console không có lỗi sau lượt thử. Đã kiểm tra các ngưỡng sao và giữ nguyên tiền thưởng wave/quái Level01. Chưa kiểm chứng trọn trận ở Hard, tốc độ 1×, chơi tay hoặc bản build Windows. Các cách đặt tháp khác vẫn có thể mất mạng.
