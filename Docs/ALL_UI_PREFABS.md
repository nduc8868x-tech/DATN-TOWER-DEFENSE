# UI prefab cho các scene chính — 01/12/2026

Toàn bộ10scene đang dùng giao diện trong game đã có Canvasprefab và instance được nối trong scene. Ba scene thử CombatSandbox, SampleScene và New Scene không cóCanvasUI, giữ nguyên; không thêm giao diện giả hoặc đóng gói lại bản đồ/hệ thống chiến đấu.

## Danh sách để chỉnh

Gốc: `Assets/_GAME/Prefabs/UI`.

| Scene/giao diện | Prefab trong thư mục UI |
|---|---|
| MainMenu | Screens/MainMenuScreen.prefab |
| Levels | Screens/LevelsScreen.prefab |
| Registration | Screens/RegistrationScreen.prefab |
| Settings (scene) | Screens/SettingsScreen.prefab |
| Help (scene) | Screens/HelpScreen.prefab |
| Difficulty | Screens/DifficultyScreen.prefab |
| Level01 | Screens/HUD_Level01.prefab |
| Level02 | Screens/HUD_Level02.prefab |
| Level03 | Screens/HUD_Level03.prefab |
| Level04 | Screens/HUD_Level04.prefab |
| Pause chung | PauseOverlay.prefab (đã có, giữ các chỉnh sửa trước) |
| Settings trong trận | Overlays/SettingsOverlay.prefab |
| Help trong trận | Overlays/HelpOverlay.prefab |
| Thắng | Overlays/VictoryOverlay.prefab |
| Thua | Overlays/DefeatOverlay.prefab |
| Nút Settings/Help trong trận | GameplayLinks.prefab |
| Loading | LoadingOverlay.prefab |

## Cách dùng trong Hierarchy

DừngPlay, nhấpđúp prefab trongProject. Chọn đối tượng trongHierarchy và sửaRectTransform/Image/Text/Button, lưuCtrl+S hoặcAutoSave. Sửa instance trong scene cũng được; dùngOverrides→Apply vào đúngprefab để lưu thayđổi vào nguồn. SửaPause/SettingsOverlay/HelpOverlay/Victory/Defeat/GameplayLinks sẽápdụngcảbốnlevel nếu khôngcóoverride riêng. HUD_Level01–04 riêng theo màn để giữ liênkết và bố cục hiện tại. Không kéo nguyênHUD mànkhácđèlênHUDhiệntại.

TrongHierarchy sceneLevelHUD cósẵnPauseOverlay,SettingsOverlay,HelpOverlay,VictoryGUI,DefeatGUI vàGameplayGUILinks. Cácbảngmặcđịnhinactive: cóthể bậtEditMode đểxem; khiPlay coordinatorẩnpreview vàmởđúngtrạngthái.

StandaloneSettingsScreen/HelpScreen vàSettingsOverlay/HelpOverlay làhai prefab khácnhau (có/không nền riêng). Chọn đúng loại đang muốn sửa.

TextMessage của bảngthắng hỗtrợtoken `{lives}`, `{stars}`, `{ending}`. Bố cục/ảnh/nhãn cốđịnh đọc từprefab; chỉ cácgiátrị động nhưvàng,mạng,sao,âm lượng,progressLoading được code cậpnhật. GameGuiCoordinator.victoryEnding vẫn làlời kết riêng của màn.

TdGuiScreen cóElementbindings serialized (id→Transform), nên đổitên control khônglàm mấtliênkết. Không đổiID điều khiển hoặc xóa thamchiếu khi chỉ sửa layout. Pause/Result/GameplayLinks/Loading córeference nút/ảnh/text rõràng; thay control thì gánlại fieldtươngứng. Không thêmOnClicktrùng nếu code đãbind.

## Tích hợp

Resources/UiPrefabLibrary.asset giữthamchiếu prefab dùng khi cần tạo overlay/loading. GuiNavigation tảiLoadingprefab; GameGuiCoordinator mở/hide result và links prefab; TdGuiScreen không dựng lại layout đãauthored. TấtcảCanvas hiệncó đượcSaveAsPrefabAssetAndConnect, thamchiếu scene hiệncó đượckiểmtra giữnguyên. Thamchiếu HUD sangSystems/Camera/Spline ởscene đượclưudạnginstanceoverride; prefabHUD asset không phải mộtlevel độc lập đầyđủsystems. Không đổiBuildSettings,giá,combat,wave,tháp/quái hayknot bảnđồ.

Công cụEditor `DATN > UI > Install All Editable UI Prefabs` tạo phầnthiếu vànốiCanvas; khôngghiđèprefabnguồn đãcó. RootUI đãconnect sẽđượcgiữnguyên. ĐãbổsungProfileStatusText vàgánLocalProfileForm.status bịnull trướcđó, tránhSave báoNullReference.

