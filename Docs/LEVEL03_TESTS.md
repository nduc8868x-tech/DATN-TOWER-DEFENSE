# Kiểm thử Level03 BG3

Cấu hình cuối dùng nền `game_background_3 (2)` theo lựa chọn của người dùng. Đã kiểm chứng lại đủ10 wave,20 mạng/3 sao trên nền này; xem phần cuối. Lượt đầu phía dưới dùng nền thường trước khi nhận được lựa chọn.

Ngày 29/11/2026. Unity6000.3.11f1. Cấu hình cuối: Normal HP60, Runner40, Armored200, Boss950/giáp20%. Tower stats giữ từ Lv2; vốn120 vàng, không clear reward.

## Trận tự nhiên Normal 2×

Thắng10 wave,20/20 mạng,3 sao, còn386 vàng, khoảng210,5 giây thực khi gọi wave sớm. Không cấp vàng thử nghiệm, không sửa HP/damage hoặc timer trong lượt kiểm chứng. Các lần cân chỉnh trước lượt này đã được lưu vào asset rồi bắt đầu lại từ đầu.

Test tự động gửi sự kiện click tới Button UI hiện có; đây không phải một lượt chơi tay bằng chuột.

```text
Lv3.Run6
Completed 0: gold=120 lives=20
W1 P4 arrow Lv1 gold=20
W1 P4 arrow Lv2 gold=10
Completed 1: gold=188 lives=20
W2 P2 arrow Lv1 gold=88
W2 P2 arrow Lv2 gold=2
Completed 2: gold=72 lives=20
W3 P3 magic Lv1 gold=3
Completed 3: gold=39 lives=20
W4 P3 magic Lv2 gold=2
Completed 4: gold=16 lives=20
Completed 5: gold=92 lives=20
W6 P1 rock Lv1 gold=6
Completed 6: gold=38 lives=20
Completed 7: gold=134 lives=20
W8 P1 rock Lv2 gold=4
Completed 8: gold=103 lives=20
Completed 9: gold=218 lives=20
Completed 10: gold=386 lives=20
FINAL Victory wave=10 lives=20 gold=386 stars=3 realSeconds=210.5019211

Lv3.SpawnCounts
Completed 1 successfulSpawns=10
Completed 2 successfulSpawns=11
Completed 3 successfulSpawns=12
Completed 4 successfulSpawns=13
Completed 5 successfulSpawns=14
Completed 6 successfulSpawns=15
Completed 7 successfulSpawns=16
Completed 8 successfulSpawns=18
Completed 9 successfulSpawns=18
Completed 10 successfulSpawns=21

Lv3.BossSpawn
Boss delay after final basic=4.000732
Boss route=Spline B HP=950
```

## Controls, boss leak và cleanup

Boss leak là fixture riêng: spawn/đăng ký một boss rồi gọi sự kiện tới đích, đi qua CombatResolver/SpawnService/GameSession thật. Không dùng fixture này làm kết quả cân bằng.

```text
Lv3.Controls
Victory Speed blocked=True
Speed2=True
Pause0=True speedDisabled=True
Resume2=True
Restart1=True
RestartPaused2to1=True
twoWarnings=True
boss escape fixture registered=True

Lv3.Cleanup
Boss escaped Defeat=True lives=0 timeScale=0 speedDisabled=True
Defeat Speed blocked=True
cleanup towers=0 projectiles=0 soldiers=0

Lv3.SpawnCounts
Completed 1 successfulSpawns=10
Completed 2 successfulSpawns=11
Completed 3 successfulSpawns=12
Completed 4 successfulSpawns=13
Completed 5 successfulSpawns=14
Completed 6 successfulSpawns=15
Completed 7 successfulSpawns=16
Completed 8 successfulSpawns=18
Completed 9 successfulSpawns=18
Completed 10 successfulSpawns=21

Lv3.BossSpawn
Boss delay after final basic=4.000732
Boss route=Spline B HP=950

Profile restored=True
```

## Kiểm tra bổ sung

