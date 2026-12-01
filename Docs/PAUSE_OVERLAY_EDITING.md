# Chỉnh Pause trong Hierarchy

Prefab: `Assets/_GAME/Prefabs/UI/PauseOverlay.prefab`. Mỗi Level01–04 có một instance `LevelHUD/Pause Overlay`, được GameGuiCoordinator tham chiếu qua ô Pause Overlay. Giao diện này không còn được TdGuiScreen dựng lại khi bấmPause.

## Cách chỉnh chung

1. Dừng Play. Nhấp đúp prefab PauseOverlay hoặc chọn menu `DATN > UI > Open Pause Overlay Prefab`.
2. Trong Hierarchy mở `Pause Overlay > GUI Page`.
3. Chọn Board/Shade/Left Rope/Right Rope/Header; chỉnh RectTransform, Image, Text.
4. Chọn Resume/Settings/Restart/Levels/Close để chỉnh nút. Chữ nằm ở Caption của từng nút.
5. Lưu prefab (Ctrl+S hoặc Auto Save). Tất cả level dùng prefab này sẽ nhận thay đổi.

Các nút có tham chiếu serialized rõ ràng trên PauseOverlayView; có thể đổi tên, di chuyển, thay ảnh/chữ mà không đổi hành vi. Nếu xóa rồi tạo nút khác, kéo nút mới vào ô tương ứng trên PauseOverlayView. Không cần thêm OnClick trong Inspector; code đăng ký/hủy đúng vòng đời.

## Chỉnh trực tiếp trong scene

Mở scene, tìm `LevelHUD > Pause Overlay` (mặc định inactive). Khi chưa Play có thể bật checkboxActive để xem và chỉnh. Muốn dùng chung thay đổi, dùng Overrides > Apply vào prefab; chỉSaveScene sẽ là override riêng màn đó. Khi bắt đầu Play, coordinator luôn ẩn overlay để tránh việc bật preview làm game mở sẵn Pause. PauseRootShow/Hide chỉ thay trạng thái hiển thị, không ghi lại layout, sprite hoặc chữ.

Runtime: PauseOverlayView quản lý refs và callback; GameGuiCoordinator quản lý Pause/Resume/Settings/Restart/Levels. Settings/Help/Difficulty hiện cũng có prefab riêng; TdGuiScreen chỉ điều khiển control, không dựng lại layout đã lưu. Xem Docs/ALL_UI_PREFABS.md. Không thay giá, dữ liệu chiến đấu hoặc layout bản đồ.

Đã kiểm tra PlayMode ởLevel01–04 bằng pointerClickButton: khởiđầuẩn,Pause/Close/Resume2x,SettingsClosequaylạiPausekhôngResume,Restartđúng1session/về1x,3lầnbật/tắt,LevelSelectđềuPASS;khôngcóTdGuiScreenPausephátsinh. Khôi phụcprofile/background sau thử, mởsẵnPrefabđểchỉnh. Compilekhônglỗi. ChưaWindowsbuild. Khôngcommit/push.

```text

Level01: authored prefab start hidden, Pause/Close/Resume at2x, Settings-return, Restart exactly once, 3 reopen cycles PASS
Level01: Pause -> Level Select UI PASS
Level02: authored prefab start hidden, Pause/Close/Resume at2x, Settings-return, Restart exactly once, 3 reopen cycles PASS
Level02: Pause -> Level Select UI PASS
Level03: authored prefab start hidden, Pause/Close/Resume at2x, Settings-return, Restart exactly once, 3 reopen cycles PASS
Level03: Pause -> Level Select UI PASS
Level04: authored prefab start hidden, Pause/Close/Resume at2x, Settings-return, Restart exactly once, 3 reopen cycles PASS
Level04: Pause -> Level Select UI PASS
```
