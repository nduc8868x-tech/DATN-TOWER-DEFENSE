# Shop trong Unity

- Scene: Assets/_GAME/Scenes/Shop.unity.
- Prefab giao diện: Assets/_GAME/Prefabs/UI/Screens/ShopScreen.prefab.
- Catalog: Assets/_GAME/Resources/ShopCatalog.asset. Chỉnh tên, giá, loại tiền, mô tả, sprite, category 0/1/2 và equipmentSlot tại đây.
- Bộ hình: Assets/_GAME/Resources/ShopArtSet.asset.
- Nguồn PNG mới: Assets/_GAME/Art/UI/ShopCustom.
- Mở từ nút SHOP ở bên trái MainMenu, dưới Hồ sơ.
- Ba tab hiện tại là Skin quái (category 0), Skin tháp (category 1), Vật phẩm (category 2). Tab đầu dùng sáu sprite quái mới: Rừng, Đồng, Lửa, Băng, Sét, Độc. Không bán tháp gốc trong tab này. Các ID enemy-skin-01..06 tách riêng quyền sở hữu cũ của tháp; cùng slot enemy-appearance-default để chỉ trang bị một ngoại hình quái mỗi lần.

Khung, tên, icon, số dư và nút là các đối tượng Unity UI riêng. Không dùng ảnh chụp toàn bộ giao diện để che chữ cũ. Sáu thẻ được lưu sẵn trong prefab để sửa RectTransform trực tiếp. Danh sách có ScrollRect dọc và tạo thêm thẻ nếu catalog vượt sáu món trong một tab.

## Dữ liệu và phạm vi

ShopProgress lưu riêng trong PlayerPrefs, khóa DATN.Shop.v1. Hồ sơ Shop mới khởi tạo 1.250 tinh thể xanh và 480 kim cương để thử giao diện. Không trừ vàng trong trận và không sửa sao/thiết lập/tên người chơi.

Mua kiểm tra đúng loại tiền, số dư và quyền sở hữu. Tháp/skin mua một lần, vật phẩm cộng số lượng. Trang bị theo equipmentSlot, một skin cho mỗi loại tháp. Skin rừng và Inferno dùng chung slot cung. Số dư, kho và trang bị giữ qua chuyển scene và lần chạy sau.

Đây là tích hợp giao diện và lưu lựa chọn. Skin mới là sprite trưng bày, chưa có animation/prefab gameplay và chưa thay đạn trong trận. Mô tả skin giữ quy ước hiệu ứng đạn đi cùng skin, không có mục bán đạn riêng. Nút Dùng hiện trừ kho thử và thông báo chưa áp hiệu ứng trận. Nạp kim cương chỉ mô phỏng, có xác nhận và không thu tiền. Tắt Allow Test Topup ở ShopScreenUi để ẩn luồng cấp tiền thử.

## Asset mới

Tạo bằng công cụ imagegen tích hợp, tham chiếu ảnh Shop do người dùng duyệt. Các PNG được giữ nguyên trong dự án. Unity tạo Sprite sub-asset từ alpha bounds theo từng vùng của atlas, không có chữ/giá đóng sẵn trong các control.

Prompt set:

1. skin-atlas.png: transparent 3-column × 2-row tower skin atlas. Forest Archer, Bronze Cannon, Inferno Archer, Frost Tower, Lightning Tower, Poison Tower. Full sprites, consistent orthographic three-quarter angle, stone/wood/grass footing, cartoon dark outlines matching the reference, no frames/text/UI.
2. board.png: blank wide brown wood shop board with beveled silver steel outer rim, rivets and corner caps, flat front view matching reference; transparent outside, no compartments, ropes, text, cards or buttons.
3. ui-kit.png: transparent atlas of nine blank UI components, parchment card, wooden metal preview frame, parchment description panel, brown button, orange selected button, currency counter, gray/blue/purple rarity ribbons. No letters, symbols, prices or item images.
4. header.png: isolated orange scalloped plaque reading SHOP in bold raised gold cartoon letters, transparent outside, no other objects.
5. currencies.png: transparent atlas of blue and purple faceted crystal clusters, equal proportions, dark cartoon outlines, no frames/text/UI.
6. navigation.png: two square wooden navigation buttons with clipped corners, beveled silver rim and corner rivets, cream back arrow and cream close cross, matching the reference, transparent outside.
7. enemy-skin-atlas.png: transparent 3×2 atlas of six new costume variants based on the game's tiny capsule-headed monster: Forest, Bronze Guard, Fire, Frost, Thunder, Poison. Oversized capsule head, yellow eyes/tusks, tiny limbs, pitchfork/trident, right-facing three-quarter pose, dark hand-drawn outlines and simple cel shading, complete bodies and weapons, no text/UI/backdrop.

Skin quái và skin tháp đều là art mới. Bộ ShopPreviews vẫn lưu hình render thực của tháp để tái sử dụng, nhưng không dùng cho tab Skin quái. Sprite quái gốc chỉ làm tham chiếu phong cách, không bán lại trực tiếp dưới tên skin mới.

## Kiểm tra

ShopAcceptance chạy trong Unity Play Mode bằng pointer-click events. Kiểm tra ba tab, chọn 18 món, hủy/mua, trừ đúng loại tiền, không mua lặp tháp/skin, trang bị, dùng vật phẩm, reload dữ liệu, thiếu tiền, hủy/nạp ba gói thử và Back → MainMenu → SHOP → Close. Test sao lưu và khôi phục khóa Shop, không cấp tiền vào hồ sơ thật để kiểm tra.

Ảnh render và báo cáo cuối ở Docs/Validation/shop-unity-*.png và shop-unity-tests.txt. Kiểm tra viewport đảm bảo cả hai hàng thẻ nằm trong vùng nhìn. Chưa kiểm tra bản Windows đóng gói hay kết nối thanh toán/backend.
