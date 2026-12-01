# Liên kết scene và UI Lv3/Lv4 — 01/12/2026

Đã kiểm tra cấu hình và thử bằng pointerClick UI event trong Unity. Các liên kết đã được gắn sẵn, không cần tạo scene/Canvas hoặc sửa lại cấu hình gameplay:

- Level03.unity dùng Systems/catalog/data BG3, Level04.unity dùng BG4.
- Cả hai scene được bật trong EditorBuildSettings. Slot3 và slot4 LevelsMenu trỏ Level03/Level04.
- MainMenu Play → Levels → slot3/4 → Difficulty → chọnNormal → đúngscene.
- Giữmởkhóa tiếntrình: thắngLevel02 mởLevel03, thắngLevel03 mởLevel04; không bậtunlockedcứng trongscene.
- Gameplay có GameGuiCoordinator/HUD/theme,Settings/Help/Pause/Resume/Restart,Victory/Defeat,Retry/LevelSelect và ghi sao.
- VictoryLevel03 Next → Difficulty với PendingLevel04. VictoryLevel04 Next disabled/CAMPAIGN COMPLETE vì khôngcóLevel05.

Fixture tạm AwardLevel02 đểmởslot3, dùngMarkVictory/ForceDefeat kiểmtraUI kếtquả, không chạy10wave thật. ProfilevàrunInBackground được khôiphục,trởLevels (scene banđầu);không ghi fixture tiếntrình vào hồsơcuối. Compilekhônglỗi. ChưaWindowsbuild. Khôngcommit/push.

```text

MainMenu Play UI -> Levels
Levels slot3 UI -> Difficulty; progression unlock works
Level03 loaded own data, 120 gold/20 lives PASS
Level03 Pause/Resume UI PASS
Level03 Settings/Help UI open/close PASS
Level03 Restart/Defeat Retry UI PASS
Level03 Victory 3 stars -> Next -> Difficulty(Level04) PASS
Level04 loaded own data, 120 gold/20 lives PASS
Level04 Pause/Resume UI PASS
Level04 Settings/Help UI open/close PASS
Level04 Restart/Defeat Retry UI PASS
Level04 Victory/Campaign end/Level Select UI PASS
Levels slot4 UI -> Difficulty PASS
Slot4 -> Difficulty -> Level04 PASS; profile stars recorded for Level03/04
PASS; temporary progress fixtures will be restored
```
