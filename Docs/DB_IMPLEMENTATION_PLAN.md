# Kế hoạch triển khai cơ sở dữ liệu — DATN Tower Defense

**Trạng thái:** Supabase đã chọn; migration auth/profile và migration game-data đã chạy thành công trong Dashboard ngày 12/12/2026. Unity client wiring đã được triển khai; chưa nghiệm thu runtime.  
**Cập nhật:** 12/12/2026

## 1. Mục tiêu và hiện trạng

Chuyển dữ liệu cần tồn tại qua nhiều thiết bị và có giá trị cạnh tranh/giao dịch từ lưu cục bộ sang dịch vụ có xác thực, kiểm soát quyền và sao lưu. Duy trì khả năng chơi chiến dịch khi offline ở mức đã chốt; khi online trở lại, đồng bộ dữ liệu có quy tắc rõ ràng.

| Hiện tại trong dự án | Đích cần đạt |
|---|---|
| `MainMenuAuthUi`: luồng UI đăng nhập/đăng ký/quên mật khẩu thử; không gửi email, không xác minh, không quản lý mật khẩu | Dịch vụ xác thực thật, xác minh email, khôi phục mật khẩu, phiên có hạn và đăng xuất/thu hồi phiên |
| `PlayerProgress`: PlayerPrefs JSON chứa hồ sơ, cài đặt, sao/tiến trình chiến dịch và lịch sử chạy | Hồ sơ và tiến trình cloud; cài đặt theo thiết bị ở local, có tùy chọn đồng bộ |
| `ShopProgress`: PlayerPrefs JSON chứa số dư, kho, trang bị; giao dịch hiện được client tự quyết | Số dư, mua, dùng, trang bị và lịch sử do server kiểm tra/ghi nguyên tử |
| `RankedLadder`: file JSON/PlayerPrefs chứa Elo và kết quả local | Kết quả, Elo, mùa giải và bảng xếp hạng do backend xác nhận |
| `RankedSession`: Photon Fusion 2 ghép trận/trao đổi trạng thái; chưa có lưu bền server | Photon tiếp tục làm realtime transport; backend xác nhận kết quả và cập nhật dữ liệu bền vững |
| Bạn bè/chat: dữ liệu mẫu trong phiên | Quan hệ bạn bè, yêu cầu, chặn, tin nhắn và trạng thái gửi có API/lưu trữ phù hợp |

### Tiến độ hiện tại

- Đã thêm migration Supabase profile/RLS/RPC đổi tên 30 ngày: `supabase/migrations/202612110001_profiles.sql`; người dùng đã chạy trong SQL Editor, Supabase báo `Success. No rows returned` (12/12/2026).
- Đã thêm Unity Auth REST client và nối đăng nhập/đăng ký/xác minh email/khôi phục mật khẩu/đăng xuất khi cấu hình project: `Assets/_GAME/Scripts/UI/SupabaseAuthClient.cs` và `MainMenuAuthUi.cs`.
- Đã thêm và chạy `supabase/migrations/202612120002_game_data.sql` cho ví/ledger, catalog/kho, campaign, ranked schema, friend graph, chat, presence và live content. Supabase SQL Editor trả `Success. No rows returned` (12/12/2026); chọn chạy kèm bật RLS.
- Unity đã nối profile/avatar/tên, cloud campaign read/write, shop catalog/wallet/inventory RPC và chat world/direct cùng danh sách bạn bè khi đăng nhập.
- URL và Publishable key đã được cấu hình; Auth/email vẫn cần template OTP/SMTP và runtime test.
- Ranked result bị khóa khỏi client; cần Edge Function/server authority xác minh Photon result. Top-up thật, chuyển avatar upload, secure token storage và migration số dư local chưa làm.
- Hướng dẫn thao tác và giới hạn: `Docs/SUPABASE_SETUP.md`.
- Hướng dẫn cấu hình: `Docs/SUPABASE_SETUP.md`.

## 2. Nguyên tắc kiến trúc