## Kiểm tra đã chạy

- Audit sauchuyển:4482serializedobjects/1547dependencypaths,24/24cấp tháp hợp lệ; BG3/BG4 khôngcóissue bắtbuộc. 12mismatch datamẫuBG2 cũ vẫn được runtimeghiđèđúngdataBG2,khôngphảimissing.
- UI pointerclick MainMenu→Settings/Help/Registration/Levels vàđóng/quaylại; formkiểmtra tênrỗng vàsavehồsơfixture; Loadingprefab trênmọichuyểnscene đềuPASS. Đãsửa lỗiStatus vàthửlại khôngcóNullReference mới.
- UI Levels slot3/4→Difficulty→đúngLevel03/04; Pause/Resume,Settings/Help,Restart/Retry,Victorysao/Next→Lv4,CampaignComplete/LevelSelectPASS.
- PauseUI4màn:2xPause/Close/Resume,SettingsreturnkhôngResume,Restart1session/về1x,3reopencycles,LevelSelectPASS.
- Compilekhônglỗi,gitdiffcheckkhônglỗitrắngcuốidòng. Hồsơ vàrunInBackground được khôiphục saufixture. ChưaWindowsbuild hoặcchạylạitoànwave; Victory/Defeat dùngfixture đểkiểmtraUI.
- Khôngcommit/push. Giữtoànbộthayđổichưacommitkhác.

## Log setup

```text
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/MainMenuScreen.prefab; object refs preserved=71; explicit overrides restored=0
SCENE PASS | MainMenu
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/LevelsScreen.prefab; object refs preserved=186; explicit overrides restored=0
SCENE PASS | Levels
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/RegistrationScreen.prefab; object refs preserved=99; explicit overrides restored=0
SCENE PASS | Registration
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/SettingsScreen.prefab; object refs preserved=92; explicit overrides restored=0
SCENE PASS | Settings
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/HelpScreen.prefab; object refs preserved=42; explicit overrides restored=0
SCENE PASS | Help
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/DifficultyScreen.prefab; object refs preserved=45; explicit overrides restored=0
SCENE PASS | Difficulty
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/HUD_Level01.prefab; object refs preserved=461; explicit overrides restored=0
SCENE PASS | Level01
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/HUD_Level02.prefab; object refs preserved=487; explicit overrides restored=0
SCENE PASS | Level02
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/HUD_Level03.prefab; object refs preserved=487; explicit overrides restored=0
SCENE PASS | Level03
CONNECTED | Assets/_GAME/Prefabs/UI/Screens/HUD_Level04.prefab; object refs preserved=487; explicit overrides restored=0
SCENE PASS | Level04
PASS: 10 production scene canvases connected; overlays/loading authored; gameplay reference audit completed

```

## Log thử menu cuối

```text

MainMenu -> Settings prefab; volume control UI PASS
Help prefab UI PASS
Registration prefab input/save UI PASS (temporary fixture profile)
MainMenu -> Levels prefab PASS
Close/back navigation PASS; authored Loading prefab exercised on all transitions
PASS
```

## Log thử điều hướng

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

## Log thử Pause sau chuyển HUD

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


## Đồng bộ SettingsOverlay theo SettingsScreen — 01/12/2026

Đã sao chép bố cục/style hiện tại từ Screens/SettingsScreen sang Overlays/SettingsOverlay:20RectTransform vàstyle,thêmBoard(1),giữGUIDrootvà17controlbindings. Đồngbộanchor,pivot,position,size,scale,rotation,siblingorder,active,Image/Text/Outline/Buttonstyle;khôngđổibehaviorSlider/Button. Backgroundfullscene bịloạibỏ,Statuskhôngcòntrongsource đượcẩnthayvìxóađểgiữreference. Overlaymode vẫntrue;SettingsScreenkhôngbịsửa. Menu DATN/UI/Copy SettingsScreen Layout To Overlay dùngđểđồngbộlại khi cần (khôngtựsyncmỗilầnchỉnhsource).

TestPlayMode:13controlRects tronginstanceLv4khớpsource,sliderMusic/Sound,toggle,Quality+/−đềuPASS;Settingsđóngtừgameplaykhôiphục2x,đóngtừPausequaylạiPause0,rồiResume2x. Profile,qualityvàbackgroundđãkhôiphục;đãmởSettingsOverlayprefabđểchỉnh. Khôngcommit/push.

```text
PASS: 20 RectTransforms/styles match SettingsScreen; new decorative objects=1; control references and overlay mode preserved; standalone Background excluded

13 runtime control rectangles match SettingsScreen; music/sound sliders/toggles and quality +/- UI PASS
Close from gameplay restores2x; Close from Pause returns to Pause at0; Resume restores2x PASS
```