- Đúng4 BuildPoint, useWaveUnlocks=false; cả8 prefab tháp theo cấp có dữ liệu hợp lệ.
- Hai spline cùng9 knot cuối; sai lệch Position/TangentOut và TangentIn của các đoạn chung là0.
- Boss thực tế ra Spline B sau quái cơ bản cuối4,000732 giây gameplay.
- Spawn mỗi wave:10,11,12,13,14,15,16,18,18,21; tổng148.
- Hồ sơ PlayerPrefs được khôi phục sau thử nghiệm; không để kết quả3 sao thử nghiệm vào hồ sơ của người dùng.
- Ảnh chứng minh trên máy: Temp/CodexLevel03/level03-victory-3stars.png (Temp không lưu trong Git).

## Chưa kiểm chứng

- Trọn trận Hard/Easy hoặc1×, tất cả đội hình và tỷ lệ màn hình.
- Windows build và chơi tay toàn trận.
- Golem/lính vẫn dùng asset tạm. Nội dung lời thoại kết thúc theo GDD chưa có cutscene riêng; hiện dùng thông báo chuẩn bị và Victory UI dùng chung.

## Kiểm tra điều hướng bổ sung

Đã bấm ô3 trong Levels (mở khóa tạm trong Play Mode), bấm Normal ở Difficulty và tải thành công Level03 với120 vàng/20 mạng. Application.CanStreamedLevelBeLoaded(Level03)=true trong Play Mode; API này trả false trong Edit Mode ở Editor hiện tại, dù scene đã nằm trong EditorBuildSettings. Mở khóa và PlayerPrefs thử nghiệm đã được khôi phục, không lưu vào scene Levels.


## Kiểm chứng lại trên nền (2)

Chỉ đổi sprite nền,9 knot đầu của nhánh B và vị trí cảnh báo B. Giữ nguyên đoạn chung,4 ô, camera, giá, quái và thông số combat. A vào phải trên, B vào phải dưới. Normal2×: Victory20 mạng/3 sao,còn386 vàng,220,68 giây thực; số spawn148. Profile được khôi phục sau test.

```text
Completed 0: gold=120 lives=20
W1 P4 arrow Lv1 gold=20
W1 P4 arrow Lv2 gold=10
Completed 1: gold=188 lives=20
W2 P2 arrow Lv1 gold=88
W2 P2 arrow Lv2 gold=2
Completed 2: gold=72 lives=20
W3 P3 magic Lv1 gold=0
Completed 3: gold=39 lives=20
W4 P3 magic Lv2 gold=2
Completed 4: gold=16 lives=20
Completed 5: gold=92 lives=20
W6 P1 rock Lv1 gold=0
Completed 6: gold=38 lives=20
Completed 7: gold=134 lives=20
W8 P1 rock Lv2 gold=7
Completed 8: gold=103 lives=20
Completed 9: gold=218 lives=20
Completed 10: gold=386 lives=20
FINAL Victory wave=10 lives=20 gold=386 stars=3 realSeconds=220.6795872

Completed 1 successfulSpawns=10
Completed 2 successfulSpawns=11
Completed 3 successfulSpawns=12
Completed 4 successfulSpawns=13
Completed 5 successfulSpawns=14
Completed 6 successfulSpawns=15
Completed 7 successfulSpawns=16
Completed 8 successfulSpawns=18
Completed 9 successfulSpawns=18
Completed 10 successfulSpawns=21
```


## Boss golem có gameplay — 02/12/2026

Thay hình Monster04 bằng golem; kích hoạt một lần ởHP≤50%, windup0,75s, roll2s×1,4; đấm30/1,8s dùng timer với animation windup0,5s. Chi tiết file và Inspector: BOSS_LEVEL03_IMPLEMENTATION.md.

Fixture PASS: một lần/slow/Pause2pha/Resume2×, chết2pha bounty40mộtlần+dọnxác, Restart2pha, timingđấm, bánBarracks, lọtđíchDefeat. Hai fullrun Normal2× cùng lineup tham chiếu không cấp tiền/HP: tắtroll203,42s/bậtroll201,98s, cảhai148quái/10wave/20mạng/3sao/386vàng. Bosslifetime35,64→34,97giây gameplay; active dùngroll1lần. Không tự đổi số liệu hoặc kinh tế. Profile/difficulty/scene được khôi phục. Không phải fulltestEasy/Hard/1× hay Windowsbuild; chưacommit/push.
