# DATN Tower Defense — ngữ cảnh dự án và hướng dẫn làm level tiếp theo

## Một phiên đăng nhập online trên mỗi tài khoản — 14/12/2026

Unity chỉ vào game sau khi PostgreSQL cấp phiên cho JWT Supabase. Đăng nhập cùng email ở máy khác báo đang sử dụng, không làm mất phiên đang chơi. Gia hạn mỗi 20 giây, hết hạn sau 90 giây nếu mất kết nối. Auth logout dùng phạm vi local. Migration `202612140006_single_game_session.sql` kiểm tra phiên trên Data API. Edge Function VNPAY dùng phiên đã được game cấp cho các yêu cầu từ người chơi. Luồng OTP khôi phục dùng token riêng. Đã kiểm tra biên dịch C# và migration với PostgreSQL cục bộ. Build Windows thành công tại `../Builds/Windows-Single-Session/TowerDefense.exe`. Đã chạy migration trên project Supabase `DATN Tower Defense` qua SQL Editor ngày 14/12/2026, xác nhận bảng phiên bật RLS, cả năm hàm SQL đã có và PostgREST đã cấu hình hook. Đã deploy lại `vnpay-topup` với kiểm tra phiên game qua Dashboard. Hậu kiểm API thật: catalog công khai trả 200, claim phiên và xem trạng thái VNPAY không đăng nhập đều trả 401. Chưa thử hai máy hoặc thực hiện giao dịch VNPAY.

## HUD phó bản tiếng Việt — 14/12/2026

Căn cùng hàng và cách đều năm nút Hướng dẫn, Cài đặt, Tạm dừng, Tốc độ và Chơi lại trong HUD Level01–09. Nút Tạm dừng đổi thành Tiếp tục khi trận dừng. Việt hóa bảng Tạm dừng, Hướng dẫn và Cài đặt trong trận, dùng chữ Unity trên bảng gỗ cho các tiêu đề trước đây nằm trong ảnh. Kiểm tra nhập prefab bằng Unity 6000.3.11f1 đã qua cả chín màn. Build Windows 64-bit thành công ở `../Builds/Windows-HUD-VI/TowerDefense.exe`.

## Đăng xuất từ Cài đặt — 14/12/2026

Nút Đăng xuất của `TdGuiScreen` xóa phiên đăng nhập và điều hướng thẳng tới `MainMenu`; nút đóng Cài đặt vẫn quay về màn gọi như trước. `MainMenuAuthUi` hiển thị bảng tên là “Đăng nhập” khi đã đăng xuất. Chưa chạy kiểm thử Play Mode hoặc build Windows cho thay đổi này.

## Đăng nhập bản Windows — 14/12/2026

`SupabaseAuthClient.LocalDemoEnabled` nay tôn trọng `enableLocalDemo` kể cả khi Supabase đã cấu hình, để tài khoản thử `admin / 123456` hoạt động trong bản build thử. Lỗi `invalid_credentials` và `email_not_confirmed` được diễn giải bằng tiếng Việt. Thay đổi này thực hiện sau bản `Builds/Windows/TowerDefense.exe` trước đó; cần build lại để có trong EXE. Chưa kiểm thử runtime bản build mới.

## Bản Windows thử nghiệm — 14/12/2026

Build Windows 64-bit thành công bằng Unity 6000.3.11f1 sau khi đóng Editor để giải phóng bộ nhớ. Bản chạy ở `E:/DATN-TOWER-DEFENSE-main/Builds/Windows/TowerDefense.exe`, thư mục đi kèm `TowerDefense_Data`; build log ghi `Build Finished, Result: Success`. Lượt build từ Editor trước đó thất bại vì bộ nhớ ảo quá thấp. Đã chạy thử player ở chế độ không đồ họa để xác nhận khởi động engine, chưa kiểm tra thao tác giao diện trong bản exe. Các tệp project bị Unity tự serialize khi build đã được khôi phục về trạng thái trước build.

## MainMenu: nút Play khi chưa đăng nhập — 14/12/2026

Nút tam giác Play và biển Đăng nhập cùng mở form đăng nhập khi chưa có phiên. Sau khi đăng nhập, Play tiếp tục vào CommandCamp như trước. Chặn điều hướng tại `MenuSceneLink`, gọi form dùng chung trong `MainMenuAuthUi`; không sửa scene hoặc prefab và không đổi bố cục.

## Nạp VNPAY Sandbox — 14/12/2026

Đơn Sandbox gói 20.000 đ đã được người dùng xác nhận cộng ví trong Unity. Đã thêm nút Lưu ảnh QR (PNG trong Pictures/DATN Tower Defense), đồng hồ theo hạn đơn do Supabase trả và migration đặt hạn mặc định 2 phút cho đơn mới. Migration thời hạn cần chạy trên Supabase đang dùng.

Popup QR bỏ dòng hướng dẫn quét và thay nút Mở VNPAY bằng Hủy đơn có xác nhận. Hủy đơn cần migration `202612140005_vnpay_cancel_topup.sql` và deploy lại Edge Function. IPN hợp lệ của giao dịch đã thực hiện vẫn có thể được ghi nhận sau khi hủy trong Shop.

Unity đã nối các gói 20.000/50.000/100.000/200.000/500.000 đ (100/250/500/1.000/2.500 kim cương) từ nút `+` vào Edge Function `vnpay-topup`. Đăng nhập Supabase, chọn và xác nhận gói để hiện QR mở checkout của đúng đơn. Client tự kiểm tra trạng thái và tải lại ví khi đơn được cộng. Backend kiểm tra chữ ký IPN hoặc `querydr`, đối chiếu đơn, giá và mã giao dịch, rồi cập nhật ví cùng ledger trong một transaction. Shop không cấu hình Supabase vẫn có bản mô phỏng. Đã kiểm tra C# và chạy Edge handler với PostgreSQL cục bộ cùng cổng giả lập qua các ca năm gói, quyền sở hữu, IPN lặp, giao dịch trùng, callback sai, rollback, đối soát và hủy. Chưa áp migration, deploy, đăng ký merchant IPN hoặc chạy giao dịch Sandbox trên Supabase thật. Xem [cấu hình VNPAY Sandbox](Docs/VNPAY_SANDBOX_SETUP.md).

## Kế hoạch cơ sở dữ liệu toàn game — 11/12/2026

Supabase DB rollout: migration `202612110001_profiles.sql` và `202612120002_game_data.sql` đã chạy thành công trong SQL Editor ngày 12/12/2026. Schema gồm profile, ví/ledger/shop, campaign, ranked, bạn bè/chat/presence/live content với RLS; Unity đã nối Auth/profile/avatar/name, cloud PvE history, shop RPC, chat world/direct và load friends. Ranked result vẫn bị khóa với service role đến khi có server authority xác thực Photon. Auth cần email OTP/SMTP runtime test; tokens chỉ giữ trong bộ nhớ. `admin / 123456` chỉ là local preview khi Supabase chưa cấu hình, không có seed production. Chưa chạy Unity Play Mode/build xác nhận luồng DB. Chi tiết: `Docs/SUPABASE_SETUP.md`, `Docs/DB_IMPLEMENTATION_PLAN.md`.

## Photon Fusion cho đấu hạng online — 11/12/2026

`RankedSession` đã chuyển matchmaking và phòng riêng từ TCP Loopback sang Photon Fusion 2: tìm trận 1v1 dùng `AutoHostOrClient`, `PlayerCount=2` và session properties lọc theo nhóm Elo/phiên bản; phòng riêng dùng session ẩn có mã 5 số. JSON handshake/lệnh/state trận hiện được chuyển bằng Fusion Reliable Data. Giữ host mô phỏng `RankedRules` để hai bên dùng cùng trạng thái và không đổi scene/layout. Runner tồn tại qua Lobby → RankedBattle và shutdown khi hủy/rời trận. UI phòng đấu ghi rõ kết nối Photon. Biên dịch Assembly-CSharp bằng Roslyn với response file của Unity: 0 lỗi, 1 cảnh báo API `SimulationMessagePtr` obsolete do callback Fusion bắt buộc. Cần chạy Unity Play Mode với hai client/máy để xác nhận ghép trận, phòng mã, accept/decline, đồng bộ state, disconnect và back; chưa kiểm tra runtime trong lượt sửa này do Unity Editor chưa chạy. Xếp hạng và kết quả hiện vẫn lưu cục bộ, chưa có backend xác thực, chống gian lận hay lưu Elo server-side. App ID/Fusion Hub settings do người dùng import/tạo sẵn.

## Kết quả online 1v1 — 11/12/2026

`RankedBattleUi` dùng kết quả thắng/thua hai cột từ trận xếp hạng: tên và Elo mỗi bên, số tháp xây, máu nhà, thời lượng thực tế. Nền mờ là chính chiến trường lúc trận kết thúc (terrain/tower đang hiển thị), không dùng MainMenu. Khung gỗ, nút lấy từ `TdGuiTheme` (`win/table`, `failed/table`, `shop/button_empty`); chỉ một nút VỀ SẢNH gọi `RankedSession.ReturnToLobby`. Hộp xác nhận rời trận cũ giữ nguyên. Không thêm chỉ số quái hạ/sát thương vì `RankedState` chưa lưu các số đó. Kiểm tra biên dịch C# 0 lỗi bằng .NET Framework 4.8; chưa chạy Play Mode Unity trong tác vụ này.

## MainMenu authentication UI — 11/12/2026

MainMenu dùng bảng tên gỗ hiện có làm nút Đăng nhập khi chưa đăng nhập; sau login hiện tên chỉ huy. `MainMenuAuthUi` tạo overlay lúc chạy, giữ nguyên bố cục scene đã căn. Auth dùng Supabase REST email, OTP, recover/reset, logout; local `admin / 123456` chỉ còn nếu chưa có project config. `SupabaseAuthClient` giữ JWT trong RAM; chưa có secure persistence. Không chỉnh MainMenu.unity.

Cập nhật: 06/12/2026. Đọc file này trước khi tiếp tục dự án; đối chiếu scene/code vì người dùng có thể đã chỉnh thêm. Đây là tài liệu lưu trong repo, không phải cam kết bộ nhớ tự động giữa các cuộc trò chuyện.

## Shop trong Unity — 10/12/2026
 
## Doanh trại chỉ huy — 10/12/2026

11/12: tích hợp chat/Bạn bè mờ đã duyệt bằng CampSocial.prefab, chỉ tắt Welcome và Friends0/1/2 cũ. Đối chiếu217component khác trước/sau giống hệt serialized; giữ ảnh/màu/vị trí/kích thước cụm phải, tiền tệ, Tấn công và nền. Bảng bạn bè nhỏ mở rộng và ẩn cả hai thanh thu gọn, clickngoài/X thu lại. 8bạn mẫu từ avatar assetgame, danh sách cuộn;3tab Thế giới/Bạn bè/Tin riêng, iconchat chọn đúngngười. Tin gửi thử tách theoWorld/người nhận, chỉtrongphiên; chưa cóbackend. Start khôngbuildlayout. CampChatGlyph cầnCanvasRenderer; prefab đã bổ sung và RequireComponent bảo vệ. CampSocialAcceptance kiểmtra pointerraycast, mở/đóng/cuộn/chuyểnngười/gửithử/táchtin và giữRectTransform phầnkhác. Xem Docs/CAMP_SOCIAL_UI.md và Docs/Validation/camp-social-preservation.txt.

Prototype menu Unity: DATN/Prototype/Menu scenes mở MenuPrototypeWindow chạy toàn luồng hoặc16scene menu sẵn có. Dùng playModeStartScene tạm, khôi phục sauStop, không lưu scene đang chỉnh. MenuPrototypeContext chỉ editor đặt ngữ cảnh khi mở riêng màn. MainMenu Play (MenuSceneLink targetModeSelect) vàoCommandCamp; Attack vàoModeSelect. GuiNavigation.MenuHome giữ sảnh gốc quaDifficulty, CampaignReturnScene giữ đườngBack từCampaignMap. News/AboutUs vàShop/Profile dùng đúng nguồn mở, ModeSelect Back vềsảnh gốc. Không chỉnh layout/asset/scene. Kiểm thử43actions PASS, khôi phụcPlayerPrefs người chơi/shop/tên, giữ MainMenu unsaved và hashscene. Chi tiết Docs/MENU_PROTOTYPE.md, Docs/Validation/menu-prototype-tests.txt. Chưa giả lập thư/bạn bè/nhiệm vụ hoặc thanh toán/ghép trận; dùng chức năng sẵn có.

