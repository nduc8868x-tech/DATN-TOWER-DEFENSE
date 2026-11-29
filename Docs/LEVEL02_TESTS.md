# Kiểm tra Level02 BG2 trước cân bằng vàng

Báo cáo lịch sử: thông số vàng và ngưỡng sao đã được thay bằng LEVEL02_ECONOMY.md.

Ngày 29/11/2026 — Unity 6000.3.11f1.

Compile sau thay đổi: không có lỗi. Scene có đúng 4 BuildPoint, 2 spline của người dùng, không thiếu script; 4 TowerData và EnemyCatalog_BG2 qua validation. Toàn bộ 18 khối camera/map/spline gốc khớp bản dự phòng, chỉ thêm đối tượng gameplay.

Các bài kiểm tra chạy trong Editor qua Unity MCP. Thao tác UI mô phỏng PointerClick vào component Button; chưa phải kiểm thử bằng chuột của người chơi.

Fixture spawn/resolve bỏ qua thời gian chờ và chủ động hạ quái để kiểm tra đủ 150 đơn vị, quota tuyến, Resolve/Gold/Victory. Không dùng fixture này để khẳng định cân bằng.

Lượt NaturalRun chạy đủ 10 wave ở Normal, 2×, gọi sớm qua icon, mua/nâng qua UI khi đủ vàng. Không thay HP, damage, lịch spawn hoặc cộng vàng. Kết quả: Victory, còn 13 mạng, 861 vàng; khoảng 186 giây thực. Nhà lính mua trong W5 sau khi nhận bounty; nâng Đá trong W6 sau khi có đủ tiền.

Chưa build Windows cho thay đổi Level02; chưa playtest với người chơi mới hoặc xác nhận nhiều đội hình thắng. Boss/lính dùng art tạm; damage phản công quái và mức chậm giao chiến boss là thông số đề xuất, xem LEVEL02_BG2.md.

## BG2.Tests

```text
W1 P2 buy disabled=True
W1 P2 API rejected=True
UI buy P1=True gold=140
W1 upgrade disabled=True API rejected=True
UI Speed=2 scale=2
UI Pause=Paused scale=0 speedDisabled=True
Resume restored 2x scale=2
Restart paused 2x -> 1x gold=240 lives=20 towers=0
```

## BG2.WaveFixture

```text
W1 count=6 A/B=6/0
W2 count=8 A/B=4/4
W3 count=10 A/B=5/5
W4 count=12 A/B=6/6
W5 count=14 A/B=5/9
W6 count=16 A/B=8/8
W7 count=18 A/B=7/11
W8 count=19 A/B=9/10
W9 count=22 A/B=11/11
W10 count=25 A/B=12/13
normal=76
runner=55
armored=18
boss=1
Victory lives=20 gold=1913 wave=10
```

## BG2.SquadFixture

```text
W5 UI barracks purchase gold=80
Lv1 exactly 2 soldiers
Paused respawn=12 alive=0 timeFrozen=True
Respawn elapsed=12.00077 gameplay seconds
Upgrade Lv2=True 
Lv2 exactly 3 soldiers HP=130,130,130
Lv2 respawn elapsed=9.002415 expected=9 gameplay seconds
Sell=True refund=238
After sell soldiers=0
```

## BG2.CombatFixture

```text
Armor 28x0.7: HP=201 expected=201; double slow speed=1.14 expected=1.14
```

## BG2.RockFixture

```text
At 2x shots=1 HP=30,30,30 expected=30,30,30; health changes=3 expected=3
```

## BG2.BossFixture

```text
Boss escaped from 20 lives -> Defeat scale=0 speedRejected=True leaks=1
```

## BG2.MeleeFixture

```text
3 enemies, Lv1 blocked=2 expected=2
Soldier HP after melee=80,80
Enemy HP=52,52,60
After soldiers die moving=3 expected=3
```

## BG2.NaturalRun

```text
Completed=0 gold=240 lives=20
W1 UI action P1 enabled=True
Completed=1 gold=192 lives=18
W2 UI action P2 enabled=True
Completed=2 gold=127 lives=17
W3 UI action P1 enabled=True
Completed=3 gold=124 lives=17
W4 UI action P3 enabled=True
Completed=4 gold=158 lives=17
W5 UI action P4 enabled=False
Bought P4 during wave 5 after bounty became available
Completed=5 gold=137 lives=17
W6 UI action P2 enabled=False
Completed=6 gold=163 lives=17
W7 UI action P3 enabled=True
Completed=7 gold=254 lives=17
W8 UI action P4 enabled=True
Completed=8 gold=274 lives=17
Completed=9 gold=508 lives=17
Completed=10 gold=861 lives=13
FINAL Victory wave=10 lives=13 elapsedReal=186.0208175
```

## BG2.BossMelee

```text
Boss engaged with 1 soldiers; moving=True speed=0.42
```

## BG2.LateUpgrades

```text

Upgraded P2 in W7 when gold was available
Upgraded P2 in W6 when gold was available
```

## BG2.Cleanup

```text
Victory speed disabled=True state=Victory scale=0
Speed click leaves state=Victory scale=0
UI Restart speed=1 lives=20 gold=240 towers=0 soldiers=0 enemies=0 projectiles=0 impacts=0
```
