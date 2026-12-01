# Sửa không xây được Cung ở Lv3/Lv4 — 01/12/2026

Nguyên nhân: Tower.body bị null trong bốn prefab Tower_BG3_arrow_Lv1/Lv2 và Tower_BG4_arrow_Lv1/Lv2. Tower.TryValidateCombatLevel từ chối prefab nên TowerFactory không tạo tháp; chưa trừ vàng.

Đã nối đúng SpriteRenderer thân tháp (Body; riêng BG3 Lv2 tên11_0), không đổi rendererArcher, transform, Muzzle, kích thước, dữ liệu sát thương/cooldown/giá, scene hoặc BuildPoint. Không thay quy tắc validation runtime.

ArrowBuildSmokeTest.cs chạy qua pointerClick UI event ở cả4điểm mỗi màn: mỗi lần Restart rồi mua với120vàng thật đầu trận; chỉ cấp thêm100vàng fixture để thử nâng Lv2. Không dùng vàng thêm để chứng minh muaLv1. Hồ sơ PlayerPrefs và runInBackground khôi phục, trở về scene gốc. Bài thử chỉ chạy khi có Library/ArrowBuildSmokeTest.request. Chưa chạy lại toàn wave; không commit/push.

```text
BG3 arrow Lv1 combat validation PASS
BG3 arrow Lv2 combat validation PASS
BG4 arrow Lv1 combat validation PASS
BG4 arrow Lv2 combat validation PASS
Level03 P1 UI buy arrow Lv1 PASS (initial gold only)
Level03 P1 UI upgrade Lv2 PASS (100 fixture gold)
Level03 P2 UI buy arrow Lv1 PASS (initial gold only)
Level03 P2 UI upgrade Lv2 PASS (100 fixture gold)
Level03 P3 UI buy arrow Lv1 PASS (initial gold only)
Level03 P3 UI upgrade Lv2 PASS (100 fixture gold)
Level03 P4 UI buy arrow Lv1 PASS (initial gold only)
Level03 P4 UI upgrade Lv2 PASS (100 fixture gold)
Level04 P1 UI buy arrow Lv1 PASS (initial gold only)
Level04 P1 UI upgrade Lv2 PASS (100 fixture gold)
Level04 P2 UI buy arrow Lv1 PASS (initial gold only)
Level04 P2 UI upgrade Lv2 PASS (100 fixture gold)
Level04 P3 UI buy arrow Lv1 PASS (initial gold only)
Level04 P3 UI upgrade Lv2 PASS (100 fixture gold)
Level04 P4 UI buy arrow Lv1 PASS (initial gold only)
Level04 P4 UI upgrade Lv2 PASS (100 fixture gold)
```