1. **Unity không kết nối thẳng database.** Unity gọi HTTPS API; chỉ backend có thông tin kết nối DB.
2. **PostgreSQL quan hệ làm nguồn dữ liệu chính.** Dữ liệu có liên hệ và ràng buộc giao dịch (tài khoản, kho, số dư, kết quả) cần tính nhất quán và truy vấn lịch sử. Cache/bus chỉ bổ sung nếu tải thực tế yêu cầu.
3. **Server authoritative.** Client không được tự đặt số dư, vật phẩm, Elo, thời gian đổi tên hay kết quả trận. Mọi lệnh nhạy cảm xác thực người chơi, kiểm tra quyền, giới hạn tần suất và ghi transaction phía server.
4. **Photon không phải DB.** Photon Fusion quản lý lobby/session và đồng bộ trận đang diễn ra; session properties chỉ chứa metadata cần ghép trận. Backend giữ danh tính, lịch sử, Elo, phần thưởng và trạng thái sở hữu.
5. **ID bất biến thay cho tên hiển thị.** Dùng UUID nội bộ cho tài khoản/người chơi/vật phẩm; tên có chuẩn hóa, kiểm tra duy nhất và đổi theo chính sách. Photon PlayerRef chỉ có ý nghĩa trong session.
6. **Không lưu bí mật hoặc dữ liệu cá nhân không cần thiết.** Mật khẩu chỉ lưu hash an toàn qua dịch vụ auth (Argon2id/bcrypt do auth provider quản lý); token chỉ lưu an toàn trên thiết bị; không ghi token, mã xác minh hay mật khẩu vào log.
7. **Schema có version và migration.** Mỗi thay đổi cấu trúc DB chạy migration có thứ tự, được review, có phương án rollback/forward-fix.

## 3. Phân vùng dữ liệu

| Nhóm | Nơi lưu chính | Ghi chú |
|---|---|---|
| Email, thông tin đăng nhập, xác minh, phiên | Dịch vụ auth + DB backend | Không đưa mật khẩu/hash vào save game hay PlayerPrefs. Access token ngắn hạn, refresh token bảo vệ bằng secure storage của nền tảng. |
| Hồ sơ, avatar ID, tên, UID, lần đổi tên | DB backend | Avatar từ catalog game lưu ID; ảnh tự tải lên (nếu hỗ trợ sau này) phải qua storage riêng, giới hạn loại/kích thước và kiểm duyệt. Cooldown 30 ngày do server áp dụng. |
| Chiến dịch, sao, mở màn, kỷ lục | DB backend; cache offline có kiểm soát | Quy tắc hợp nhất: sao tốt nhất theo level/difficulty; lịch sử run append-only. Cài đặt âm thanh/chất lượng ưu tiên local. |
| Shop, tiền tệ, inventory, equipment | DB backend | Nhật ký giao dịch append-only; cập nhật balance và vật phẩm atomically; không có API “set balance” cho client. |
| Elo, thành tích, lịch sử, mùa, leaderboard | DB backend | Kết quả gắn match ID duy nhất; chống ghi lặp; Elo chỉ đổi sau xác nhận server. Bảng hạng được phân trang/cache từ dữ liệu server. |
| Friend request, friends, block, report | DB backend | Ràng buộc cặp người chơi duy nhất, trạng thái/chiều quan hệ; presence thời gian thực là ephemeral/cache, không phải trạng thái online vĩnh viễn. |
| Chat | DB/message service | Phân vùng theo conversation, cursor thời gian/ID, unread cursor; chính sách retention, block/report và giới hạn spam cần chốt trước phát hành. Không lưu tin nhắn trong Photon session. |
| Lobby/session/live match | Photon Fusion | Trạng thái tạm thời; không dùng làm lịch sử hay nguồn quyết định phần thưởng. Backend có thể lưu lifecycle/match record và xác nhận kết thúc. |
| Tin tức, sự kiện, catalog, giá, feature flag | Backend config/CMS hoặc bảng cấu hình versioned | Unity cache bản đã tải để menu mở nhanh; thay giá/catalog phải có version/effective time và log thay đổi. |
| Cài đặt máy, cache hình, UI state | Thiết bị | Không cần DB; tách khỏi hồ sơ cloud để tránh đồng bộ sai giữa thiết bị. |

## 4. Mô hình dữ liệu đề xuất (bản đầu)

Tên bảng và cột là hợp đồng sơ bộ để thiết kế API/migration; chuẩn hóa chi tiết sau khi chốt nhà cung cấp backend và chính sách sản phẩm.

### Tài khoản và hồ sơ

- `users`: `id`, `auth_subject`, `email_normalized` (nếu auth provider không quản lý riêng), `created_at`, `status`, `last_seen_at`.
- `player_profiles`: `user_id` (PK/FK), `display_name`, `display_name_normalized` (unique), `avatar_id`, `rename_available_at`, `profile_version`, `updated_at`.
- `auth` xử lý email verification, reset password, session expiry/revocation; không tự viết hệ thống mật khẩu nếu dùng managed auth.

### Tiến trình và kinh tế