Nền doanh trại chuyển sang prefab môi trường tách lớp: `Camp Layout/Camp Environment`, prefab tổng tại `Assets/_GAME/Prefabs/UI/CommandCamp/CampEnvironment.prefab`. Lều, tháp canh, bàn bản đồ, thùng gỗ, thùng tròn, bếp lửa, cờ, cây và ba đoạn hàng rào là các nested prefab riêng; Image tắt raycast, pivot chân dưới giữa. Terrain sạch không có đồ vật in sẵn; ảnh Background cũ tắt trong scene, vẫn giữ file. Source PNG/atlas alpha trong Art/UI/CommandCamp/Modular, CampSprites.asset giữ các slice; atlas chia theo gutter thực, không chia đều ba cột vì dây lều vượt mốc1/3. HUD đã kiểm tra không đổi transform khi lắp nền mới. Xem Docs/COMMAND_CAMP_PREFABS.md và ảnh command-camp-modular.png.

Hậu kiểm kéo prefab: CommandCampPrefabAcceptance đã dịch riêng21instance trên bản sao preview, chụp từng lượt và xác minh ảnh render thay đổi; ảnh99-all-props-moved-away cho thấy nền đất/cỏ sạch, không hình đồ vật cũ. Play thật đối chiếu tất cả RectTransform dưới Camp Layout (position/sizeDelta/localScale/rotation/anchors/pivot) với scene trước Play: PASS. Clone trước Start được đổi vị trí/kích thước/tỉ lệ toàn bộ21props: PASS sau5frame. Stop khôi phục nguyên bố cục; SHA256CommandCamp vẫn CEE4D1605634F9B1E9DEF884E625564F7F618DD5E9D591F83AE901F0A9423760. Test không lưu scene/prefab và trả về MainMenu đang mở có chỉnh sửa chưa lưu. Ảnh/report: Docs/Validation/CampPrefabDrag/.

Cụm phải đã căn trên scene đang mở, giữ các sửa đổi người dùng: News 300×76, Shop 300×120; Quests/Inventory 144×72, khe ngang/dọc 12, mép phải x770 trên layout1600×900. Shop chữ44, Tin tức34, hai nút phụ26; Tấn công giữ nguyên. Ảnh Unity: Docs/Validation/command-camp-corner.png. Editor CommandCampCornerLayout chỉ chạy theo request hoặc executeMethod, không tự áp layout khi Play.

CommandCampUi.Start chỉ nối hành vi và cập nhật tên/số dư, không gọi Build/Polish khi Play. Polish chỉ dùng lúc authoring trong Editor; không ghi đè kích thước nút, icon, vị trí hay bố cục người dùng đã chỉnh trong scene/prefab.

Sửa NullReference Start do scene đã bỏ Player Name: nhãn tên là tùy chọn, cập nhật số dư độc lập. Avatar mới tên Profile Button được nối vào CommanderProfile (prefab cũ dùng Profile). Thiếu nút báo đúng đường dẫn thay vì làm dừng toàn bộ binding. CommandCampBindingCheck chạy batch Play Mode trên scene thật, kiểm tra Start, Mail/Close và giữ nguyên RectTransform Attack; không lưu scene.

Các nút có scene đích mở trực tiếp: Tấn công→ModeSelect, Hồ sơ→CommanderProfile, Tin tức→News, Cài đặt→Settings, Shop→Shop. Túi đồ/Tháp/Quái mở thẳng Shop ở tab 2/1/0; dấu + mở Shop kèm popup nạp thử. Không còn bước xác nhận trung gian cho các mục này. Hồ sơ và Shop quay về CommandCamp khi vào từ sảnh này. Thư/Sự kiện/Bạn bè/Nhiệm vụ chưa có scene riêng nên giữ thông báo.

Scene mới CommandCamp.unity và prefab CommandCampScreen.prefab theo bố cục doanh trại đã duyệt. Không có nút Chế độ; TẤN CÔNG kích thước 540×108 mở ModeSelect. Shop/Hồ sơ/Tin tức nối scene hiện có; Settings mở overlay; mục chưa có chức năng hiện thông báo. Túi đồ/Tháp/Quái dẫn vào danh mục tương ứng trong Shop. Đây là scene riêng, chưa thay MainMenu mặc định. Background PNG sạch không có chữ/nút ở Art/UI/CommandCamp/background.png, tạo từ ảnh concept bằng imagegen với prompt bỏ toàn bộ HUD, giữ sân đất/lều/hàng rào/cờ/bàn bản đồ/tháp canh/thùng gỗ/bếp lửa và nét 2D phẳng. Các nút là UGUI độc lập, dấu + không có khung.

Popup xác nhận/thông báo dùng khung 500×300, tiêu đề/nội dung/hàng nút căn theo khung nhỏ. Riêng màn chọn ba gói nạp giữ 900×550 để đủ chỗ. ShowModal chọn layout mỗi lần mở, tránh giữ kích thước màn gói nạp khi trở về xác nhận.

Nút nạp ở cạnh số kim cương chỉ hiển thị dấu +, không có khung. Giữ vùng bấm trong suốt 40×43 và callback nạp thử; ApplyArtSet bỏ qua nút này để không gắn lại nền.

Sửa StyleTopup lấy Image qua GetComponent<Image>() thay vì Button.image: targetGraphic của nút + là Text nên Button.image trả null. Kiểm tra hồi quy gọi StyleTopup hai lần và bấm nút + mở popup nạp.

Đã tạo scene riêng Assets/_GAME/Scenes/Shop.unity và prefab chỉnh sửa được Assets/_GAME/Prefabs/UI/Screens/ShopScreen.prefab. Nút SHOP thêm vào MainMenu ở dưới Hồ sơ, không đổi các nút cũ. Shop có ba tab, 18 món, nút giá, xác nhận mua, thiếu tiền, trang bị theo slot, số lượng/dùng vật phẩm, nạp thử ba gói và trở về MainMenu. ShopProgress lưu khóa PlayerPrefs DATN.Shop.v1 riêng với vàng trong trận và PlayerProgress.

Theo yêu cầu làm giống ảnh concept, đã tạo thêm asset bằng imagegen ở Assets/_GAME/Art/UI/ShopCustom: bảng gỗ viền đinh tán, title SHOP, atlas UI trống chữ/giá, tiền tệ, điều hướng và sáu sprite skin tháp mới. ShopArtSet.asset lưu các sprite sub-asset cắt theo alpha từ atlas. ShopCatalog.asset chỉnh tên/giá/mô tả/sprite/slot trong Inspector. Người dùng đã yêu cầu đổi tab đầu từ tháp gốc thành SKIN QUÁI và tự tạo art quái mới. Atlas enemy-skin-atlas.png có sáu biến thể Rừng, Đồng, Lửa, Băng, Sét, Độc, tham chiếu phong cách quái hình đầu trụ/chân nhỏ/chĩa của game. ID enemy-skin-01..06 không chuyển quyền sở hữu tháp cũ; dùng chung slot enemy-appearance-default để chỉ trang bị một skin quái mỗi lần. Tab thứ hai là SKIN THÁP, giữ sáu art mới; tab cuối VẬT PHẨM. Font tiêu đề Oswald Bold và nội dung Roboto Bold có sẵn trong dự án. Không dùng ảnh toàn giao diện có chữ cũ làm nền.

ShopAcceptance đã chạy Play Mode bằng pointer-click events: ba tab, chọn 18 món, mua/hủy đúng tiền, không mua lặp, trang bị, dùng, lưu/reload, thiếu tiền, ba gói nạp thử, Back → MainMenu → SHOP → Close, không có runtime error. Test sao lưu/khôi phục khóa Shop. Đã kiểm tra hai hàng thẻ ở trong viewport và chụp ảnh Unity ở Docs/Validation/shop-unity-*.png. Xem Docs/SHOP_UNITY.md về phạm vi và nguồn asset.

Skin mới hiện là sprite trưng bày, chưa có animation/prefab/đạn gameplay. Dùng vật phẩm mới xử lý số lượng kho thử, chưa áp hiệu ứng trận. Nạp chỉ mô phỏng, tắt Allow Test Topup để vô hiệu hóa cấp tiền thử. Chưa build Windows hay nối backend/thanh toán.

## Prototype Shop — 10/12/2026

Giao diện thử ở Docs/shop-option2-interactive.html, chưa tích hợp Unity. Đã bỏ ảnh chụp toàn giao diện làm nền để tránh khung và chữ trùng phía sau. Nền rừng, bảng gỗ, dây treo và header lấy từ asset Shop. Khung thẻ và các nút là phần tử riêng, hình tháp tạm cắt từ ảnh concept. Prototype có ba tab, 18 món, mua bằng hai loại tiền, trang bị, số lượng vật phẩm, dùng, nạp thử, xác nhận, thiếu tiền và đặt lại dữ liệu. Đã dùng Edge headless điều khiển chuột để bấm 18 thẻ và 18 nút giá, trang bị tháp/skin, dùng vật phẩm, ba gói nạp, hủy mua, quay lại/đóng/mở Shop và đặt lại. Các kiểm tra hoàn tất, không có Runtime exception; đã xem ảnh các tab ở 1024 px và ảnh tổng thể ở 1672 px. Bản inline trong chat được tạo từ cùng nguồn qua Temp/build-shop-inline.cjs. Thiết kế vẫn chờ người dùng duyệt.

## Hồ sơ Chỉ huy — 10/12/2026

`CommanderProfile.unity` mở từ icon hiệp sĩ ở góc trên trái của MainMenu. Scene MainMenu đặt News, Help và Settings thành hàng trên bên phải. About Us, Google Plus và VK nằm thẳng cột ở hàng dưới, còn Facebook và Twitter đối xứng ở góc dưới trái. Khoảng cách tâm của các nút liền nhau là 122 đơn vị canvas. Đã xem bố cục trong Game View 16:9.

Hồ sơ có Tổng quan, Lịch sử đấu và Phó bản. Các danh sách dùng ScrollRect với thanh cuộn khi tràn. Tổng sao lấy từ PlayerProgress và Elo lấy từ RankedLadder.

Trong MainMenuScreen, News, About Us, Help và Settings có scale 2/3. Nút Hồ sơ giữ kích thước gốc và dùng viền vàng sáng trên khung avatar có sẵn. Đã đối chiếu bố cục trong Game View 16:9.

Chạm avatar để chọn một trong 10 sprite từ game. Unity Editor và bản Windows có thể chọn ảnh PNG/JPG từ máy. Đổi tên cần xác nhận và có thể đổi lại sau 30 ngày theo giờ UTC; thông báo mở khóa dùng giờ địa phương. Ảnh, tên và tiến độ lưu cục bộ. Lịch sử ghi nhận các lượt hoàn thành sau khi tích hợp, với trận phòng riêng hiển thị riêng và giữ nguyên Elo.

Đã thử Game View 16:9 từ MainMenu. Hai nút ở cột trái mở đúng Hồ sơ và News. Trong hồ sơ đã đổi và lưu avatar Pháp sư, trả lại Hiệp sĩ, mở xác nhận đổi tên rồi hủy, chuyển bộ lọc lịch sử, mở chi tiết Elo và cuộn tới màn 09 để mở điều kiện khóa. Kiểm tra dữ liệu với thư mục thử riêng đã qua ghi kết quả hai chế độ 1v1, nhập lại hồ sơ, giữ Elo khi đổi tên và kiểm tra mốc 30 ngày. Chưa thử hộp chọn ảnh trên bản Windows đóng gói.

## Tên trong game và Đăng xuất — 10/12/2026

Mốc 10/12 khi viết phần này dùng phiên tên cục bộ; kết nối Supabase Auth được bổ sung sau và ghi ở phần trạng thái hiện tại đầu tài liệu. Biển gỗ MainMenuScreen hiện tên chỉ huy, Play mở ModeSelect. SettingsScreen/Overlay có nút đăng xuất; Auth hiện kết thúc phiên Supabase và giữ save tiến trình cục bộ.

Đã kiểm tra Play Mode 16:9. Biển hiện tên thử sau khi tạo phòng riêng, bấm Đăng xuất trong Settings đưa menu về `admim123`, Play mở thẳng ModeSelect, và bản đồ vẫn hiện 3/27 sao. Đã bấm Đăng xuất trong Settings ở Tiền Đồn để kiểm tra bảng đóng và quay lại trận.

## Kiểm thử lưu tiến độ và sảnh 1v1 — 10/12/2026

Kiểm tra thủ công từ MainMenu trong Unity Play Mode. Chơi hết Tiền Đồn ở độ khó Dễ, xây, nâng cấp và bán tháp, thắng sau 6/6 wave với 2 mạng. Bảng kết quả hiện 1 sao của lượt chơi và giữ kỷ lục 2 sao có sẵn. Về bản đồ vẫn thấy tổng 3/27 sao của hồ sơ. Đã mở Registration, vào sảnh 1v1 ở 1000 Elo bậc Đồng, tạo phòng riêng có mã 5 số, bật và hủy sẵn sàng. Nút Tìm trận yêu cầu nhập tên khi để trống. Lượt kiểm thử này dùng một phiên Unity và dừng ở phòng chờ 1v1.

## Scene Bản đồ chiến dịch — 08/12/2026

