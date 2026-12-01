# Sửa và thử đường đi, Phép, Lính — 01/12/2026

Đã nối lại8thamchiếu bắtbuộc: Level03 WaveManager route_a→SplineA,route_b→SplineB; LevelFeedback hai route tương ứng; Tower.body trong BG3barracksLv1/Lv2 và BG4barracksLv1/magicLv1. Đồngthời gán BarracksCombat.body cùng rendererBody ở các prefabLính được sửa. DùngUnityEditorAPI;giữ nguyên knot/tangent/transform củaSpline, cảnh, vị tríBuildPoint/BuildAnchor, Muzzle, kíchthước và thôngsốtháp/quái. So sánhJSONSpline trước/sau bằng nhau. Không tự căn lại spline theo ảnh nền.

Audit sau sửa:24/24 cấp tháp qua combatvalidation, BG3/BG4 không cònissue;12mismatch mẫuBG2 vẫn là thamchiếu tồn tại được runtimeInitialize ghiđèđúngdataBG2,không phảiMissing. Không đổi data mẫunày.

PlayMode cảLevel02/03/04: dùng pointerClickUI đểmua/nângPhép tạiP1 vàLính tạiP2;fixturethêm1000vàng đểkiểm tra tínhnăng,không phải kiểm thửcânbằng. Gọiwave sớm rồi dừnglịchspawn trongfixture;quaEnemySpawnServiceTrySpawn/RegisterEnemySpawned/BeginMovement sinh đủ4loạiquái trêncả2tuyến vàxácnhậnProgress tăng (8tổhợpmỗimàn). Lính2đơnvịLv1,3đơnvịLv2; rallyP2 khớpđường với saosốmẫu0.000worldunit. Quan sátMagicProjectile vàmục tiêu bịgiảmHP. Saukiểmtra di chuyển,fixture dừng/quay vị trícácquái đểcôlậpmục tiêu sét;không lưu các vị trífixture vàoasset/scene. Khôi phụcprofile/runInBackground,trởscene gốcLevel04.

Không chạy toàn10wave, không xácnhận từngpixel đường đi khớpảnhnền hoặc chơi tựnhiên cân bằng sau sửa. Compile khônglỗi. Khôngcommit/push.

## Sửa tham chiếu

```text
RESTORED Body | Assets/_GAME/Prefabs/BG3/Tower_BG3_barracks_Lv1.prefab
RESTORED Body | Assets/_GAME/Prefabs/BG3/Tower_BG3_barracks_Lv2.prefab
RESTORED Body | Assets/_GAME/Prefabs/BG4/Tower_BG4_barracks_Lv1.prefab
RESTORED Body | Assets/_GAME/Prefabs/BG4/Tower_BG4_magic_Lv1.prefab
RESTORED Level03 route_a -> Spline A, route_b -> Spline B; warning routes restored; spline geometry unchanged
Re-ran full reference audit

```

## Kết quả Play Mode

```text

Level02 PATH Spline A: knots=14, length=9.99, start=(-9.13, -0.65, 0.00), exit=(-3.18, -5.30, 0.00)
Level02 PATH Spline B: knots=25, length=18.35, start=(9.12, 1.78, 0.00), exit=(-2.88, -5.41, 0.00)
Level02 UI build Magic/Barracks Lv1 PASS; 8 role/route spawn combinations PASS
Level02 movement on both routes PASS; 2 soldiers; rally-to-route distance=0.000
Level02 MagicProjectile observed and target damaged PASS
Level02 UI upgrade Magic/Barracks Lv2 PASS; 3 soldiers PASS
Level03 PATH Spline A: knots=21, length=22.90, start=(9.46, 1.26, 0.00), exit=(-9.20, 3.85, 0.00)
Level03 PATH Spline B: knots=19, length=20.35, start=(6.28, -5.25, 0.00), exit=(-9.18, 3.61, 0.00)
Level03 UI build Magic/Barracks Lv1 PASS; 8 role/route spawn combinations PASS
Level03 movement on both routes PASS; 2 soldiers; rally-to-route distance=0.000
Level03 MagicProjectile observed and target damaged PASS
Level03 UI upgrade Magic/Barracks Lv2 PASS; 3 soldiers PASS
Level04 PATH Spline A: knots=15, length=15.93, start=(-9.18, -2.73, 0.00), exit=(-1.27, -5.28, 0.00)
Level04 PATH Spline B: knots=15, length=15.52, start=(9.17, 0.73, 0.00), exit=(-1.27, -5.28, 0.00)
Level04 UI build Magic/Barracks Lv1 PASS; 8 role/route spawn combinations PASS
Level04 movement on both routes PASS; 2 soldiers; rally-to-route distance=0.000
Level04 MagicProjectile observed and target damaged PASS
Level04 UI upgrade Magic/Barracks Lv2 PASS; 3 soldiers PASS
```