- `campaign_progress`: `(user_id, campaign_id, level_id, difficulty)` unique; `best_stars`, `best_lives`, `best_duration`, `unlocked_at`, `updated_at`.
- `campaign_runs`: `run_id`, `user_id`, `level_id`, `difficulty`, `outcome`, `stars`, `lives_remaining`, `duration`, `started_at`, `ended_at`, `source`; chỉ lưu đủ dữ liệu cần phân tích/hỗ trợ.
- `wallets`: `(user_id, currency_id)` unique, `balance`, `version`, `updated_at`. Có thể tạo hàng theo loại tiền lúc onboarding.
- `wallet_ledger`: `transaction_id`, `user_id`, `currency_id`, `delta`, `reason`, `reference_id`, `idempotency_key`, `created_at`; append-only, unique idempotency key.
- `item_catalog`: `item_id`, `kind`, `rarity`, `price_currency`, `price_amount`, `catalog_version`, `active_from/to`.
- `inventory`: `(user_id, item_id)` unique, `quantity`, `acquired_at`, `updated_at`.
- `equipment`: `(user_id, slot)` unique, `item_id`, `updated_at`; backend kiểm tra item thuộc sở hữu và đúng slot.
- `purchase_receipts` (chỉ khi có giao dịch tiền thật sau này): store, receipt ID, trạng thái xác minh, liên kết ledger. Không bật top-up thật trước khi chốt nền tảng, nhà cung cấp thanh toán, hoàn tiền và yêu cầu pháp lý.

### Đấu hạng và xã hội

- `ranked_seasons`: `season_id`, thời gian bắt đầu/kết thúc, policy version, trạng thái.
- `ranked_ratings`: `(season_id, user_id)` unique, `rating`, `wins`, `losses`, `draws`, `updated_at`.
- `matches`: `match_id`, `mode`, `season_id`, `status`, `started_at`, `ended_at`, `result_version`, `source_session_id` (tham chiếu, không phải bí mật).
- `match_players`: `(match_id, user_id)` unique, `team/side`, `outcome`, chỉ số được cho phép, `rating_before`, `rating_after`, `rating_delta`.
- `friend_requests`: `request_id`, `sender_id`, `recipient_id`, `status`, timestamps; unique pending pair theo chiều chuẩn hóa.
- `friendships`: cặp ID đã sắp thứ tự unique, `created_at`.
- `user_blocks`: `(blocker_id, blocked_id)` unique; API xã hội/chat phải áp dụng chặn trước khi trả dữ liệu/gửi tin.
- `conversations`, `conversation_members`, `messages`: ID hội thoại, thành viên, sender, body, timestamp, moderation/status; truy vấn theo `(conversation_id, created_at, message_id)` và phân trang cursor.
- `reports`: người báo cáo, đối tượng, loại, lý do, bằng chứng tham chiếu, trạng thái xử lý và audit trail; quyền truy cập giới hạn.

## 5. API và luồng tin cậy

- `POST /v1/profile/rename`: server chuẩn hóa tên, kiểm tra unique và `rename_available_at`, cập nhật tên/cooldown atomically. Lỗi trả mã `NAME_TAKEN`, `RENAME_COOLDOWN` kèm thời điểm có thể đổi.
- `GET/PUT /v1/progress/campaign`: trả bản cloud; PUT gửi phiên bản/operation ID. Merge theo best stars/kỷ lục, không cho client mở khóa tùy ý nếu cần xác minh hoàn thành.
- `POST /v1/shop/purchases`: client gửi `item_id` + idempotency key, không gửi giá hay balance mong muốn. Server đọc catalog hiện hành, kiểm tra ví/kho, ghi ledger + inventory trong một transaction.
- `POST /v1/shop/equip` và `/use`: xác minh sở hữu/slot/số lượng rồi ghi nguyên tử.
- `POST /v1/matches/{id}/result`: chỉ service/authority được phép gọi sau khi kiểm tra match state; unique `match_id` ngăn cộng Elo/phần thưởng hai lần. Không nhận kết quả đáng tin chỉ từ client thường.
- `GET /v1/leaderboards/{season}`: phân trang theo rating và tie-break ổn định; không tải cả bảng vào client.
- `/v1/friends/*`, `/v1/conversations/*`, `/v1/messages/*`: phân quyền membership, chặn, giới hạn gửi và pagination; presence lấy từ dịch vụ realtime/cache.
- Tất cả API cần TLS, access token, schema validation, giới hạn request, idempotency với thao tác retry được và mã lỗi ổn định cho UI.

## 6. Lộ trình triển khai

### Giai đoạn 0 — Chốt nền và ranh giới bảo mật