Mở `Assets/_GAME/Scenes/CampaignMap.unity` trong Unity để chỉnh bản đồ. Scene có nền địa hình dùng vân đất từ các level gameplay, các cụm cảnh quan ghép từ asset của game và 9 cột cờ có biểu tượng tháp nối theo thứ tự Level01–09. Chỉnh vị trí từng cờ trong nhóm Level Markers. Đã thay hai mảng vách đá cắt mép ở tiền đồn bằng đá rời, căn các cụm cây và dung nham dọc bờ và kiểm tra ảnh render trong Unity. CampaignMap dùng PlayerProgress để hiện sao từng màn và tổng tối đa 27 sao. Nút Menu chính gọi GuiNavigation để mở MainMenu. Scene có trong danh sách build. Đã kiểm tra Play Mode với hồ sơ trống, các mốc 1–3 sao và bấm nút về MainMenu. Cờ xám theo điều kiện mở màn trong PlayerProgress. Bấm cờ đã mở tải scene CampaignStageDetails. Ba cuộn giấy Nhiệm vụ, Chiến thuật và Thành tích đổi nội dung trên hồ sơ, dùng ảnh khu vực và tiến độ của màn đang chọn. Nút Bản đồ quay về CampaignMap, nút Vào trận giữ độ khó đã chọn. Sau trận, Pause hoặc bảng kết quả có thể quay về CampaignMap. Đã kiểm tra Play Mode mở scene từ cờ Level02, chuyển qua cả ba tab, kiểm tra chữ của chín màn, quay lại bản đồ và vào Level02. Nút Play của MainMenu mở Difficulty trước. Chọn độ khó lưu vào PlayerProgress, đóng cổng gỗ, tải CampaignMap sau cổng và mở cổng khi bản đồ sẵn sàng. Hiệu ứng cổng dùng ở bước Difficulty → CampaignMap và khi bấm Vào trận trong CampaignStageDetails, mở cổng khi scene đích đã tải. Đã kiểm tra Play Mode cổng che kín khi kích hoạt bản đồ và luồng quay lại dùng loading thường. Cờ đã mở dẫn sang hồ sơ màn rồi vào trận với độ khó đã chọn. Đã kiểm tra chọn Khó từ MainMenu, nút quay lại trong Difficulty, và luồng Levels chọn Dễ vào level trực tiếp.

## Animation mở MainMenu — 08/12/2026

MainMenuScreen dùng MainMenuEntrance cho intro. Logo lớn hơn khoảng 18%, rơi tăng tốc, co giãn tại điểm chạm và nảy hai nhịp thấp dần. Play và hai hàng biểu tượng bắt đầu trượt sau khi logo đứng yên. Khi Play vào vị trí, biển Registration cùng hai dây thả xuống từ sau mép dưới nút Play. Các chuyển động của nhóm nút chạy 2×. Đã kiểm tra Play Mode thứ tự logo, nút Play và biển treo, cùng luồng mở Levels và Registration.

## About Us và News — 09/12/2026

MainMenu có hai icon News và About Us ở góc trên trái, mở News.unity và AboutUs.unity theo thứ tự từ trái sang phải. Điều khiển nhạc và hiệu ứng âm thanh nằm trong Settings. Mỗi scene có ScrollRect dọc, thanh cuộn và nút Menu chính. About Us trình bày giới thiệu đồ án, lối chơi và chiến dịch trên nền giấy, sau đó ghi tên và MSV ba thành viên. News có bản tin cập nhật chiến dịch, thử thách chơi đủ 20 mạng và bài giới thiệu game. Nút Chơi ngay trong News mở Difficulty, hủy quay về News. Nội dung chỉnh trực tiếp trong Content của mỗi bảng. Đã kiểm tra Play Mode mở hai scene từ menu, cuộn bằng con lăn, kéo, dùng thanh cuộn và quay về.

## Đấu trường Công Thủ 1v1 — 09/12/2026

Play ở MainMenu mở ModeSelect. Hai mảng rừng và đầm lầy trượt ngang từ hai mép trong 0,72 giây, khép vào đường chéo và làm sáng mép trong 0,14 giây. Phó bản mở Difficulty với ba thẻ Dễ, Thường, Khó, tỷ lệ máu địch, nút Quay lại và nút xác nhận. Chọn thẻ chỉ đổi lựa chọn, xác nhận mới lưu độ khó rồi mở CampaignMap qua cổng gỗ hoặc mở level đang chờ. Chọn Đấu hạng mở RankedOverview, sau đó nút Đấu hạng mở RankedLobby. RankedOverview và RankedLobby fade in 0,15 giây theo thời gian thực và khóa nút đến hết hiệu ứng. Từ MainMenu, người chơi vào Đấu hạng qua Play → Chọn chế độ.

Đã kiểm tra trong Game View 16:9 từ Play sang Chọn chế độ, vào sảnh và phòng chờ, quay lại qua hai màn, rồi mở Chọn độ khó từ Phó bản. Kiểm tra này dừng ở giao diện.

Bản chỉnh độ khó đã được thử ở Game View 16:9. Chọn Khó đánh dấu thẻ mà vẫn ở màn chọn, Quay lại mở ModeSelect và bỏ lựa chọn chưa xác nhận, Vào bản đồ mở CampaignMap.

Bố cục Chọn độ khó được lưu trong DifficultyScreen.prefab dưới Difficulty Controller → GUI Page. Mở Difficulty.unity ở Edit Mode để xem và chỉnh các thẻ. Khi chạy, script đọc các nút từ prefab, chọn độ khó đã lưu và đổi nhãn xác nhận theo đích.

Bố cục hiện tại dùng một bảng gỗ viền sắt với ba hàng Dễ, Thường, Khó. Ở chân bảng, Quay lại nằm ở góc dưới trái và nút xác nhận nằm ở góc dưới phải.

Sảnh RankedOverview có huy hiệu theo Elo với các bậc Đồng, Bạc, Vàng, Bạch Kim, Kim Cương và Huyền Thoại (ngưỡng 1100/1250/1400/1550/1750). Bấm huy hiệu mở bảng Bậc đấu hạng ngay trên sảnh. Bảng mở ở hạng hiện tại, có nút trái/phải để xem huy hiệu và khoảng Elo từng bậc. Nền trưng bày chuyển màu theo bậc đang xem, với cường độ quầng sáng và số hạt sáng tăng dần từ Đồng tới Huyền Thoại. Tháp & Lính mở lưới icon hai hàng dùng ảnh lính và icon mua tháp có sẵn, mỗi ô hiện tên và giá. ID phòng chỉ yêu cầu mã 5 số. Tên lấy từ hồ sơ hiện tại; dùng tên Khách khi thiếu tên hoặc trùng tên chủ phòng.

Mở hai phiên trên cùng máy và dùng hai tên khác nhau. Bấm Đấu hạng → Tìm trận ở cả hai phiên để ghép khi chênh tối đa 200 Elo. Cả hai phải chấp nhận trong 12 giây. Khi một người từ chối hoặc không chấp nhận, người còn lại tiếp tục tìm. Với trận riêng, Tạo phòng ID mở giao diện chờ riêng trong RankedLobby, với mã 5 số bấm để sao chép ở góc trên phải. Phiên còn lại nhập mã tại sảnh để vào phòng. Giao diện phòng có chân dung và tên ở ô của người chơi, còn vị trí đối thủ hiện dấu hỏi cho đến khi có người vào. Chủ phòng có thể bấm Sẵn sàng ở góc dưới phải trước khi khách vào. Sau khi bấm, nút hiện Hủy với dòng Đang tìm trận nhỏ bên dưới. Trạng thái tìm trận và bộ đếm chính ở giữa phía trên bắt đầu ở 1 giây. Bấm lại nút này để bỏ sẵn sàng, tắt bộ đếm và ở lại phòng. Khi cả hai người cùng sẵn sàng, bộ đếm tắt và phòng tự chuyển vào trận. Nếu khách rời trước khi bắt đầu, chủ phòng giữ mã và trạng thái sẵn sàng được đặt lại. Trận qua ID không tính Elo. Khi vào RankedBattle, cổng gỗ và bộ luật trận hiện có tiếp tục được dùng. RankedLeaderboard đã đăng ký trong Editor Build Settings.

RankedSession dùng TCP loopback. Phiên chủ phòng chạy luật và tính Elo của trận ghép. Kết quả ghép hạng lưu vào ranked-ladder.json trong thư mục dữ liệu của game và hiển thị cho hai phiên trên cùng máy. Ghép qua Internet và bảng xếp hạng dùng chung giữa nhiều máy cần dịch vụ riêng. Kiểm thử TCP qua hai kết nối đã kiểm tra chấp nhận, từ chối, hết giờ, chênh Elo, ghi kết quả xếp hạng và trận ID không đổi Elo.

RankedRules chạy 10 nhịp/giây. Hai bên có 20 máu, 120 vàng, 40/60 năng lượng. Cho xây trong 20 giây đầu. Vàng mua và nâng tháp hoặc nâng trại 80 vàng để tăng kho lên 80 năng lượng. Lính thường, nhanh và giáp tốn lần lượt 16, 22, 28 năng lượng. Khi xuất quân có 2 giây báo trước. Bấm vào nhóm của mình đang hành quân, trước ngã ba, để đổi tuyến một lần với 8 năng lượng và 1,5 giây báo trước. Từ 4:30 hồi 7 năng lượng/giây. Từ 5:30 quân vượt tháp gây 2 sát thương mỗi lính. Hết 7 phút so máu nhà, bằng nhau thì hòa.

RankedBattle có một sân chung đối xứng trái/phải, dùng nền RankedSwampArena.png ghép từ layer gốc của Đầm Lầy Độc và 12 bệ xây đối xứng. Mỗi phiên nhìn nhà mình ở trái và nhà địch ở phải, nền map và vị trí vật thể xoay theo người xem. Chỉ bệ xây trên sân nhà nhận thao tác. Khi tháp địch đã xây thì hiện hình tháp đối với cả hai bên. Quân xuất phát từ căn cứ mình, rẽ sang nhánh A hoặc B, đi qua đường giữa cạnh cây cổ thụ rồi tiến tới căn cứ đối thủ. RankedField định nghĩa đường đi và bệ theo tọa độ nền. Xếp tài nguyên, máu và nút điều quân trên cùng màn hình. Tháp bắn quân đã vượt nửa sân trong tầm, và hai phiên dùng chung trạng thái đạn do máy chủ phòng gửi. Dùng cùng một phiên bản game để kết nối.

Kiểm tra mã 1v1 bằng Roslyn với thư viện Unity và mô phỏng luật: hai hướng dùng chung đường, 12 bệ có vị trí đối xứng, cả hai phía gửi và đổi tuyến, cùng loại quân và cách đặt tháp cho cùng thời điểm bắn.

Build Windows và smoke test trên hai phiên đã qua tạo/vào phòng, hiển thị cả hai nửa sân, bấm bệ bên mình để xây, nâng trại, gửi quân, đổi tuyến và tháp bắn. Hai phiên dừng ở đầu trận.

HUD 1v1 đã duyệt có minimap góc trên trái, điểm máu và đồng hồ ở giữa, vàng và nâng trại ở dưới trái, ba nút lính ở dưới phải. Kéo cờ nhà lên hoặc xuống để chốt nhánh. Vệt sáng chỉ hiện khi kéo, mũi chỉ nhánh hiện sau khi thả. Bấm búa để mở đúng BuildMenu của HUD_Level08, chọn một trong ba tháp rồi bấm tick để xác nhận. Chân tháp gắn tại tọa độ bệ, hình tháp đọc các SpriteRenderer trong prefab BG8. Đội lính của đối thủ hiển thị như vật thể chiến đấu, đội lính của mình chỉ nhận bấm đổi tuyến khi còn đủ điều kiện.

Đã build Windows và kiểm thử giao diện mới bằng hai phiên localhost. Kiểm tra búa chỉ hiện bên sân nhà, lần bấm đầu chỉ chọn tháp, lần xác nhận mới xây, hình tháp gắn đúng bệ, kéo hai hướng khác nhau, nâng trại, gửi lính, đổi nhánh và đồng bộ tháp bắn. Kết quả cả hai phiên PASS.

## Mốc tích hợp và lưu Git — 06/12/2026

Bản cập nhật theo yêu cầu commit/push của người dùng gồm các chỉnh sửa map và đường đi 5–9, điều chỉnh lịch wave tương ứng, combat cung/đá có điểm rơi và bóng, hiệu ứng trúng đòn, trạng thái/tập kết lính, popup xác nhận Restart, prefab/HUD và các chỉnh sửa bố cục hiện có của người dùng. Giữ nhánh `integration/level01-basic-loop`.

