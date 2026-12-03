# Kiểm thử Level04 Tàn Tích Cổ Ngữ

Ngày hoàn tất:30/11/2026. Unity6000.3.11f1, scene Level04. Data BG4 riêng, không sửa giá/thông số tháp hoặc combat của Lv2/Lv3.

## Trận tự nhiên

Normal2×, khởi đầu120 vàng/20 mạng; thắng đủ10 wave,20 mạng/3 sao,còn401 vàng,178,13 giây thực khi gọi wave sớm. Không cộng vàng thử nghiệm, không sửa HP/damage/timer trong lượt chứng minh. UI automation gửi pointer-click tới Button hiện có, không phải một lượt chơi tay bằng chuột.

Đội hình đã thắng: P1 CungLv1→Lv2 W1; P2 CungLv1→Lv2 W2; P3 CungLv1 W3, Lv2 W5; P4 ĐáLv1 W6,Lv2 W8. Tổng đầu tư880;1281−880=401. Đây là đội hình đối chứng, không bắt buộc mỗi loại một tháp theo gợi ý GDD.

Lượt đối chứng trước dùng Phép P3 cũng thắng nhưng19 mạng/2 sao, có RunnerA lọt với2HP ởW9. Không sửa balance để ép đội hình đó thành3 sao; đổi lựa chọn tháp ở lượt sau.

```text
Lv4.Run2
Completed 0: gold=120 lives=20
W1 P1 arrow Lv1 gold=20
W1 P1 arrow Lv2 gold=10
Completed 1: gold=172 lives=20
W2 P2 arrow Lv1 gold=72
W2 P2 arrow Lv2 gold=2
Completed 2: gold=62 lives=20
W3 P3 arrow Lv1 gold=1
Completed 3: gold=21 lives=20
Completed 4: gold=94 lives=20
W5 P3 arrow Lv2 gold=1
Completed 5: gold=77 lives=20
W6 P4 rock Lv1 gold=1
Completed 6: gold=29 lives=20
Completed 7: gold=128 lives=20
W8 P4 rock Lv2 gold=9
Completed 8: gold=97 lives=20
Completed 9: gold=219 lives=20
Completed 10: gold=401 lives=20
FINAL Victory wave=10 lives=20 gold=401 stars=3 realSeconds=178.1331724

Lv4.SpawnCounts
Completed 1 successfulSpawns=10
Completed 2 successfulSpawns=12
Completed 3 successfulSpawns=13
Completed 4 successfulSpawns=15
Completed 5 successfulSpawns=16
Completed 6 successfulSpawns=17
Completed 7 successfulSpawns=19
Completed 8 successfulSpawns=20
Completed 9 successfulSpawns=22
Completed 10 successfulSpawns=25

Lv4.BossSpawn
Boss delay after final basic=4.000793
Boss route=Spline B HP=1100

Lv4.Run1End
FINAL Victory lives=19 gold=418
```

## Controls, kết thúc và menu

Boss leak được kiểm tra bằng fixture riêng: spawn/đăng ký boss với session rồi kích hoạt sự kiện tới đích qua CombatResolver, không dùng fixture này làm kết quả cân bằng. Restart dọn hết tháp, projectile và lính đang hoạt động.

Menu test mở khóa ô4 tạm trong Play Mode, chờ loading kết thúc trước khi bấm Normal; xác nhận tải Level04 với120 vàng/20 mạng. Mở khóa và PlayerPrefs đã được khôi phục, không ghi vào scene hoặc hồ sơ thật.

```text
Lv4.Controls
Victory Speed blocked=True
Speed2=True
Pause0=True speedDisabled=True
Resume2=True
Restart1=True
RestartPaused2to1=True
W1 only A warning=True
boss escape fixture registered=True

Lv4.Cleanup
Boss escaped Defeat=True lives=0 timeScale=0 speedDisabled=True
Defeat Speed blocked=True
cleanup towers=0 projectiles=0 soldiers=0

Lv4.Navigation
PASS Levels slot4 -> Difficulty Normal -> Level04 gold=120 lives=20

profileRestored=True
```

## Geometry và hình ảnh

- Đúng4 điểm xây, useWaveUnlocks=false, đủ8 tham chiếu prefab Lv1/Lv2 hợp lệ.
- Hai spline trùng5 knot cuối; sai lệch Position/TangentOut và TangentIn trên đoạn chung là0.
- Spawn count:10,12,13,15,16,17,19,20,22,25; tổng169. W10 bao gồm1 bossB.
- Boss đo thực tế ra SplineB sau quái cuối khoảng4 giây; log cụ thể ở trên.
- Đã xem Game View: quái đi trên đường, bốn tháp đặt đúng bệ. Ảnh Victory3 sao hiển thị lời kết phong ấn và CAMPAIGN COMPLETE, chữ không bị cắt.
- Ảnh trên máy:Temp/CodexLevel04/level04-layout.png và level04-victory-3stars.png; Temp không lưu trong Git.
- Compile/Console kiểm tra không có lỗi. Hồ sơ người chơi được khôi phục sau tất cả test.

## Chưa kiểm chứng

- Trọn trận Easy/Hard/1×, mọi đội hình, tất cả tỷ lệ màn hình hoặc chơi tay toàn trận.
- Bản build Windows mới.
- Boss/lính vẫn dùng asset tạm; lời thoại dùng thông báo và Victory UI, chưa có cutscene hay voiceover riêng.
- Các kiểm tra tháp đá pending-shot, lính HP-ratio/rally/respawn và bán trại dùng cơ chế đã thử ở Lv2/Lv3; chưa lặp lại toàn bộ tổ hợp của chúng riêng tại Lv4.


## Kiểm chứng Boss Lv4 mới — 02/12/2026

BossSealGuardianCombat/prefab190frame đãcompile vàfixturePASS: phảnkích1lần,15×3/radius1,1/ngoàivùngkhônghit/khôngVFXdamage; pause+resume2×/slow; chết/Restarttrướcsauimpact hủyvàcleanup;40vàng1lần; đấm30/1,8s; bánLính/escape.

Hai fullrunNormal2× cùnglineup3Cung+Đá khôngcấptiền/HP: baseline173,52s, active173,54s; đều169quái/10wave/20mạng/3sao/401vàng. BossdelayB4,006/4,003s; counter0/1lần,burstTargets0vìlineupkhôngBarracks. Bosslifetime19,98/20,59giây gameplay; fixturekiểmLínhriêng. Khôngthaykinhtế/quotaquái/HPstats. Hồsơ,difficulty,background vàsceneLevel02banđầu khôiphục. Chi tiết BOSS_LEVEL04_IMPLEMENTATION.md; chưafullEasy/Hard/1×/Windowsbuild,khôngcommit/push.