1. Chọn backend/auth provider, môi trường dev/staging/prod, nơi chạy API/PostgreSQL, ngân sách/giới hạn và khu vực dữ liệu.
2. Chốt chính sách guest/offline, cloud sync, đổi tên, xóa tài khoản/dữ liệu, retention chat, shop tiền ảo/tiền thật và quyền riêng tư.
3. Tạo sơ đồ dữ liệu/API, threat model, secrets management, migration strategy, backup/restore và telemetry tối thiểu.
4. **Tài khoản thử `admin` / `123456` chỉ chạy trong auth preview local/dev; không tạo seed mặc định trên production.** Mật khẩu thử đang được kiểm tra trong prototype Unity và tuyệt đối không được dùng làm mật khẩu backend/production. Production phải đăng ký/xác minh thật; tài khoản quản trị cần role riêng, MFA và secret riêng.

### Giai đoạn 1 — Nền backend và xác thực

1. Dựng môi trường dev và staging, migration đầu tiên, health/metrics/log có che dữ liệu nhạy cảm.
2. Kết nối Unity auth SDK/API cho đăng ký email, verify, login, forgot/reset, logout, token renewal, hết phiên và lỗi mạng.
3. Tạo profile/UID khi đăng ký, tên duy nhất, catalog avatar, đổi tên server-side cooldown 30 ngày.
4. Guest vẫn vào được campaign offline; cung cấp flow link guest với tài khoản để giữ tiến trình, xử lý xung đột trước khi link.

### Giai đoạn 2 — Cloud save chiến dịch và hồ sơ

1. Tách `PlayerProgress` thành giao diện repository (local/cloud), không để UI gọi PlayerPrefs trực tiếp.
2. Migrate local save theo version lên account; backup local trước migrate, validate payload và giữ đường quay về local khi offline.
3. Đồng bộ sao/progress theo phép hợp nhất có tính đơn điệu; lịch sử run có ID chống ghi lặp.
4. Giữ settings thiết bị local; chỉ đồng bộ các trường người dùng đã quyết định là account-wide.

### Giai đoạn 3 — Shop và inventory

1. Dời catalog/giá sang nguồn cấu hình có version; client chỉ render.
2. Thay `ShopProgress.Purchase/Equip/Use/AddTestGems` bằng API; số dư chỉ được cộng qua grant server có lý do.
3. Ghi wallet ledger và cập nhật ví/kho bằng một DB transaction; thao tác retry phải idempotent.
4. Migrate quyền sở hữu/số dư demo với nhãn nguồn `legacy_import`; không cho client tự khai số dư. Chốt cách xử lý tiền demo trước migration.
5. Top-up thật là hạng mục riêng sau tích hợp xác minh receipt phía server và chính sách store/refund; không coi nút top-up prototype là thanh toán.

### Giai đoạn 4 — Ranked, Photon và leaderboard

1. Tạo match lifecycle backend, ticket/room correlation và idempotent result API.
2. Giữ Photon Fusion cho tìm trận/session/state thời gian thực; đưa policy kết thúc trận và cập nhật Elo vào trusted authority/service.
3. Chốt host migration/disconnect/forfeit/draw, timeout, trận hủy, reconnect, version mismatch và chống kết quả giả trước khi mở xếp hạng thật.
4. Migrate Elo/history local chỉ như seed không xác minh hoặc bỏ; không nâng rating client local thành rating cạnh tranh có giá trị.
5. Tạo season, reset policy, bảng hạng, lịch sử 1v1 và lưu audit/replay metadata theo mức tối thiểu.

### Giai đoạn 5 — Bạn bè, chat và moderation

1. Tìm người theo UID/tên, lời mời/accept/decline, presence và block.
2. Lưu hội thoại/tin nhắn với cursor, unread state, trạng thái gửi/lỗi và đồng bộ nhiều thiết bị.
3. Áp dụng giới hạn tần suất, chặn hai chiều theo policy, report, retention/xóa dữ liệu và công cụ hỗ trợ/moderation.
4. Tích hợp push notification chỉ sau khi chốt nền tảng và sự đồng ý của người dùng.

### Giai đoạn 6 — Nội dung live ops, vận hành và phát hành

1. Đưa news/events/feature flags/catalog version lên cấu hình có kiểm soát; có cache/fallback khi offline.
2. Thiết lập backup định kỳ, kiểm tra restore, cảnh báo lỗi API/DB, dashboard giao dịch và quy trình xử lý gian lận/hỗ trợ.
3. Chạy staging với hai client, tải đồng thời, mạng chập chờn, retry, hết phiên, rollback migration và khôi phục backup.
4. Rollout theo nhóm nhỏ; đối chiếu chênh lệch save/số dư/kết quả, có kill switch trước khi bỏ local fallback.

