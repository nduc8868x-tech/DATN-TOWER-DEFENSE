# Audit tham chiếu Lv2–Lv4 — 01/12/2026

Phạm vi: scene được lưu trên đĩa, dependency graph, TowerData/EnemyData, 24 tháp (4 loại × 2 cấp × 3 level), đạn, lính, quái, Animator/clip, thanh máu, UI mua/nâng/Speed, wave và route. Mở scene dưới dạng preview, không lưu lại scene/prefab. Quét2288 đối tượng serialized và1532 đường dẫn dependency; đối chiếu GUID ngoài, fileID nội bộ scene, missing script, null reference bắt buộc và validation combat. Không tự sửa các phát hiện. Công cụ: Assets/_GAME/Editor/LevelReferenceAudit.cs.

## Phát hiện trước khi sửa

- **Lv3:** WaveManager.routes[0].container (route_a) và routes[1].container (route_b) đều null. Wave không tìm được spline để spawn, có thể ForceDefeat khi bắt đầu wave. Cần nối lại đúng SplineA/SplineB, không di chuyển knot.
- **Lv3:** LevelFeedback.routeWarningOffsets[0/1].route đều null. Hai icon cảnh báo không khớp IncomingRoutes nên không hiển thị đúng tuyến.
- **Lv3:** Tower_BG3_barracks_Lv1 và Lv2: Tower.body=null. Validation combat FAIL, chặn xây/nâng tháp Lính.
- **Lv4:** Tower_BG4_barracks_Lv1 và Tower_BG4_magic_Lv1: Tower.body=null. Validation combat FAIL, chặn xây Lính/Phép.
- **Lv2:** Không phát hiện tham chiếu bắt buộc bị mất; 8 cấp tháp đều qua validation, hai tuyến và UI đã nối.

Tổng8ô bắt buộc bị mất:4Body+2routeWaveManager+2routeLevelFeedback.

## Dữ liệu mẫu cần phân biệt

Audit thô liệt kê thêm12mismatch ởLv2: Tower.data của8prefab và EnemyHealth.data của4prefab khácData/Levels/BG2. Đây là tham chiếu còn tồn tại, không phải Missing. Tower.Initialize gán lại definition từ catalog; EnemySpawnService gọi health.Initialize(data) ngay khi spawn, nên lượt chơi lấy chỉ sốBG2. Không đánh đồng với8lỗi chặn chức năng ở trên. Có thể chuẩn hóa sau để Inspector rõ ràng hơn.

Không thấy unresolvedGUID/danglingserializedreference/missingscript trong dependency đã quét; kiểm tra fileIDlocal của cả3scene không cóđích bịxóa. Không cólỗiC# khi công cụ chạy. Chưa fullrunPlayMode/10wave sau audit; chưa kiểm tra bảnWindowsbuild. Chưa commit/push.

## Log thô

Các dòng MISSING/INVALID gồm cả12mismatch dữ liệu mẫu đã giải thích trên, không cónghĩa20ô Missing.

```text
=== Level02 ===
WAVES | 10 waves; 150 enemies; 2 routes
POINT | P1 anchor=(-3.19, 0.48, 0.00)
POINT | P2 anchor=(3.38, -0.20, 0.00)
POINT | P3 anchor=(-1.02, -2.51, 0.00)
POINT | P4 anchor=(-4.99, -2.47, 0.00)
TOWER PASS | BG2 arrow Lv1
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_arrow_Lv1.prefab | Tower.data mismatches level data
TOWER PASS | BG2 arrow Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_arrow_Lv2.prefab | Tower.data mismatches level data
TOWER PASS | BG2 barracks Lv1
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_barracks_Lv1.prefab | Tower.data mismatches level data
TOWER PASS | BG2 barracks Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_barracks_Lv2.prefab | Tower.data mismatches level data
TOWER PASS | BG2 magic Lv1
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_magic_Lv1.prefab | Tower.data mismatches level data
TOWER PASS | BG2 magic Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_magic_Lv2.prefab | Tower.data mismatches level data
TOWER PASS | BG2 rock Lv1
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_rock_Lv1.prefab | Tower.data mismatches level data
TOWER PASS | BG2 rock Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG2/Tower_BG2_rock_Lv2.prefab | Tower.data mismatches level data
MISSING/INVALID | Enemy_BG2_armored | EnemyHealth.data mismatch
MISSING/INVALID | Enemy_BG2_boss | EnemyHealth.data mismatch
MISSING/INVALID | Enemy_BG2_normal | EnemyHealth.data mismatch
MISSING/INVALID | Enemy_BG2_runner | EnemyHealth.data mismatch
LEVEL SUMMARY | BG2 issues=12
=== Level03 ===
MISSING/INVALID | Level03/LevelHUD/LevelFeedback | routeWarningOffsets[0].route is null
MISSING/INVALID | Level03/LevelHUD/LevelFeedback | routeWarningOffsets[1].route is null
MISSING/INVALID | Level03/Systems/WaveManager | routes[0] route_a missing container
MISSING/INVALID | Level03/Systems/WaveManager | routes[1] route_b missing container
WAVES | 10 waves; 148 enemies; 2 routes
POINT | P1 anchor=(6.46, 0.47, 0.00)
POINT | P2 anchor=(2.82, -2.44, 0.00)
POINT | P3 anchor=(-1.27, -2.11, 0.00)
POINT | P4 anchor=(-5.97, 1.54, 0.00)
TOWER PASS | BG3 arrow Lv1
TOWER PASS | BG3 arrow Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG3/Tower_BG3_barracks_Lv1.prefab | Tower requires enabled prefab, child Muzzle/body, sprite and positive damage.
MISSING/INVALID | Assets/_GAME/Prefabs/BG3/Tower_BG3_barracks_Lv2.prefab | Tower requires enabled prefab, child Muzzle/body, sprite and positive damage.
TOWER PASS | BG3 magic Lv1
TOWER PASS | BG3 magic Lv2
TOWER PASS | BG3 rock Lv1
TOWER PASS | BG3 rock Lv2
LEVEL SUMMARY | BG3 issues=6
=== Level04 ===
WAVES | 10 waves; 169 enemies; 2 routes
POINT | P1 anchor=(-2.21, -1.40, 0.00)
POINT | P2 anchor=(3.76, -0.26, 0.00)
POINT | P3 anchor=(0.62, -3.57, 0.00)
POINT | P4 anchor=(4.75, 2.56, 0.00)
TOWER PASS | BG4 arrow Lv1
TOWER PASS | BG4 arrow Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG4/Tower_BG4_barracks_Lv1.prefab | Tower requires enabled prefab, child Muzzle/body, sprite and positive damage.
TOWER PASS | BG4 barracks Lv2
MISSING/INVALID | Assets/_GAME/Prefabs/BG4/Tower_BG4_magic_Lv1.prefab | Tower requires enabled prefab, child Muzzle/body, sprite and positive damage.
TOWER PASS | BG4 magic Lv2
TOWER PASS | BG4 rock Lv1
TOWER PASS | BG4 rock Lv2
LEVEL SUMMARY | BG4 issues=2
TOTAL | issues=20; serialized objects scanned=2288; dependency paths=1532

```


## Đã sửa theo yêu cầu tiếp theo

Đã khôi phục8ôthamchiếubắtbuộc nêu trên;24/24cấpthápqua validation. Chi tiết và kết quảPlayMode mới: Docs/LEVEL_PATH_MAGIC_BARRACKS_FIX.md. 12data-mismatchmẫuBG2giữnguyên,runtimevẫngánđúngdatalevel.