Cảnh báo wave: Arrow không tự di chuyển hoặc xoay khi Play. Chỉnh hướng/vị trí Arrow trong prefab HUD của level; vị trí cả cụm trên bản đồ có thể là override trong scene. Không xoay cha IncomingWaveWarning để chỉnh hướng Arrow. Đã kiểm tra16cụm ở9scene, sửa góc cha/override ởLevel08–09. Level07 hiện cửa dưới→Spline A, cửa trên phải→Spline B; tham chiếu LevelFeedback.routeWarningOffsets quyết định tuyến, tên GameObject *_A/*_B cũ không quyết định tuyến. Bấm một icon gọi toàn bộ wave, nên wave có A+B sẽ sinh ở cả hai đường.

Bằng chứng đã lưu: compile/Play Mode UI, snapshot đạn khi nâng cấp, hit/miss và sát thương một lần, Pause/Restart/cleanup, lính/tập kết; Normal2× đủ50wave/858quái ởmap5–9 đều20mạng/3sao, vàng58/82/178/125/171; kiểm tra thực tế icon trên Level07 sinh ởSplineB, icon dưới gọi wave2 A+B đúng cấu hình. Xem Docs/COMBAT_POLISH_IMPLEMENTATION_20261206.md và Docs/Validation/. Chưa Windows build, chưa fullrun lại1–4 hoặc Easy/Hard cho bản combat này. Các ghi chú “chưa commit/push” phía dưới là nhật ký của từng tác vụ trước mốc lưu Git này.

## Combat, tập kết lính và xác nhận Restart — 06/12/2026

Đã tích hợp vào prefab/HUD của Level01–09. Cung dùng `ArrowProjectile`, đá dùng `Projectile_Rock`, cùng `BallisticFlight` (vận tốc ban đầu + trọng lực, điểm rơi cố định sau khi ngắm đón spline). Đá chỉ damage vùng một lần khi chạm đất; cung trượt điểm tiếp xúc không damage từ xa. `HitRequest` có ràng buộc vị trí cho đạn; CombatResolver kiểm tra lại trước khi trừ HP. ShotContext/RockShotContext giữ snapshot, không lấy lại damage từ tháp đã nâng cấp. Phép vẫn dùng MagicProjectile/tia sét và slow cũ.

`GroundShadow` vẽ bóng mặt đất; `EnemyCombatPresentation` dùng renderer thật đang bật (boss không lấy renderer placeholder), bóng dưới chân và Blood/Dust/Sparks khi HP giảm. `CombatHitEffect`/RockImpactEffect chỉ hiển thị, không damage. Cả đạn/bóng/hiệu ứng dùng thời gian gameplay; Pause dừng, Restart dọn ngay qua resolver. Không sửa kinh tế, quota wave hay hình học. Đối chiếu905transform của111prefab không thay vị trí/scale/anchor. CombatSandbox đã nối lại component đạn cung mới.

Khi tích hợp vào `hiep`, các prefab tên đã chỉnh scale 0,5 tiếp tục dùng scale đó với `ArrowProjectile`. Xác định điểm đón bằng thời gian chạy spline hiện tại để tính cả thay đổi tốc độ. Quái có `EnemyCombatPresentation` dùng hiệu ứng của component này. Quái cũ chưa gắn component dùng `EnemyVisualEffects`.

Lính có Idle/Walking/Attacking/Dying; hết mục tiêu phải ngừng đánh. Chọn nhà lính → `TẬP KẾT` → click trong vòng tròn; `BarracksCombat.Rally Move Range=3.5` là phạm vi đặt điểm, không thay Engagement Range. Esc/chuột phải/Pause/Restart hủy thao tác. Upgrade giữ rally và đội lính.

Mọi nút Restart/Retry phải gọi `LevelHUD.RequestRestart()`: popup `RestartConfirmationOverlay` đã gán trong GameGuiCoordinator, UiPrefabLibrary và9HUD. Hủy giữ trạng thái trước đó, kể cả Pause/2× hoặc Victory/Defeat dừng; xác nhận mới reset1×. `LevelHUD.Restart()` vẫn là API reset tức thời cho coordinator sau xác nhận và test; không nối nút UI trực tiếp vào API này.

Play Mode kiểm tra popup qua Button/EventSystem, damage/miss/spatial guard, pause/cleanup, lính/tập kết, hủy phát chờ khi bán, snapshot khi nâng cấp. Fullrun Normal2× map5–9 đủ50wave/858quái, cả5màn20mạng/3sao, vàng58/82/178/125/171;0lỗi runtime. Chưa fullrun lại1–4, Easy/Hard hoặc Windows build cho thay đổi này. Đọc `Docs/COMBAT_POLISH_IMPLEMENTATION_20261206.md` và `Docs/Validation/COMBAT_POLISH_*` để xem cách chỉnh Inspector và bằng chứng; không chạy lại builder level để chỉnh combat.

## Đường mới map 5–9 — 06/12/2026

Người dùng đã sửa spline, điểm xây và thêm các lớp nền. Đã điều chỉnh gameplay trực tiếp trên scene/data hiện có; không dựng lại hình học. Map5 có A/B/C, W1 A → W2 A+B → W3 ba tuyến; map6 thêm nhánh tắt B từ W4, giáp B từ W6, nhanh B từ W7; map7 W1 đi B dài, W2 thêm A ngắn; map8 vào từ phải, ra trái dưới; map9 giữ hai cửa vào mới. Có đủ bindings route_c/map5 và route_b/map6. Cảnh báo theo cửa mới, chung A+B+C ở map5 và A+B ở map8; map6 có icon B riêng. RallyAnchor căn lên đường mới; spline, BuildPoint và BuildAnchor giữ nguyên qua đối chiếu hình học.

Giữ 120 vàng và 20 mạng ban đầu, giá tháp, damage/HP/bounty và quota từng loại của 50 wave. Lượt chơi tự nhiên Normal 2× ở cả năm map đều đạt 20 mạng/3 sao, tổng spawn 164/158/183/158/195; vàng cuối 58/82/178/125/171. Đã kiểm tra 50 tổ hợp cảnh báo, 11 tuyến sinh/di chuyển, Pause/Resume/Restart và Lính ở mọi ô; audit không có tham chiếu hỏng. Đọc Docs/LEVEL05_09_ROUTE_REBALANCE_20261206.md và nhật ký Validation cùng ngày. Đội hình tham chiếu nằm trong Level05_09PlaytestStrategies.json. Các mô tả đường/GDD và kết quả 02/12 bên dưới là lịch sử. Chưa nghiệm thu Windows build, đầy đủ Easy/Hard/Normal 1× hoặc chơi tay toàn chiến dịch; chưa commit/push.

## Tổng quan hiện tại — cập nhật 02/12/2026

- Có chín level gameplay, nối từ MainMenu → Levels → Difficulty. Lv2–9 dùng cấu hình và prefab BG2–BG9 riêng; không sửa prefab gốc rồi cho rằng mọi bản sao sẽ đổi theo. Lv5–9 dựng theo năm GDD ngày02/12/2026, xem Docs/LEVEL05_09_IMPLEMENTATION.md.
- Lv3: quái thường MonsterCharacter_10, nhanh MonsterCharacter_08, giáp MonsterCharacter_07. Lv4: thường MonsterEnemy_04, nhanh MonsterEnemy_01, giáp MonsterEnemy_03. Boss Lv2 dùng golem pha lê với Hộ Giáp; Boss Lv3 dùng golem đá phủ rêu với cuộn đá; Boss Lv4 dùng chiến binh khiên với Phản Kích Cổ Ấn. Lính vẫn dùng asset tạm; xem tài liệu từng level.
- Các scene giao diện chính và HUD_Level01–09 đã có prefab trong Prefabs/UI/Screens; overlay chỉnh được trực quan. SettingsOverlay đồng bộ bố cục SettingsScreen, giữ hành vi quay lại Pause/gameplay.
- Menu xây các HUD dùng bố cục/icon người dùng chỉnh ở HUD_Level03. Giá màu vàng lấy từ catalog; thiếu vàng làm mờ cả icon con. Chọn loại tháp lần đầu hiện tick, mô tả, chỉ số và phạm vi; bấm tick lần nữa mới xây và trừ tiền một lần.
- Xác nhận đang chờ bị hủy khi đổi điểm, bỏ chọn, Pause, Restart, kết thúc trận hoặc tắt HUD. Không thay giá, combat, wave hay vị trí bản đồ trong thay đổi menu này.
- Đã compile và kiểm tra Play Mode UI bốn level; kiểm tra chuột thật ở Lv3 thấy tick, mô tả, giá và mua đúng một tháp. Đã sửa/lưu CanvasRenderer cho tick ở cả bốn prefab. Đã kiểm chứng full10wave Normal2× Lv2, Lv3 và Lv4 sau cập nhật boss/UI; chưa Windows build hoặc đầy đủ Easy/Hard/1×.
- Commit f260ef3 đã push lên integration/level01-basic-loop ngày01/12/2026. Bản lưu ngày02/12/2026 bao gồm các thay đổi boss Lv2/Lv3/Lv4 và chỉnh sửa hiện có của người dùng theo yêu cầu commit/push. Các câu “chưa commit/push” ở nhật ký phía dưới mô tả thời điểm kiểm thử, không phải trạng thái Git hiện tại.

Tài liệu mới cần đọc: Docs/LEVEL05_09_IMPLEMENTATION.md, Docs/BUILD_CONFIRMATION_UI.md, Docs/ALL_UI_PREFABS.md, Docs/LEVEL03_BG3.md, Docs/LEVEL04_BG4.md, Docs/LEVEL_PATH_MAGIC_BARRACKS_FIX.md.

## Lv5–9 — tích hợp GDD ngày02/12/2026

Đã tạo Level05–09, BG5–9 độc lập và HUD_Level05–09. Mỗi màn10wave,120vàng/20mạng, đủ7/9/7/8/8ô xây từ W1; tổngspawn164/158/183/158/195. Quái/boss dùng đúng TD/MC/ME/Boss source trong GDD; không tự thêm poison/freeze hay skill boss thiếu thông số. Menu có9màn bằng phân trang8ô có sẵn; Next04→05→…→09, chỉ09 đóng chiến dịch. Lv8 cảnh báo cửa chung có nhãn A/B. HUD6 dời bộ đếm Wave lên trên để không che P5.

Đã audit native0lỗi tham chiếu, fixture39ô×4tháp (build/tick/upgrade/sell), collider/layer/UI raycast, PauseOverlay/Speed/Restart, boss chết/bounty/escape, lưu sao và Next/menu. Đã thử chuột thật tại P1 Lv5 và Speed. Đã kiểm chứng chiến thuật thắng Normal2× đủ10wave/20mạng/3sao ở cả5màn; sốspawn164/158/183/158/195, vàng cuối58/182/178/65/171. Xem Docs/LEVEL05_09_IMPLEMENTATION.md và Docs/Validation/LEVEL05_09_FinalNaturalRuns.txt. Không thêm vàng/HP trong fullrun; đã giữ nhật ký những lượt thử chưa đạt. MenuAnchor của39ô mới giữ nút xây nằm trong màn hình, không dịch BuildAnchor hoặc spline. Các fixture khôi phục hồ sơ người chơi và scene ban đầu. Không commit/push trong tác vụ tạo5màn.

Không chạy lại builder khi chỉnh màn đã tồn tại. Công cụ tạo mới từ chối ghi đè scene; chỉnh dữ liệu BG và scene trực tiếp. Hai file JSON trong Editor là nguồn dựng/đội hình kiểm thử, không phải cấu hình runtime được tự đồng bộ.

## Mốc lưu dự án — 02/12/2026

| Boss | Prefab riêng | Cơ chế đang bật | Fullrun Normal 2× |
|---|---|---|---|
| Lv2 | BG2/Enemy_BG2_boss | HP≤50%: kết tinh0,8s, giáp4s giảm thêm20% damage, một lần |150quái,20mạng,3sao,134vàng|
| Lv3 | BG3/Enemy_BG3_Golem | HP≤50%: lấy đà0,75s, lăn2s×1,4, một lần |148quái,20mạng,3sao,386vàng|
| Lv4 | BG4/Enemy_BG4_SealGuardian | HP≤50%: tụ lực0,6s, phản kích15damage/cap3 lính/radius1,1, một lần |169quái,20mạng,3sao,401vàng|

Đã kiểm tra tắt/bật kỹ năng bằng cùng đội hình tham chiếu ở mỗi level, không cấp thêm tiền/HP trong fullrun. Đã kiểm tra riêng damage, Pause/2×, chết/Restart, bounty một lần, cleanup và hồi quy Phép/Lính/path Lv2–4. Đây không phải chứng minh mọi đội hình đều thắng; chưa full Easy/Hard/Normal1× hoặc Windows build.

Đọc Docs/BOSS_LEVEL02_IMPLEMENTATION.md, Docs/BOSS_LEVEL03_IMPLEMENTATION.md và Docs/BOSS_LEVEL04_IMPLEMENTATION.md trước khi sửa boss. Root SpriteRenderer bị tắt nhưng giữ cho API hướng/validation; sửa hình ở Crystal Visual/Golem Visual/Guardian Visual. Skill nằm ở BossCrystalCombat/BossGolemCombat/BossSealGuardianCombat trên prefab tương ứng. Không chạy lại công cụ thiết lập toàn level chỉ để chỉnh boss.

Bản lưu này cũng giữ các chỉnh sửa đã có của người dùng trong Level01.unity, Enemy_Normal.prefab và Enemy_Runner.prefab. Không reset, đổi nhánh hoặc tự gộp thay đổi remote.

## Môi trường và nguyên tắc làm việc

- Unity 6000.3.11f1; dự án Unity 2D. Repo: https://github.com/nduc8868x-tech/DATN-TOWER-DEFENSE.
- Máy hiện tại: `D:/DATN/DATN-TOWER-DEFENSE`. Không hardcode đường dẫn máy này vào runtime.
- Tại thời điểm ghi: nhánh `integration/level01-basic-loop`. Luôn kiểm tra nhánh/status trước khi làm; không tự đổi nhánh, reset hoặc ghi đè thay đổi chưa commit của người dùng.
- Giữ camera, map, spline, BuildPoint/BuildAnchor, vị trí và kích thước prefab đã được người dùng căn. Chỉ sửa khi tác vụ yêu cầu.
- Chỉ commit/push khi người dùng yêu cầu. Chạy kiểm tra phù hợp và nói rõ phần chưa kiểm chứng.
- Có Unity MCP HTTP tại `http://127.0.0.1:8080/mcp` khi Editor/server đang mở. Kiểm tra trạng thái, compile và Console trước/sau thao tác; nếu mất kết nối, không khẳng định đã chạy Play Mode.
- Bộ Craftpix gốc ngoài Assets là tài liệu/nguồn làm việc trên máy (~1,9 GB), không thuộc phần runtime phải clone. Asset cần thiết đã import vào `Assets/_GAME/Art`; giữ file `.meta` và GUID khi đổi tên/di chuyển asset.

## Bản đồ thư mục

| Nơi | Vai trò |
|---|---|
| `Assets/_GAME/Scenes` | Scene UI và gameplay |
| `Assets/_GAME/Scripts/Core` | GameSession, FlowBootstrapper, LevelRules |
| `Assets/_GAME/Scripts/Building` | BuildPoint, BuildManager, giao dịch xây/nâng/bán |
| `Assets/_GAME/Scripts/Towers` | Tower, TowerData, Factory/Handle, bệ đá và lính |
| `Assets/_GAME/Scripts/Projectiles` | Projectile thường, đá, phép |
| `Assets/_GAME/Scripts/Enemies` | Enemy, health, movement, spawn, melee |
| `Assets/_GAME/Scripts/Waves` | WaveData, lịch spawn, route và countdown |
| `Assets/_GAME/Scripts/UI` | HUD, cảnh báo wave, menu, lưu hồ sơ |
| `Assets/_GAME/Data/Levels/BG2` | Toàn bộ cấu hình riêng Level02 |
| `Assets/_GAME/Prefabs/BG2` | Prefab gameplay riêng Level02 |
| `Assets/_GAME/Prefabs/Towers` | Bộ prefab tháp gốc; sửa bộ này không tự cập nhật bản sao BG2 |
| `Assets/_GAME/Editor` | Công cụ thiết lập; không chạy cấu hình lại scene chỉ để sửa một tham chiếu |
| `Docs` | Tài liệu chi tiết và báo cáo kiểm thử |

Scene build hiện có: MainMenu, Levels, Difficulty, Settings, Help, Registration, Level01, SampleScene, Level02, Level03, Level04. `New Scene.unity` là scene người dùng đã tạo, không tự xóa. Không có Shop/Achievement và không có scene Upgrade thường trực theo yêu cầu người dùng. Nâng cấp tháp trong trận vẫn có.

Hồ sơ Registration lưu cục bộ, không phải tài khoản máy chủ. `PlayerProgress` dùng PlayerPrefs key `DATN.PlayerProgress.v1`; giữ hồ sơ và best stars của người dùng khi test. Difficulty được chốt khi restart: Easy HP ×0,8; Normal ×1; Hard ×1,3.

## Luồng gameplay dùng chung

- `FlowBootstrapper` nối Economy, GameSession, SpawnService, TowerFactory, CombatResolver và WaveManager; khởi tạo/restart một session mới.
- `GameSession` giữ trạng thái Preparing/Running/Paused/Victory/Defeat, mạng, wave và SelectedSpeed. HUD chỉ gọi API và hiển thị.
- Speed 1× ↔ 2× qua timeScale; pause = 0, resume khôi phục tốc độ đã chọn; restart = 1×. Victory/Defeat khóa Speed. Dùng deltaTime/gameplay time cho quái, cooldown, spawn, đạn, bệ đá, hiệu ứng; không nhân đôi thêm damage/speed/cooldown trong dữ liệu.
- SpawnInfo chốt bounty và leak damage khi spawn. CombatResolver xử lý hit và cleanup; GameSession chống xử lý trùng kết quả quái. Không cộng vàng/damage thêm bằng callback VFX.
- Tháp được xây ở BuildAnchor. BuildManager quản lý mua/nâng/bán và gold reservation; Tower/TowerHandle không tự trừ vàng.
- Wave tự chạy sau countdown; bấm icon đầu lâu gọi wave kế tiếp sớm trong thời gian chuẩn bị. Icon chỉ hiện cho route có quái trong wave sắp tới, rồi ẩn khi wave bắt đầu.
- Sao hiện dùng toàn dự án: 20 mạng trở lên = 3; 16–19 = 2; 1–15 = 1; 0 = không sao/Defeat. Mốc người dùng muốn cho màn bắt đầu 20 mạng là giữ trọn 20 mới đạt 3 sao. Không tự thay ngưỡng theo tỷ lệ cho level mới. Best stars cũ không bị hạ.

## Level02 / BG2 hiện tại

- Scene `Level02.unity`, nền Rừng Nấm Pha Lê, hai đường `Spline A`/`Spline B` do người dùng căn.
- Bốn điểm `BuildPoint_01`..`04`, ID `P1`..`P4`. Mở tất cả ô, loại tháp và nâng cấp từ W1: `LevelRules_BG2.useWaveUnlocks=false`. Giá tiền vẫn giới hạn xây/nâng.
- 20 mạng, **120 vàng ban đầu**, đủ Cung Lv1 giá100, còn20. Không tự tăng lại 360/450 vàng. Không thưởng tiền dọn wave BG2.
- 10 wave, tổng150 quái gồm149 thường/nhanh/giáp và1 boss. W10 có24 quái thường chia A/B=12/12; boss đường B sau4 giây. Giữ lịch spawn/pattern đã cấu hình.
- Bounty W1 Normal30; W2 Normal/Runner12; W3 Normal/Runner8; W4+ Normal4, Runner3, Armored10, Boss20. `EnemyData.openingWaveBounties` index0=W1, sau mảng dùng bounty mặc định; bounty được chốt khi spawn.
- Tổng tiền lý thuyết khi hạ hết:120+934=1054. Hai Cung + Phép + Lính đều Lv2 tốn920, dư134. Chi tiết từng wave và đội hình tham chiếu ở `Docs/LEVEL02_ECONOMY.md`.
- Giá xây/nâng: Cung100/100; Đá140/140; Phép90/90; Lính160/180. Không đổi giá, sát thương hoặc wave để sửa lỗi hiển thị.
- Boss dùng tạm Monster04 phóng lớn, nhuộm tím; lọt đường là Defeat. Lính dùng animation Monster04 nhuộm xanh, không mang Enemy component. Cần asset boss/lính chính thức sau này.
- Lính Lv1/Lv2:2/3 quân, HP90/130, damage8/12, nhịp1,1/1 giây, hồi sinh12/9 giây. RallyAnchor trên BuildPoint được ưu tiên; thiếu thì chọn điểm spline gần nhất. Không tự di chuyển RallyAnchor.
- Phép BG2 hiện giữ cơ chế một mục tiêu + làm chậm: damage6/10; cooldown1/0,9; chậm30%/1,5s và40%/1,8s. Ngoại hình đạn đã sửa thành sét `Lightning/23.png` và `24.png`; chưa chuyển BG2 thành tháp sét lan theo note tham khảo. Không nhầm hình ảnh sét với cơ chế chain damage.

## Prefab tháp Lv1/Lv2 và vị trí đạn

Trong `Assets/_GAME/Prefabs/BG2` có tám prefab:

- `Tower_BG2_arrow_Lv1`, `Tower_BG2_arrow_Lv2`.
- `Tower_BG2_rock_Lv1`, `Tower_BG2_rock_Lv2`.
- `Tower_BG2_magic_Lv1`, `Tower_BG2_magic_Lv2`.
- `Tower_BG2_barracks_Lv1`, `Tower_BG2_barracks_Lv2`.

Mỗi TowerData BG2 có `Level Prefabs`: index0=Lv1, index1=Lv2. Prefab gốc trong TowerData vẫn trỏ Lv1 để tương thích. Dữ liệu cũ không có mảng này dùng luồng cũ. Giá/damage/range/cooldown/projectile được giữ trong Levels; ngoại hình, scale, bộ phận, Muzzle chỉnh trong prefab từng cấp. Body Sprite cũ vẫn cần giữ hợp lệ cho validation, nhưng không ghi đè sprite của prefab đã có Level Prefab.

Nâng cấp dùng TowerHandle ổn định, thay instance theo prefab cấp mới, giữ vị trí dựng, tỷ lệ cooldown, shot count/trạng thái hoạt động. Chuyển windup/shot snapshot đá đang chờ và đội lính; giữ HP theo tỷ lệ, rally và hồi sinh. Đạn đã phóng giữ snapshot cũ. Tháp đá phải có thân/cột đứng yên, bệ và loaded stone riêng, Muzzle con của bệ; không làm cả thân nhún để giả lập.

Đổi chỗ phát sét: chỉnh Muzzle trong prefab tháp tương ứng. Đổi đuôi/tâm hình sét: chỉnh `LightningVisual` trong prefab `Projectile_BG2_Magic_Lv1/Lv2`. Projectile.Initialize hiện quay về mục tiêu trước Update đầu tiên để tránh chớp nằm ngang. Giữ rotation/offset do người dùng đã căn.

Đạn Cung dùng quỹ đạo đạn đạo trong mặt phẳng XY: vận tốc ban đầu được giải từ thời gian bay, gia tốc trọng trường `9.81` và vồng cung tối thiểu `0.8` Unity unit; hướng sprite bám vector vận tốc tức thời. Pivot sprite đặt tại đầu nhọn bên phải. Điểm rơi dự đoán trên spline của quái, để tên đón đầu lúc nó đang chạy. Prefab đạn Cung dùng scale `0.5`. Đạn Phép vẫn tự hướng tới mục tiêu; đạn Đá giữ quỹ đạo riêng và điểm rơi cố định. Thay đổi này chưa được xác nhận bằng Play Mode.

Quái được `Enemy` thêm `EnemyVisualEffects` lúc runtime: bóng ellipse mờ nằm dưới chân và tồn tại tới hết animation/xóa xác; mỗi lần nhận damage có cụm giọt máu bắn ra. `WaveManager.BuildPacks` gom cùng loại quái trên cùng route thành pack tối đa5, các thành viên cách nhau0,12 giây và pack tiếp theo cách1,2 giây. Việc gom pack giữ nguyên tổng số, loại quái và phân tuyến trong WaveData. Chưa xác nhận bằng Play Mode.

## Cảnh báo wave: trạng thái mới nhất và lỗi từng gặp

- Level02 có **hai cụm UI thật dưới LevelHUD**: `IncomingWaveWarning_Left` → Spline A; `IncomingWaveWarning_Right` → Spline B. Mỗi cụm gồm SkullPulse/Background/Skull, Arrow, CountdownRing.
- `LevelFeedback.routeWarningOffsets` gán route và warning theo tham chiếu, không theo thứ tự xuất hiện của wave. Đã gỡ hai world anchor `WaveWarning_Left/Right`, nhóm WaveWarningAnchors và script preview; không tạo lại cách đó trừ khi người dùng yêu cầu.
- `WaveEntryWarning.useScenePosition=true` giữ RectTransform của cụm UI; không tự đặt lại từ spline. Arrow vẫn hướng về điểm vào đường; ring phản ánh countdown. Level01 chưa cấu hình hai cụm dùng fallback tự chiếu điểm đầu spline.
- Canvas hiện là Screen Space Overlay, CanvasScaler Scale With Screen Size, reference1920×1080. UI không dùng chung tọa độ thế giới với map. Căn vị trí bằng RectTransform Pos X/Y của đối tượng cha, xem Game View và Ctrl+S ngoài Play. Chỉnh khi Play sẽ bị mất sau Stop. Không kéo UI theo tọa độ map rồi lưu các số hàng chục nghìn.
- Đã từng xảy ra hai cụm ở tọa độ27000–36000 nên vô hình; đã đưa lại trong Canvas và xác nhận hiện trên Game View. Không suy đoán mọi trường hợp mất icon đều do wave đang chạy: kiểm tra alpha, reference, active, bounds, vị trí và trạng thái countdown trước.
- Trước/sau Play gần nhất, root giữ tọa độ như nhau; nhìn Scene View cạnh bản đồ khác Game View là do hai hệ tọa độ. Nếu cần đổi cách căn UI, phải giữ yêu cầu dùng hai cụm thật, không đưa world anchors cũ trở lại.

## Quy trình thêm Level03 và các level sau

1. Đọc scene/data mới của người dùng trước; ghi nhận map, camera, spline, BuildAnchor và prefab đã căn. Sao lưu hoặc kiểm tra diff trước khi cấu hình.
2. Lưu scene đúng tên `Level03`, `Level04`... trong Scenes; không ghi đè Level01/02.
3. Tạo data riêng `Data/Levels/BG3` tương ứng: EnemyData/Catalog, TowerData/Catalog, LevelRules và WaveData. Có thể tái sử dụng prefab khi phù hợp; không sửa asset dùng chung chỉ để cân bằng một màn.
4. Nối Systems: GameSession/Economy/CombatResolver/EnemySpawnService/TowerFactory/FlowBootstrapper/WaveManager; gán đúng catalogs và starting lives/gold. Giá trị mặc định trong code không phải cấu hình của scene.
5. Nối routes trong WaveManager theo routeId ↔ SplineContainer; mỗi WaveGroup phải tham chiếu ID đã đăng ký. Giữ count, interval, delayBeforeGroup rõ ràng, không cộng delay hai lần. Không duplicate lịch spawn.
6. Đặt BuildPoint ID duy nhất, BuildAnchor/RallyAnchor đúng chỗ; gán rules/catalog cho BuildManager và HUD. Nếu tiếp tục không khóa ô/tháp thì đặt useWaveUnlocks=false; các mảng ID vẫn phải chứa đúng loại/điểm.
7. Gán LevelHUD input/builds/flow/waves và nút Speed hiện có. Với nhiều cửa vào, tạo cụm IncomingWaveWarning riêng, gán route+warning trong LevelFeedback và useScenePosition=true; giữ vòng đếm, nút gọi sớm và arrow refs.
8. Đăng ký scene trong Build Settings, cấu hình ô tương ứng trong scene Levels/component LevelsMenu (`sceneName`); kiểm tra GuiNavigation → Difficulty → đúng scene. GameGuiCoordinator kiểm tra scene kế tiếp có trong build để bật Next Level. PlayerProgress mở màn sau khi màn trước có sao.
9. Cân bằng ngân sách từ startingGold + tổng bounty + clear reward; ghi thu/chi theo wave. Giữ vàng đầu đủ đội hình khởi đầu mong muốn, dựa vào kills để nâng tiếp. Kiểm chứng trận thật, không chỉ cộng số lý thuyết.
10. Kiểm tra compile/Console; dùng UI xây/nâng/bán, đủ các tuyến spawn, số lượng quái, victory/defeat, sao, boss leak, pause1×/2×/resume/restart, projectile/VFX/lính cleanup và chuyển menu. Với đá: nâng lúc windup/bán trước release không bắn trùng; với lính: giữ HP/rally/respawn. Phân biệt test fixture có cấp vàng với một lượt chơi cân bằng tự nhiên.
11. Cập nhật tài liệu này và tài liệu level với dữ liệu thực, tests đã chạy/chưa chạy, placeholder còn thiếu. Không ghi kết quả trận cũ như kiểm chứng cho code mới.

## Bằng chứng và giới hạn hiện tại

- Đã có lượt chơi tự nhiên Normal2× đủ10 wave:20 mạng,3 sao,còn134 vàng với vốn120, không cộng vàng/damage/HP. Lượt này **trước khi tách prefab từng cấp**; chưa chạy lại full10 wave sau các thay đổi prefab/UI mới.
- Sau tách prefab: kiểm tra mua/nâng4 loại bằng sự kiện click UI, giữ vị trí/cooldown; lính45/90→65/130 cùng instance/rally/respawn; nâng Đá trong windup thật phóng đúng1 đạn snapshot damage30; restart về120 và dọn tháp/đạn/lính.
- Hướng projectile đã kiểm tra ở ShotFired trước Update: sai lệch0°, lifetime chưa tick. Compile/Console không lỗi tại các lượt thử này.
- Hai cảnh báo UI đã thử di chuyển trái không ảnh hưởng phải, gọi wave sớm, và nhìn thấy trên Game View sau sửa tọa độ. Không phải kiểm thử chơi tay đầy đủ mọi tỷ lệ màn hình.
- Chưa có full regression mới cho Hard, toàn trận1×, tất cả aspect ratio và build Windows sau các sửa gần nhất. Không khẳng định mọi đội hình đều đạt3 sao.

Tài liệu liên quan: `Docs/LEVEL02_BG2.md`, `Docs/LEVEL02_ECONOMY.md`, `Docs/BG2_TOWER_PREFABS.md`, `Docs/TD_GUI_INTEGRATION.md`, `Docs/Contracts.md`. `Docs/LEVEL02_TESTS.md` là báo cáo lịch sử trước cân bằng vàng, không dùng các số cũ thay cấu hình mới nhất.


## Level03 đã triển khai ngày 29/11/2026

Đọc `Docs/LEVEL03_BG3.md` và `Docs/LEVEL03_TESTS.md` trước khi sửa hoặc làm level tiếp. Scene `Level03.unity` đã có gameplay, BuildSettings và ô3 trong Levels. Không chạy Configure Level03 lại: công cụ chủ động chặn ghi đè scene đã có Systems.

- Lựa chọn cuối của người dùng là nền `game_background_3 (2)`: A vào mép phải phía trên, B vào mép phải phía dưới. Đã đổi lại sprite, giữ Transform nền/camera, chỉnh riêng9 knot nhánh B theo đường trên nền (2), giữ nguyên đoạn chung và bốn ô xây. Không tự đổi về nền thường theo GDD. Hai tuyến trùng đoạn về Exit phía trái.
- Bốn ôP1–P4; P3 có RallyAnchor. Cùng cơ chế Lv2:20 mạng,120 vàng, tất cả ô/tháp/nâng mở W1, không clear reward, Speed/pause/resume/restart/sao giữ nguyên.
- Data BG3 riêng; hiện dùng8 prefab tháp độc lập trong Assets/_GAME/Prefabs/BG3 (đã tách ngày30/11/2026). Boss có prefab BG3 tạm riêng dùng Monster04 nhuộm xám.
- Quái cuối đã cân theo Lv2: Normal60/1,15; Runner40/1,85; Armored200/0,70/giáp30%; boss950/0,58/giáp20%. Không áp số HP70/45/250/1250 ban đầu trong Word vào asset mà không playtest lại. Không thêm slow cap20% hay làm tròn giáp kiểu khác; vẫn theo combat Lv2.
- 10 wave,63N+39R+45G+1boss=148. W1 giãn4giây, bốn Normal trước Runner; các wave còn lại giữ quota và nhịp GDD. W10 boss ởB sau quái cuối4giây. Cảnh báo UI riêng: IncomingWaveWarning_A_Right/B_LowerRight.
- Bounty W1N30/R14; W2N8/R6; W3+N4/R3; G10/Boss40. Tổng1246 vàng tính cả vốn120; đội hình bốn loại max1000 còn246 lý thuyết. Đội hình đã thắng dùng2 Cung+Phép+Đá max860, còn386 thực tế.
- Đã chạy tự nhiên Normal2× đầy đủ10 wave,20 mạng/3 sao,210,5giây thực; spawn count đúng148, boss delay4,000732giây. UI events dùng để mua/nâng/gọi wave, không cấp vàng/HP/damage trong trận thử. Profile đã khôi phục.
- Đã kiểm tra Speed/Pause/Resume/Restart, khóa Speed khi Victory/Defeat, fixture boss lọt gây Defeat từ20 mạng, restart dọn tháp/đạn/lính. Chưa fullrun Hard/Easy/1×, chơi tay hoặc Windows build. Chưa có asset Golem/lính chính thức và cutscene riêng cho lời thoại kết thúc.
- Lần triển khai này chưa được người dùng yêu cầu commit/push; không tự commit thay đổi Lv3.

Lượt xác nhận cuối sau khi chọn nền `(2)`: Normal2× đủ10 wave,20 mạng/3 sao,còn386 vàng,220,68 giây thực; spawn148. Giữ sprite `(2)` và nhánh B phải dưới trong các lần làm tiếp, không dùng lại nhánh B mép dưới của bản nền thường.


## Level04 đã triển khai ngày 30/11/2026

Đọc Docs/LEVEL04_BG4.md và Docs/LEVEL04_TESTS.md. Scene Level04.unity đã nối BuildSettings và ô4 Levels; giữ các thay đổi Lv3 chưa commit. Không chạy lại Configure Level04 lên scene đã có Systems.

- Nền game_background_4.png; A vào trái thấp vòngP1, B từ phải vòngP2/P4. Chung5 knot cuối tại(948,721) đi xuống Exit. P1(718,647),P2(1366,529),P3(1027,881),P4(1467,220) theo ảnh1920×1080; P4 cóRallyAnchor trênB. Hai cụm cảnh báo UI riêng A_Left/B_Right; W1 chỉA, W2+ hai tuyến.
- Kế thừa Lv2/Lv3:20 mạng,120 vàng, mở hết4 ô/tháp/nâng từW1, không clear reward, tốc độ1×/2×/pause/resume/restart/sao. Data BG4 riêng,8 prefab tháp độc lập trong Assets/_GAME/Prefabs/BG4 (đã tách ngày30/11/2026), boss BG4 tạm riêng từMonster04.
- Stats Normal60/speed1,2; Runner40/1,9; Armored200/.72/giáp30%; boss1100/.56/giáp20%. Không dùng ngay bộ80/52/270/1400 trongGDD. Không thêm slow capboss20%, không đổi làm tròn giáp hoặc khóaSellLv1; combat giữLv2/Lv3.
- 10wave:68N+58R+42G+1boss=169. W1giãn4s,bốnNormal trướcRunner. W7cả5giápA; W10cả9giáp+bossB,7RunnerA. BossB xuất hiện sau quái cuối4s,khoảng36,2s từđầuW10.
- BountyW1N30/R14; W2N8/R6; W3+N4/R3; G10/Boss40. Tổng1281 gồm vốn120. Bộ4loại max1000 dư281 lý thuyết; đội hình đã thắng3Cung+Đá max880 dư401.
- Test tự nhiên Normal2×:10wave,20mạng/3sao,178,13giây thực; đủ169spawn. Đội hình P1Cung2W1,P2Cung2W2,P3Cung1W3/lên2W5,P4Đá1W6/lên2W8. UIevents, không tiền/HP/damagecheat; profileđãkhôi phục. PhépP3 cũng thắng19mạng, không phải mọiđộihình đều3sao.
- Đã thử Speed/Pause/Resume/Restart, SpeedkhóaVictory/Defeat,bosslọtDefeat,cleanup0tháp/đạn/lính,menuLevels→Difficulty→Level04. Chưa Hard/Easy/1×fullrun/Windowsbuild/chơitay toàntrận.
- GameGuiCoordinator cófield victoryEnding mặc định rỗng, giữUIcũ của Lv1–3. SceneLv4 gán lời kếtphongấn, hiện CAMPAIGN COMPLETE khi không có mànkế. Không cócutscene/voiceovermới.
- Chưa commit/push các thay đổi Lv4 trong tác vụ này.


## Prefab BG3/BG4 độc lập — 30/11/2026

Xem Docs/BG3_BG4_PREFABS.md. Mỗi thư mục Assets/_GAME/Prefabs/BG3 và BG4 có19 prefab:8 tháp (Cung/Đá/Phép/Lính × Lv1/Lv2),6 đạn,1 lính,4 quái (giữ boss riêng có sẵn). Tất cả là prefab thường, không variant; không còn phụ thuộc prefab sang BG khác. TowerData/EnemyData và tham chiếu lính đã nối đúng bản sao từng BG. Sprite/PNG/material/controller/script vẫn dùng chung.

LevelPrefabIsolation.cs cung cấp menu DATN/Integration/Make BG3 BG4 Prefabs Independent; Level03Setup/Level04Setup gọi Ensure sau khi tạo data. Bản sao đã có sẽ không bị ghi đè bằng nguồn BG2. Không chạy lại setup toàn scene chỉ để tách prefab.

Audit Unity: đủ16 tham chiếu tháp hai cấp, không missing script, giữ toàn bộ local transform (gồm Muzzle), giữ damage/cost/cooldown; không sửa bố cục scene. Play Mode: qua pointerClick UI event mua đủ4 loại rồi nâng Lv2 cả hai scene, đúng tên prefab BG, giữ vị trí sau nâng; lính sinh đúng prefab riêng. Fixture cấp vàng3000 chỉ để kiểm tra thao tác, không dùng làm bằng chứng cân bằng. Console0 error; hồ sơ và runInBackground đã khôi phục, trở lại Level03 Edit Mode. Chưa chạy lại10 wave sau lần tách prefab; các kết quả fullrun ở trên thuộc trước lần tách này. Không commit/push.


## Hai bộ quái mới — 30/11/2026

Xem Docs/MONSTER_PACKS.md. Thêm20 prefab độc lập: Enemies/MonsterCharacters/Enemy_MonsterCharacter_01–10 và Enemies/MonsterEnemies/Enemy_MonsterEnemy_01–10; EnemyData, clip và override controller riêng. Nhập1990 PNG, tái sử dụng combat/healthbar/cleanup và controller nền. MonsterCharacters thiếuIdle, quái08 thiếuJump (dùng frameWalk tĩnh); MonsterEnemies đủ7trạng thái. Data chỉ là mặc định60HP/1.2speed/8bounty, chưa gán vào wave hiện tại, không đổi cân bằng BG1–4. Công cụ Editor: MonsterPacksSetup.cs và MonsterPacksSmokeTest.cs. Không commit/push.

Kết quả kiểm tra20quái mới: Unity compile0lỗi; đủ20prefab/20data/140clip/20overridecontroller. PlayMode20/20Walk chuyểnframe,Pause(timeScale0)dừng,Die/ẩnbar đúng,20xác tựDestroy. Scene trống,khôngthayprofile/wave;đãtrởLevel03EditMode. Chưa thử đủ20trênspline/fullwave.

Sửa lỗi20prefabquái mới hiện ảnh mẫu giống nhau: hiện mỗi quái dùng AnimatorController thường riêng,Sprite gán sauController;đãxóa20overridecontroller cũ khôngdùng. Playtestbổsung xácnhận20/20prefab/runtime/mọi frameclip đúngfoldernguồn,Walk/Pause/Die/ẩnbar/dọnxácPASS. Testtrướcđó chỉ xácnhậnanimationchạy,chưa kiểmđúnghình. GiữGUIDprefab/data,scene/wave.


## Đổi quái Lv3/Lv4 theo lựa chọn người dùng

Lv3: normal=Enemy_MonsterCharacter_10 (lựa chọn cuối, thay07), runner=Enemy_MonsterCharacter_08, armored=Enemy_MonsterCharacter_07. Lv4: normal=Enemy_MonsterEnemy_04, runner=Enemy_MonsterEnemy_01, armored=Enemy_MonsterEnemy_03. Boss giữ nguyên.

Đã áp dụng vào prefab riêng BG3/BG4 được EnemyData của level tham chiếu. GUID prefab/EnemyData giữ nguyên. Controller riêng theo vai trò trong Assets/_GAME/Animations/Enemies/BG3 và BG4; clips/sprite dùng asset nguồn đã nhập. Giữ chiều cao world của quái và world transform thanh máu khi đổi kích thước canvas. Không đổi HP/speed/armor/bounty/leakDamage, wave, scene hay bố cục. LevelEnemyVisualSetup.cs cung cấp menu DATN/Integration/Apply Selected BG3 BG4 Enemy Visuals.

Đã kiểm tra qua Unity Editor: đủ6sprite và mọi frameclip đúng nguồn, EnemyHealth trỏ đúngEnemyData của level, dữ liệu EnemyData không đổi, compile thành công. Chưa chạy lại PlayMode/fullwave sau lần thay này. Không commit/push.


## Sửa xây Cung BG3/BG4 — 01/12/2026

Bốn prefab Cung Lv1/Lv2 bịTower.body=null,Factory từchối tạo. Đãgán rendererBody (BG3Lv2 tên11_0),giữtransform/Muzzle/kíchthước/data. Chi tiếtDocs/ARROW_BUILD_FIX.md. TestPlayMode qua pointerClickUI: cảP1–P4 ởLevel03vàLevel04 muaLv1 bằng120vàng đầu trận và nângLv2 (cấp100fixturechỉcho nâng) đềuPASS;4prefabcombatvalidationPASS;khônglỗicompile. Hồsơ/background đãkhôiphục,trởscene gốc;chưa fullwave. Khôngcommit/push.


## Audit tham chiếu Lv2–4 — 01/12/2026

XemDocs/LEVEL_REFERENCES_AUDIT.md. Chỉkiểmtra,chưasửa: Lv3WaveManager2routecontainer=null + LevelFeedback2route=null; Tower.body=null ởBG3barracksLv1/Lv2, BG4barracksLv1/magicLv1. Tổng8ôbắtbuộcthiếu,4prefabthápvalidationFAIL. Lv2khôngmấtthamchiếubắtbuộc,8cấptháppass;12data-mismatchLv2làthamchiếumẫucòntồntại,runtimeInitializeghiđèđúngcatalogBG2,khônggộpvàoMissing. Audit2288serializedobjects/1532dependency paths,khôngmissingScript/unresolvedGUID/danglinglocalfileID. ChưaPlayModefullwave. Khôngcommit/push.


## Đã sửa lỗi audit và thử Phép/Lính/đường đi — 01/12/2026

Theo yêu cầu sửa tiếp:đãkhôiphục8ômissing (4Body,2routeWaveManager,2routeLevelFeedbackLv3),gánBarracksCombat.bodyđồngbộ. Khôngđổiknot/tangent/transformscene.24/24tháppass,BG3/4audit0issue;12datamẫumismatchBG2giữnguyên. PlayModeLevel02/03/04 quaUI mua/nângPhépP1/LínhP2đềuPASS;spawn+movement4loại×2tuyếnPASS,Lính2/3đơnvịLv1/2,rallyP2khớpspline;MagicProjectilevàmục tiêu giảmHPPASS. Fixture1000vàng,spawnthủcôngvàcôlậpmụctiêu,khôngphảifullwave/cânbằng. Khôiphụcprofile/background,trởLevel04EditMode. Chi tiếtDocs/LEVEL_PATH_MAGIC_BARRACKS_FIX.md. Chưacănlạiđườngtheonền,chưafull10wave. Khôngcommit/push.


## Kiểm tra liên kết scene3/4 và giao diện — 01/12/2026

SceneLevel03/04 đãgắnBG3/BG4,BuildSettingsenabled,LevelsMenu slot3/4 đúng;khôngcầnđổilinkscene. Giữkhóa theo tiếntrình(thắng2mở3,thắng3mở4). TestUI đầyđủMainMenuPlay→Levels→slot3→DifficultyNormal→Level03;Pause/Resume,Settings/Help,Restart/DefeatRetry,Victorysao/Next→Difficulty→Level04;Lv4UI tươngtự,CampaignCompleteNextdisabled,LevelSelect→slot4→Difficulty→Level04đềuPASS. FixtureVictory/Defeat vàtạmkếtquảLevel02,khôngfullwave;profile/backgroundđãkhôiphục. XemDocs/LEVEL03_LEVEL04_GUI_LINKS.md. Khôngcommit/push.


## Pause overlay chỉnh trực quan — 01/12/2026

ĐãchuyểnPause từT dGuiScreenOpenOverlay sangprefab Assets/_GAME/Prefabs/UI/PauseOverlay.prefab;Level01–04cóinstanceinactiveLevelHUD/Pause Overlay,GameGuiCoordinator.pauseOverlayref. PauseOverlayView serialized5buttonrefs,callbackbind/unbindOnEnable/Disable;chođổitên/layout/ảnh/chữ. CoordinatorAwakeẩnpreviewnếuuserbậtEditMode,PauseShowkhôngtạolạiUI. SettingsPauseẩnPause/tạoSettings,ClosequaylạiPausevẫntimeScale0. XemDocs/PAUSE_OVERLAY_EDITING.md. TestUI4level:2xPause/Close/Resume,Settingsreturn,Restart1session/về1x,3reopencycles,LevelSelectđềuPASS;profile/backgroundkhôiphục;prefabmởsẵn. Khôngđổibảnđồ/combat. ChưaWindowsbuild,khôngcommit/push.


## UI prefab mọi scene chính — 01/12/2026

XemDocs/ALL_UI_PREFABS.md:10CanvasproductionđãSaveAsPrefabAndConnect vàoPrefabs/UI/Screens (MainMenu,Levels,Registration,Settings,Help,Difficulty,HUD_Level01–04);SceneRefsUI/Systems/Camera/Splinegiữbằngoverride;khôngđổibảnđồ/combat. SharedOverlaysSettings/Help/Victory/Defeat+GameplayLinks+Loading,pausecũgiữriêng. Resources/UiPrefabLibrary.assetlàthamchiếuprefab. GameGuiCoordinator/GuiNavigationdùngviewprefab,TdGuiScreenauthoredLayout+ElementbindingskhôngBuildlạilayout. Registrationformstatusnullđãthêm/gánProfileStatusTextvàretest. BaSceneTestkhôngUICombatSandbox/SampleScene/NewScenegiữnguyên. TestMenuSettings/Help/Profileinvalid+validSave/Levels/LoadingPASS;Navslot3/4DifficultyVictoryDefeatNextEndPASS;Pause4level2x/Settingsreturn/Restart1callback/reopencycles/LevelsPASS. Audit4482objects/1547paths,BG3/4requiredrefs0issue;12BG2datamẫumismatchcũgiữnguyên. Khônglỗicompile/newruntimeRefErrors,diffcheckpass. Khôiphụcprofile/background;đãmởMainMenuScreenprefab vàfolderPrefabs/UI. ChưaWindowsbuild/fullwave,khôngcommit/push.


## SettingsOverlay theo SettingsScreen — 01/12/2026

Đãsyncbốcục/style20RectTransformtừSettingsScreenhiệntạiquaSettingsOverlay,thêmBoard(1),khôngthêmBackgroundfullscene;giữGUID/controlbindings/overlaymode. SettingsScreenkhôngđổi. MenuDATN/UI/Copy SettingsScreen Layout To Overlay đồngbộthủcônglạinếucần. Playtest13runtimecontrolRects,VOLUMEsliders/toggles,Quality+/−,Closegameplay→2x/ClosePause→Pause0/Resume→2xđềuPASS;profile/quality/backgroundkhôiphục;Overlayprefabmởsẵn. Khôngcommit/push. Chi tiếtDocs/ALL_UI_PREFABS.md.


## Menu xây tháp xác nhận — 01/12/2026

Xem Docs/BUILD_CONFIRMATION_UI.md. Đồng bộ riêng menu/icon HUD3 sang HUD1/2/4, thêm giá vàng từ catalog, CanvasGroup làm mờ toàn bộ nút khi thiếu vàng. Bấm chọn hiện tick/mô tả/thông số/phạm vi, bấm lần hai mới xây và trừ tiền một lần. Hủy pending khi đổi điểm/deselect/Pause/Restart/endgame/HUD disable. Không đổi giá/combat/wave/map. Play Mode UI bốn level PASS; chuột Game View Lv3 kiểm tra hình. Chưa Windows build/fullwave; không commit/push.


## Phân tích asset Boss Lv3 — 02/12/2026

Xem Docs/BOSS_LEVEL03_ASSET_ANALYSIS.md: nguồn Boss/Boss LV 3 có170PNG,9nhóm (Run10frame, còn lại20), canvas1100x1100. Golem đá phủ rêu, Specialty cuộn đá và Specialty_2 lăn. Tên đề xuất Thạch Vệ Tử Ảnh. Chỉ viết hồ sơ; chưa thay prefab/EnemyData hoặc lập trình kỹ năng. Boss hiện950HP/speed0,58/giáp20%/bounty40, cận chiến30 mỗi1,8s; giữ riêng thông số hiện tại với đề xuất. Chưa PlayMode/commit/push trong tác vụ này.


## Boss Lv3 đã thay prefab — 02/12/2026

Xem Docs/BOSS_LEVEL03_IMPLEMENTATION.md. Enemy_BG3_Golem giữ GUID/root/bar, thay sprite/controller bằng170PNG từ Boss/Boss LV 3,9clip riêng trong Animations/Enemies/BG3/Boss_Level03. EnemyData/wave/map không đổi. Idle/Walk/Run/Hurt/Die đã nối cơ chế cũ; Attack/Jump/Specialty/Roll mới chuẩn bị clip/state, chưa tự kích hoạt gameplay. Kế hoạch: nối đấm30/1,8s một nguồn damage; sau đó thử cuộn một lần khiHP≤50%, lấyđà0,75s/lăn2s×1,4, chưa áp dụng thông số này vào runtime. Không tuyên bố đã có kỹ năng lăn.

Compile/PlayMode fixture spawn catalogBG3 đườngB PASS:8state sprite/no-root-motion,Walk,Pause/Resume,2× đo2,00,giáp100→80,bounty40mộtlần,dọnxác,lọtđíchDefeat,Restartdọnboss/về1×. Test dùng difficultyEasy đang chọn(760HP),base950 giữ nguyên. Hash data/scene và các prefab người dùng sửa giữ nguyên. Khôi phục sceneLevel04/profile. Chưafullwave/Windowsbuild/commit/push.


## Gameplay Boss Lv3 đã bật — 02/12/2026

Xem Docs/BOSS_LEVEL03_IMPLEMENTATION.md và Docs/LEVEL03_TESTS.md. BossGolemCombat trên BG3/Enemy_BG3_Golem: visual child Golem Visual, root SpriteRenderer disabled nhưng giữ để EnemyMovement flip; Animator riêng Boss_Level03_Gameplay, EnemyAnimationDriver disabled chỉ boss này. 50%HP kích hoạt1lần: dừng lấyđà0,75s → lăn2s×1,4 → Walk. Metadata40frameSpecialty/Roll căn pivot theoalpha, khôngrootmotion. EnemyMelee attackWindup0,5 boss/0quáikhác, AttackStarted chỉ hình; timer gây30mỗi1,8s. Khôngdamageevent/AOE/stun. EnemySlowEffect thêmSetSpeedMultiplier vàInitialize(baseSpeed); EnemyMovement.Initialize gọi đểkhôngnhầmtốcđộprefab, lănnhânvớislowmạnhnhất. Death/Restart/escapehủy,Pause/2×theotimeScale. HP950/speed0,58/armor20%/bounty40/data/wave/mapgiữnguyên.

Fixture kỹnăngPASS;2fullrun Normal2× cùng2Cung+Phép+Đá khôngcấptiền/HP: tắtroll203,42s/bật201,98s, cảhai148quái/10wave/20mạng/3sao/386vàng; activelăn1lần. Bosslifetime35,64→34,97gameplaygiây. MốcProgress≥0,5khôngphảibằngchứngchínhxácđoạnchung; lineupkhôngLính, kiểmmeleeLínhriêng. Hồsơ/difficulty/sceneLevel04khôiphục. Chưa fullEasy/Hard/Normal1×/Windowsbuild;khôngcommit/push.

Hồi quy Phép/Lính/path Level02–04 sau gameplayBoss: UI mua/nâng2loại, quái4vai×2tuyến, movement/magicdamage/sốlính2–3 đềuPASS. Hash tấtcảData/Scenes và2prefabquáingườidùngsửagiữnguyên. ToolLevelCombatReferenceSmoke.requestretryIOExceptiontránhracevớitiếntrìnhghi;khôngđổicombat.


## Boss Lv2 — Hộ Giáp Pha Lê, 02/12/2026

Đọc Docs/BOSS_LEVEL02_IMPLEMENTATION.md. Nguồn Boss/Boss LV 2 có100PNG1100×1100,5nhóm20frame (Idle/Walk/Attack/Hurt/Die); không có cast/roll/jump riêng. Đã import và thay hình trong Prefabs/BG2/Enemy_BG2_boss, giữ GUID588dde2646e7924499a9cbdc2f0f3236/root/bar. Crystal Visual hiển thị, rootrenderer disabled giữ API flip. Controller riêng trong Animations/Enemies/BG2/Boss_Level02. BossCrystalCombat:50%HP một lần, kết tinh0,8s dừng đi, giáp4s giảm thêm20%damage; Idle+glow/ring làm hiệuứng cast. Vẫn chịu slow, không hồiHP/AOE/stun/sinhquái. Melee30/1,8s, windup0,5s dùng AttackStarted chỉ vẽ.

EnemyHealth thêm damageTakenMultiplier theoinstance, mặcđịnh1 và reset khi Initialize. raw×(1−armor)×multiplier rồi làmtròn theo luật cũ/tối thiểu1;100raw→80/64/80 trước/trong/saugiáp. Không sửa armor hoặcEnemyData. Death/Restart/escape/tắtcomponent xóa modifier vàVFX. Skill/Animator/VFX theo timeScale. Inspector Boss Crystal Combat chỉnh Enable Shield, Trigger Health Fraction, Channel Seconds, Shield Seconds, Damage Reduction. Giữ950HP/0,7speed/20%armor/20vàng, W10routeB+4s vàbosslọtDefeat.

Fixture cơchếPASS, bao gồm Pause/Resume2× hai pha, modifier/slow/minDamage, chết+Restart hai pha, bounty20mộtlần+dọnxác, melee30/1,8s, bánBarracks trongchannel, escapeDefeat, defaultdamageLv3khôngđổi. Hai fullrun Normal2× cùngđội hìnhkinhtế120 (2CungP4/P1+PhépP3+LínhP2), không cấptiền/HP/damage: tắtgiáp189,27s/bật189,65s, đều10wave/150quái/20mạng/3sao/134vàng; bossdelay4,000/4,001s, shield0/1lần. Bosslifetime30,72→31,61gameplaygiây; tổnglínhchết9/9, chếttrongkhibossalive1/1 (khôngkếtluậntấtcảdoboss). Giữ0,8s/4s/20% sau thử. Hash tấtcảData/Scene/BG3prefabs và2prefabquáingườidùngsửa giữ nguyên. Profile/difficulty/background/Level04 khôi phục. Chưa fullEasy/Hard/Normal1×/Windowsbuild; khôngcommit/push.

BossLv2 kiểmtra kết thúc: ringmirror theo flip ởchild, fixture-only chạy lạiPASS cảhaihướng; hồi quy Phép/Lính/pathLv2–4PASS. HashData/Scenes/BG3prefabs/Enemy_Normal/Enemy_Runner giống đầu tác vụ; PNGsourcebytegiống. Đãkhôiphụchồsơ/difficulty/background/Level04EditMode; khôngcommit/push.


## Boss Lv4 — Phản Kích Cổ Ấn, 02/12/2026

Đọc Docs/BOSS_LEVEL04_IMPLEMENTATION.md. Nguồn Boss/Boss LV 4:190PNG1100×1100,9clipnhânvật20frame và10frame0_path_pathglow. Chiến binh giáp/sừng/khiên. Đã thay ngay trong BG4/Enemy_BG4_SealGuardian, giữ GUID3a45100ff0855a54dbb1e3b9970d9ade/root/bar; Guardian Visual hiểnthị, rootrenderer disabled giữflipAPI. Controller riêng Animations/Enemies/BG4/Boss_Level04, Guard dùngSpecialty, Counter dùngSpecialty_2, Counter Pulse dùngpath; Guard căn pivot, khôngrootmotion.

BossSealGuardianCombat:HP≤50% mộtlần, cảnhbáoradius1,1; dừngnângkhiên0,6s; cast1s, hit ở0,6s; hồi0,1s rồi đi. Mộtxung15damage lên tốiđa3lính gầnnhất trongvùng bằng AlliedSoldier.TakeDamage; khôngdamageAnimationEvent/VFX, khôngđánhtháp/căncứ/quái, khôngbuffgiáp/hồiHP/stun/miễnslow. Cậnchiến30/1,8s timerEnemyMelee riêng, windup0,5s; đòn cũ nếucóhẹn vẫn theo timer. Pause/2×scaledtime; chết/escape/Restart/disable hủypendingvàeffects. Giữ1100HP/0,56speed/20%armor/bounty40/W10B+4s/bossleakDefeat.

Fixture PASS:unique15×3/cap/radius, pausewindup/cast/pulse+resume2×, slow40%, khônglặphit, hủykhichết+Restart3giaiđoạn, bounty40mộtlần+dọnxác, melee30/1,8s, bánBarracks0mục tiêu+khôngkẹt, escapeDefeat. Hai fullrunNormal2× cùng3CungP1/P2/P3+ĐáP4, khôngcấptiền/HP/damage: tắt173,52s/bật173,54s, đều169quái/10wave/20mạng/3sao/401vàng; counter0/1, đúngBdelay4,006/4,003s. Bosslifetime19,98→20,59giây gameplay. Đội hìnhkhôngLính nênburstTargets0, interactionsLínhchỉfixture; khôngkhẳngđịnhđộkhómọiđộihình. HashData/Scenes/BG2/BG3prefabs/userEnemy_Normal/Runner khôngđổi. Khôiphụchồsơ/difficulty/background/sceneLevel02 banđầu. Chưa fullEasy/Hard/1×/Windowsbuild;khôngcommit/push.

BossLv4 hậu kiểm: hồi quy Phép/Lính/pathLevel02–04PASS; Data/Scenes/BG2/BG3/userprefabhash khôngđổi;190PNGgiống nguồn. Khôi phục profile/difficulty/background/Level02EditMode;khôngcommit/push.

## Lưu Git ngày03/12/2026

Người dùng đã yêu cầu commit và push bản tích hợp Lv5–9 cùng tài liệu, prefab, dữ liệu và kết quả kiểm thử. Các ghi chú chưa commit/push ở trên mô tả thời điểm triển khai trước yêu cầu này. Giữ nguyên nhánh integration/level01-basic-loop.


## Arrow cảnh báo wave — 06/12/2026
WaveEntryWarning.Refresh không tự đặt khoảng cách70 hay xoay Arrow theo spline nữa. Chỉnh RectTransform của Arrow trong Hierarchy/prefab; giữ vị trí/góc đã căn khi Play. Tham chiếu Arrow được giữ để không mất dữ liệu prefab hiện có.


Cảnh báo wave hậu kiểm9scene:16cụm cảnh báo. Đã chuẩn hóa góc cha của2cụm trong HUD_Level09 về0, giữ hình/hướng đã căn bằng chuyển transform sang con; sửa override xoay ởsceneLevel08/09 và đồng bộ vị trí/gócArrow theoHUDprefab. Giữ nguyên vị trí root icon và mọi map/spline/BuildPoint. Kết quả: Docs/Validation/WARNING_LAYOUT_REPAIR_20261206.txt. Khi chỉnh hướng hãy chỉnh Arrow, không xoay cả IncomingWaveWarning.


Level07 cảnh báo cửa vào hậu kiểm: SplineA bắt đầu cửa dưới, SplineB bắt đầu trên phải. Scene người dùng đặt marker *_A ởtrên phải và *_B ởdưới, nên đã đổi LevelFeedback.routeWarningOffsets: SplineA→marker dưới (*_B), SplineB→marker trên (*_A). Giữ nguyên vịtrí/góc marker, không đổi spline/wave. TênGameObject cũkhông quyếtđịnh tuyến; thamchiếu routeWarningOffsets mới là binding. Bấm icon gọi cảwave; từwave2 cóA+B thì cảhai đường sẽ sinh theo lịch wave.


## Typography toàn dự án — 11/12/2026

Người dùng yêu cầu thống nhất font và chú ý phân cấp thông tin. GameTypography dùng Roboto Bold (Display: tiêu đề/nút), Liberation Sans (Body: nội dung/chat/tên/input) và Liberation Sans Bold (Number: số liệu). Font lấy từ asset có sẵn, sao chép vào Resources/Typography cùng giấy phép. Oswald cũ thiếu nhiều glyph tiếng Việt; kiểm tra bằng FontEngine trực tiếp thay vì Font.HasCharacter (có thể tính fallback). TMP dynamic atlas chứa sẵn bộ dấu tiếng Việt. TdGuiScreen.Label tự gắn style, hai nơi tạo TextMesh trong trận cũng dùng bộ chung. Style không chỉnh RectTransform/màu/alignment; outline nội dung giảm còn 0,35 px và số liệu 0,5 px để chữ nhỏ không bết, tiêu đề Camp tối đa 44 để cách thanh tiền; nút/tiêu đề có Best Fit khi cần để vừa khung, cỡ tối đa giữ theo scene.

GameTypographySetup quét 31 scene, 993 thành phần chữ (tính cả prefab/instance), lưu 46 asset và xác nhận toàn bộ RectTransform trước/sau giống nhau. Không chạy các tool dựng lại Camp/Shop, không reset bố cục. Đọc Docs/TYPOGRAPHY.md và Docs/Validation/typography.txt. Kết quả Play kiểm tra riêng trong Docs/Validation/typography-runtime.txt.

Hậu kiểm typography: lượt Play 17 màn menu/Level01 có báo cáo PASS. Lượt mở rộng Level02–09 có ảnh tới Level06 nhưng bị gián đoạn khi Unity mở lại; không coi là PASS đầy đủ. Lượt CampSocialAcceptance sau đổi font dừng ở raycast Close Chat (chưa xác định lỗi UI hay fixture); cần chạy lại bản harness mới có tên đối tượng chặn. Điều khiển cửa sổ Unity hiện timeout, batch không mở được project đang khóa bởi Editor. Đã xóa các request của tác vụ để không tự chạy khi người dùng mở Unity; chưa commit/push.