## 7. Chuyển dữ liệu local hiện có

1. Thêm abstraction repository trước, giữ nguyên API UI trong bước đầu để thay backend mà không thiết kế lại scene.
2. Khi đăng nhập lần đầu, đọc `PlayerProgress` (`DATN.PlayerProgress.v1`), `ShopProgress` (`DATN.Shop.v1`) và `ranked-ladder.json` từ local; validate schema/range và hiện rõ dữ liệu nào sẽ được nhập.
3. Gửi import operation có ID duy nhất; server tự quyết trường nào nhận. Retry cùng operation không nhân đôi run, gems, items hay Elo.
4. Nếu đã có cloud data, hiển thị lựa chọn/summary có quy tắc: campaign lấy best record; inventory/balance không tự cộng mù quáng; ranked local không xác minh thì không dùng làm rating chính thức.
5. Sau khi server xác nhận, lưu `lastSyncedAt`/server version và giữ local cache. Không xóa file/save cũ đến khi rollout ổn định và đã kiểm tra phục hồi.

## 8. Bảo mật, riêng tư và độ tin cậy

- Phân quyền theo `user_id` từ token đã xác thực; không tin ID do client tự gửi.
- Bảo vệ admin bằng role/MFA; secrets chỉ ở secret store/CI variables, không commit App ID secret, DB password, signing key hay auth token.
- Mã xác minh/reset phải hết hạn, dùng một lần, giới hạn thử và không tiết lộ email có tồn tại hay không.
- Giới hạn thao tác tên, tìm người, chat, shop và match result; dùng audit event cho đổi quyền, kinh tế và kết quả cạnh tranh.
- Backup mã hóa và định kỳ diễn tập restore; retention/minimization cho email, chat, report, IP và telemetry cần được chốt theo nền tảng/thị trường phát hành.
- Lập threat model riêng cho economy/ranked: sửa client, replay request, duplicate purchase, giả mạo kết quả, account takeover, spam và khai thác room/session.

## 9. Điều kiện nghiệm thu trước khi coi DB là dùng thật

- Người chơi đăng ký/xác minh/đăng nhập/reset/logout được; session hết hạn và lỗi mạng có UI đúng.
- Cùng tài khoản vào hai thiết bị nhận cùng profile/progress/inventory/equipment; thiết bị offline không làm mất hoặc tự nhân đôi dữ liệu.
- Hai request mua đồng thời không thể tiêu vượt số dư; retry không trừ/cộng hai lần; lịch sử ledger truy vết được.
- Người chơi không thể tự cấp tiền/item, đổi tên trước hạn, mở khóa campaign hoặc sửa Elo/result bằng request client.
- Photon session đóng/mất kết nối không làm thất lạc match record; kết quả lặp không áp Elo lần hai.
- Friend/block/chat permissions, report, pagination, rate limit và retention chạy theo policy đã chốt.
- Có migration rehearsal, backup restore rehearsal, dashboard/cảnh báo và quy trình rollback/forward-fix; thử staging ít nhất hai client.
- Không phát hành thông tin xác thực mặc định dùng chung. `admin / 123456` chỉ dùng cho auth preview local, không có trong production seed.

## 10. Quyết định cần chốt trước giai đoạn 0

1. Backend/auth/database provider và ngân sách vận hành.
2. Có cho chơi guest/offline không; guest link account và cách xử lý progress conflict.
3. Shop chỉ dùng currency kiếm trong game hay sẽ có top-up tiền thật; nền tảng phát hành nào.
4. Chính sách migrate số dư/vật phẩm/Elo đang có trong save demo.
5. Chat lưu trong bao lâu, người chơi có được xóa tin/tài khoản không và phạm vi moderation.
6. Kết quả ranked do host Photon hiện tại xác nhận theo tiêu chí nào; cần server-authoritative match simulation hay backend chỉ xác thực report.
7. Mục tiêu người dùng đồng thời, nền tảng/khu vực phát hành, retention và thời hạn lưu log.

## 11. Phạm vi bước đầu được đề xuất

Triển khai theo thứ tự **auth/profile → campaign cloud save → economy/shop → ranked results/Elo → friends/chat → live ops**. Trước tiên dựng dev/staging, chọn auth và DB, rồi hoàn thiện auth + profile + import save; chưa mở purchase thật hoặc xếp hạng thật cho tới khi economy và match-result authority qua tiêu chí nghiệm thu.

Tài liệu liên quan: [GDD tổng thể](GDD_Tower_Defense_Master.md), [Photon Fusion integration context](../PROJECT_CONTEXT.md).
