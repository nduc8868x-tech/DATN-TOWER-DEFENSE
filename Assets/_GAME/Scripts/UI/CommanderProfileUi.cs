using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public sealed class CommanderProfileUi : RankedUi
    {
        public const string SceneName = "CommanderProfile";
        private static readonly Color Gold = new Color32(231, 190, 114, 255);
        private static readonly Color Panel = new Color32(36, 40, 29, 255);
        private static readonly Color Row = new Color32(47, 50, 36, 255);
        private static readonly Color Green = new Color32(34, 50, 40, 255);
        private static readonly Color PaperInk = new Color32(65, 40, 25, 255);
        private static readonly string[] Tabs = { "Tổng quan", "Lịch sử đấu", "Phó bản" };
        private static readonly string[] Filters = { "Đấu hạng 1v1", "Phòng riêng", "Phó bản" };
        private static readonly string[] Levels =
        {
            "Tiền Đồn", "Rừng Nấm Pha Lê", "Hẻm Núi Tử Ảnh", "Tàn Tích Cổ Ngữ",
            "Làng Giới Tuyến", "Sa Mạc Xương Trắng", "Đèo Tuyết", "Đầm Lầy Độc", "Lòng Núi Lửa"
        };

        [Serializable]
        private struct Avatar
        {
            public string title;
            public Texture2D texture;
            public Rect uv;
        }

        [SerializeField] private Texture2D arena, map, seal, flag, skull;
    [SerializeField] private Sprite parchment;
        [SerializeField] private Avatar[] avatars;
        private readonly Button[] tabs = new Button[Tabs.Length];
        private RectTransform page, modal;
        private Text playerName, rankName, rankElo;
        private RawImage playerAvatar;
        private Texture2D customAvatar, draftAvatar;
        private byte[] draftBytes;
        private bool campaignBanner;
        private int tab, historyFilter, avatarChoice;
        private Button modalSource;

        private void Start()
        {
            SetBackdrop(.78f);
            GuiAudio.Ensure();
            if (PlayerProgress.Data.avatar == PlayerAvatarFile.Custom) customAvatar = PlayerAvatarFile.Load();

            var header = Plate(transform, "Header", new Vector2(1504, 82), new Vector2(0, 383), Panel);
            var back = TdGuiScreen.Button(header.transform, "Quay lại", Theme.Get("levels/button_left"),
                new Vector2(58, 58), new Vector2(-707, 0));
            string returnTo=GuiNavigation.ReturnScene==CommandCampUi.SceneName?CommandCampUi.SceneName:"MainMenu";
            back.onClick.AddListener(() => { GuiAudio.Click(); GuiNavigation.Go(returnTo); });
            Left(header.transform, "Hồ sơ Chỉ huy", 475, 63, -421, 0, 42, Cream);

            var side = TdGuiScreen.Rect(transform, "Profile and navigation", new Vector2(356, 706), new Vector2(-574, -28));
            var sign = TdGuiScreen.Picture(side, "Profile plate", Theme.Get("difficulty/button_empty_2"),
                new Vector2(356, 139), new Vector2(0, 274));
            var avatarButton = Flat(sign.transform, "Đổi ảnh đại diện", "", new Vector2(96, 96), new Vector2(-105, 0), Green, ShowAvatarEditor);
            playerAvatar = Texture(avatarButton.transform, "Avatar", null, new Vector2(86, 86), Vector2.zero);
            playerName = Left(sign.transform, "", 199, 45, 57, 18, 31, Cream);
            playerName.resizeTextForBestFit = true;
            playerName.resizeTextMinSize = 14;
            playerName.resizeTextMaxSize = 31;
            Flat(sign.transform, "Đổi tên", "Đổi tên", new Vector2(134, 38), new Vector2(24, -26), Wood, () => ShowNameEditor());

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                var button = Flat(side, Tabs[i], "", new Vector2(347, 62), new Vector2(0, 158 - i * 75), Panel, () => OpenTab(index));
                Texture(button.transform, "Icon", i == 0 ? seal : i == 1 ? skull : flag, new Vector2(34, 37), new Vector2(-143, 0));
                Left(button.transform, Tabs[i], 253, 50, 19, 0, 25, Cream);
                tabs[i] = button;
            }

            var rank = Flat(side, "Chi tiết Elo", "", new Vector2(347, 106), new Vector2(0, -289), Panel, ShowRank);
            Texture(rank.transform, "Rank emblem", seal, new Vector2(65, 65), new Vector2(-124, 0));
            rankName = Left(rank.transform, "", 218, 36, 30, 21, 21, Gold);
            rankElo = Left(rank.transform, "", 218, 45, 30, -19, 31, Cream);

            RefreshIdentity();
            OpenTab(0);
        }

        private void OnDestroy()
        {
            if (customAvatar != null) Destroy(customAvatar);
            if (draftAvatar != null) Destroy(draftAvatar);
        }

        private void RefreshIdentity()
        {
            playerName.text = PlayerProgress.DisplayName;
            SetAvatar(playerAvatar, PlayerProgress.Data.avatar, customAvatar);
            int rating = RankedLadder.Rating(PlayerProgress.DisplayName);
            rankName.text = "Bậc " + RankedTiers.Names[RankedTiers.Tier(rating)];
            rankElo.text = Points(rating) + " Elo";
        }

        private void OpenTab(int index)
        {
            tab = index;
            for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == index ? new Color32(104, 72, 44, 255) : Panel;
            if (page != null) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            page = TdGuiScreen.Rect(transform, Tabs[index], new Vector2(1112, 700), new Vector2(196, -28));
            if (tab == 0) Overview();
            else if (tab == 1) History();
            else Campaign();
        }

        private void Overview()
        {
            var banner = Texture(page, "Trưng bày", campaignBanner ? map : arena, new Vector2(1110, 520), new Vector2(0, 75));
            FitCrop(banner);
            Plate(page, "Caption fade", new Vector2(1110, 182), new Vector2(0, -94), new Color(.07f, .10f, .06f, .88f));
            Left(page, campaignBanner ? "9 màn Phó bản" : "Đấu hạng 1v1", 900, 38, -81, -49, 26, Gold);
            Left(page, campaignBanner ? "Bản đồ chiến dịch" : "Đầm Lầy Độc", 900, 65, -81, -100, 54, Cream);
            Flat(page, "Đấu trường", "Đấu trường", new Vector2(173, 41), new Vector2(-445, -156),
                campaignBanner ? Panel : Wood, () => ChangeBanner(false));
            Flat(page, "Bản đồ chiến dịch", "Bản đồ chiến dịch", new Vector2(240, 41), new Vector2(-227, -156),
                campaignBanner ? Wood : Panel, () => ChangeBanner(true));

            var profile = RankedLadder.Profile(PlayerProgress.DisplayName);
            int wins = profile?.wins ?? 0;
            int matches = wins + (profile?.losses ?? 0) + (profile?.draws ?? 0);
            Stat(-370, matches.ToString(), "Trận xếp hạng");
            Stat(0, matches > 0 ? string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:0.#}%", wins * 100f / matches) : "—", "Tỷ lệ thắng");
            Stat(370, $"{PlayerProgress.TotalStars}/27", "Sao Phó bản");
        }

        private void ChangeBanner(bool showCampaign)
        {
            if (campaignBanner == showCampaign) return;
            campaignBanner = showCampaign;
            OpenTab(0);
        }

        private void Stat(int x, string value, string label)
        {
            var panel = Plate(page, label, new Vector2(366, 108), new Vector2(x, -245), Panel);
            Caption(panel.transform, "Value", value, new Vector2(345, 61), new Vector2(0, 16), 41, Gold);
            Caption(panel.transform, "Label", label, new Vector2(345, 34), new Vector2(0, -28), 23, Cream);
        }

        private void History()
        {
            Plate(page, "Board", new Vector2(1110, 690), Vector2.zero, Panel);
            Left(page, "Lịch sử đấu", 510, 52, -272, 301, 38, Cream);
            for (int i = 0; i < Filters.Length; i++)
            {
                int filter = i;
                Flat(page, Filters[i], Filters[i], new Vector2(191, 46), new Vector2(-425 + i * 203, 232),
                    i == historyFilter ? Wood : Row, () => { historyFilter = filter; OpenTab(1); });
            }

            const int rowHeight = 77;
            if (historyFilter == 2)
            {
                var runs = PlayerProgress.Data.campaignRuns;
                var list = Scroll(page, "Campaign history", new Vector2(1040, 520), new Vector2(0, -63), runs.Count * rowHeight);
                for (int i = 0; i < runs.Count; i++)
                {
                    var run = runs[i];
                    string title = StageTitle(run.scene);
                    string result = run.stars > 0 ? $"Thắng · {run.stars}/3 sao" : "Thua";
                    HistoryRow(list, i, rowHeight, flag, title, DateLabel(run.endedAt), result, () =>
                        ShowDetails(title, ("Kết quả", result), ("Mạng còn lại", run.lives.ToString()),
                            ("Độ khó", new[] { "Dễ", "Thường", "Khó" }[Mathf.Clamp(run.difficulty, 0, 2)]), ("Thời điểm", DateLabel(run.endedAt))));
                }
                if (runs.Count == 0) EmptyHistory();
                return;
            }

            bool rated = historyFilter == 0;
            var matches = RankedLadder.Profile(PlayerProgress.DisplayName)?.matches;
            int count = matches?.FindAll(match => match.ranked == rated).Count ?? 0;
            var rows = Scroll(page, "Match history", new Vector2(1040, 520), new Vector2(0, -63), count * rowHeight);
            int row = 0;
            if (matches != null)
                foreach (var match in matches)
                {
                    if (match.ranked != rated) continue;
                    string result = match.result > 0 ? "Thắng" : match.result < 0 ? "Thua" : "Hòa";
                    string score = rated ? $"{match.delta:+0;-0;0} Elo" : "Không tính Elo";
                    HistoryRow(rows, row++, rowHeight, seal, match.opponent, DateLabel(match.endedAt), $"{result} · {score}", () =>
                        ShowDetails(match.opponent, ("Kết quả", result), ("Máu nhà", $"{match.homeHp} – {match.awayHp}"),
                            ("Thời lượng", $"{match.duration / 60:00}:{match.duration % 60:00}"),
                            ("Elo", rated ? $"{Points(match.elo - match.delta)} → {Points(match.elo)}" : score),
                            ("Thời điểm", DateLabel(match.endedAt))));
                }
            if (count == 0) EmptyHistory();
        }

        private void EmptyHistory() => Caption(page, "Empty", "Chưa có trận nào được lưu ở chế độ này.",
            new Vector2(930, 65), new Vector2(0, 5), 28, Cream);

        private void HistoryRow(RectTransform list, int row, int height, Texture2D icon, string title,
            string date, string result, UnityAction open)
        {
            var button = ScrollRow(list, row * height, height, title, open);
            Texture(button.transform, "Icon", icon, new Vector2(42, 48), new Vector2(-458, 0));
            Left(button.transform, title, 490, 35, -170, 13, 27, Cream);
            Left(button.transform, date, 490, 28, -170, -18, 20, Cream);
            Caption(button.transform, "Result", result + "   ›", new Vector2(360, 58), new Vector2(301, 0), 23, Gold, TextAnchor.MiddleRight);
        }

        private void Campaign()
        {
            Plate(page, "Board", new Vector2(1110, 690), Vector2.zero, Panel);
            Left(page, "Tiến độ Phó bản", 550, 52, -248, 302, 38, Cream);
            Caption(page, "Stars", $"{PlayerProgress.TotalStars}/27 sao", new Vector2(260, 50), new Vector2(390, 303), 28, Gold, TextAnchor.MiddleRight);
            const int mapHeight = 300;
            const int rowHeight = 75;
            var list = Scroll(page, "Campaign map and levels", new Vector2(1040, 580), new Vector2(0, -35), mapHeight + Levels.Length * rowHeight);
            var preview = Texture(list, "Bản đồ chiến dịch", map, new Vector2(1010, 282), Vector2.zero);
            PlaceAtTop(preview.rectTransform, 1, 282);
            FitCrop(preview);
            for (int i = 0; i < Levels.Length; i++)
            {
                int level = i + 1;
                string title = Levels[i];
                string scene = $"Level{level:00}";
                int stars = PlayerProgress.Stars(scene);
                bool unlocked = CampaignMapProgress.IsUnlocked(i, scene);
                string status = unlocked ? $"{stars}/3 sao" : "Chưa mở";
                var button = ScrollRow(list, mapHeight + i * rowHeight, rowHeight, title, () =>
                {
                    if (unlocked) ShowDetails(title, ("Màn", level.ToString()), ("Kỷ lục", status));
                    else ShowDetails(title, ("Trạng thái", status), ("Điều kiện", "Hoàn thành " + Levels[level - 2]));
                });
                Texture(button.transform, "Flag", flag, new Vector2(34, 46), new Vector2(-459, 0)).color =
                    unlocked ? Color.white : new Color(.57f, .57f, .57f, 1);
                Left(button.transform, $"{level:00}    {title}", 750, 55, -63, 0, 25, Cream);
                Caption(button.transform, "Progress", status + "   ›", new Vector2(175, 54), new Vector2(397, 0), 23, Gold, TextAnchor.MiddleRight);
            }
        }

        private void ShowRank()
        {
            var panel = OpenModal("Đấu hạng 1v1", 666, 459);
            var profile = RankedLadder.Profile(PlayerProgress.DisplayName);
            int rating = RankedLadder.Rating(PlayerProgress.DisplayName);
            int tier = RankedTiers.Tier(rating);
            var banner = Texture(panel, "Đầm Lầy Độc", arena, new Vector2(590, 143), new Vector2(0, 49));
            FitCrop(banner);
            Plate(panel, "Rank shading", new Vector2(590, 143), new Vector2(0, 49), new Color(.05f, .1f, .06f, .78f));
            Texture(panel, "Rank emblem", seal, new Vector2(113, 113), new Vector2(-209, 48));
            Left(panel, "Bậc " + RankedTiers.Names[tier], 389, 41, 54, 81, 28, RankedTiers.Colors[tier]);
            Left(panel, Points(rating) + " Elo", 389, 66, 54, 26, 52, Cream);

            int next = RankedTiers.NextThreshold(tier);
            Left(panel, next > 0 ? $"Bậc tiếp theo · {RankedTiers.Names[tier + 1]} ở {Points(next)} Elo" : "Đã đạt bậc cao nhất",
                574, 32, 0, -54, 24, Cream);
            int from = RankedTiers.LowerThreshold(tier);
            float progress = next > 0 ? Mathf.InverseLerp(from, next, rating) : 1;
            Plate(panel, "Track", new Vector2(568, 12), new Vector2(0, -82), Ink);
            if (progress > 0)
                Plate(panel, "Progress", new Vector2(568 * progress, 12), new Vector2(284 * (progress - 1), -82), Gold);
            var paper = Paper(panel, 583, 88, -142);
            RankCount(paper, -188, "Thắng", profile?.wins ?? 0);
            RankCount(paper, 0, "Thua", profile?.losses ?? 0);
            RankCount(paper, 188, "Hòa", profile?.draws ?? 0);
        }

        private static void RankCount(Transform parent, int x, string label, int value)
        {
            Caption(parent, "Count", value.ToString(), new Vector2(158, 41), new Vector2(x, 12), 31, PaperInk);
            Caption(parent, "Label", label, new Vector2(158, 29), new Vector2(x, -20), 19, PaperInk);
        }

        private void ShowDetails(string title, params (string label, string value)[] fields)
        {
            int height = Mathf.Max(244, 136 + fields.Length * 48);
            var panel = OpenModal(title, 666, height);
            var paper = Paper(panel, 589, height - 114, -25);
            for (int i = 0; i < fields.Length; i++)
            {
                float y = (fields.Length - 1) * 24 - i * 48;
                Left(paper, fields[i].label, 236, 44, -153, y, 24, PaperInk);
                Caption(paper, "Value", fields[i].value, new Vector2(317, 46), new Vector2(109, y), 24, PaperInk, TextAnchor.MiddleRight);
            }
        }

        private void ShowNameEditor(string draft = null)
        {
            if (DateTime.UtcNow < PlayerProgress.RenameAvailableAt)
            {
                ShowDetails("Đổi tên", ("Tên hiện tại", PlayerProgress.DisplayName),
                    ("Có thể đổi lại từ", PlayerProgress.RenameAvailableAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm")),
                    ("Giới hạn", "Một lần mỗi 30 ngày"));
                return;
            }
            var panel = OpenModal("Đổi tên", 675, 408);
            var paper = Paper(panel, 594, 193, 6);
            Left(paper, "Tên mới", 520, 30, 0, 63, 24, PaperInk);
            var field = Plate(paper, "Tên mới", new Vector2(525, 52), new Vector2(0, 18), new Color32(255, 242, 204, 255));
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field;
            input.textComponent = Left(field.transform, "", 502, 49, 0, 0, 27, PaperInk);
            input.characterLimit = 20;
            input.text = draft ?? PlayerProgress.DisplayName;
            Left(paper, "Một lần đổi tên mỗi 30 ngày.", 520, 40, 0, -41, 23, PaperInk);
            var error = Caption(panel, "Thông báo", "", new Vector2(572, 42), new Vector2(0, -112), 19, Cream);
            UnityAction review = () =>
            {
                if (PlayerProgress.CanRenameTo(input.text, out string name, out string reason)) ConfirmName(name);
                else error.text = reason;
            };
            input.onSubmit.AddListener(_ => review());
            WoodButton(panel, "Hủy", -98, -162, CloseModal);
            WoodButton(panel, "Tiếp tục", 105, -162, review);
            input.Select();
            input.ActivateInputField();
        }

        private void ConfirmName(string name)
        {
            var panel = OpenModal("Xác nhận đổi tên", 675, 383);
            var paper = Paper(panel, 594, 155, 5);
            Caption(paper, "Thay đổi tên", $"{PlayerProgress.DisplayName}  →  {name}", new Vector2(536, 54), new Vector2(0, 31), 27, PaperInk);
            Caption(paper, "Điều kiện", "Bạn sẽ có thể đổi tên lại sau 30 ngày.", new Vector2(526, 52), new Vector2(0, -30), 23, PaperInk);
            var error = Caption(panel, "Thông báo", "", new Vector2(569, 41), new Vector2(0, -101), 19, Cream);
            WoodButton(panel, "Quay lại", -105, -151, () => ShowNameEditor(name));
            WoodButton(panel, "Xác nhận", 105, -151, () =>
            {
                if (SupabaseAuthClient.HasSession)
                {
                    error.text = "Đang lưu tên lên tài khoản...";
                    SupabaseGameDataClient.Rename(name, (ok, message) =>
                    {
                        if (!this) return;
                        if (!ok) { if (error) error.text = message; return; }
                        PlayerProgress.ApplyCloudRename(name);
                        FinishRename();
                    });
                    return;
                }
                if (!PlayerProgress.TryRename(name, out string reason)) { error.text = reason; return; }
                FinishRename();

                void FinishRename()
                {
                    RefreshIdentity();
                    if (tab == 1) OpenTab(1);
                    CloseModal();
                }
            });
        }

        private void ShowAvatarEditor()
        {
            ClearDraft();
            avatarChoice = PlayerProgress.Data.avatar;
            var panel = OpenModal("Ảnh đại diện", 853, 539);
            Plate(panel, "Avatar frame", new Vector2(169, 169), new Vector2(-301, 46), Green);
            var preview = Texture(panel, "Avatar preview", null, new Vector2(151, 151), new Vector2(-301, 46));
            var choices = new Button[avatars.Length];
            var feedback = Caption(panel, "Thông báo", "", new Vector2(710, 36), new Vector2(0, -169), 20, Cream);

            void Select()
            {
                SetAvatar(preview, avatarChoice, draftAvatar != null ? draftAvatar : customAvatar);
                for (int j = 0; j < choices.Length; j++) choices[j].image.color = j == avatarChoice ? new Color32(135, 96, 56, 255) : Green;
                feedback.text = "";
            }

            for (int i = 0; i < avatars.Length; i++)
            {
                int index = i;
                var button = Flat(panel, avatars[i].title, "", new Vector2(113, 138),
                    new Vector2(-139 + i % 5 * 122, 68 - i / 5 * 146), Green,
                    () => { ClearDraft(); avatarChoice = index; Select(); });
                var icon = Texture(button.transform, "Portrait", null, new Vector2(88, 88), new Vector2(0, 16));
                SetAvatar(icon, index, null);
                Caption(button.transform, "Name", avatars[i].title, new Vector2(107, 39), new Vector2(0, -46), 17, Cream);
                choices[i] = button;
            }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            WoodButton(panel, "Chọn ảnh từ máy", -102, -216, () =>
            {
                byte[] bytes = PlayerAvatarFile.Pick(out string reason);
                if (bytes == null) { feedback.text = reason; return; }
                var texture = PlayerAvatarFile.Decode(bytes);
                if (texture == null) { feedback.text = "Không mở được ảnh, hoặc ảnh lớn hơn 4096 pixel mỗi cạnh."; return; }
                ClearDraft();
                draftBytes = bytes;
                draftAvatar = texture;
                avatarChoice = PlayerAvatarFile.Custom;
                Select();
            }, 226);
#endif
            WoodButton(panel, "Lưu ảnh", 129, -216, () =>
            {
                if (draftBytes != null && !PlayerAvatarFile.Save(draftBytes)) { feedback.text = "Chưa lưu được ảnh đại diện."; return; }
                if (SupabaseAuthClient.HasSession && avatarChoice != PlayerAvatarFile.Custom)
                {
                    feedback.text = "Đang lưu ảnh đại diện...";
                    SupabaseGameDataClient.SetAvatar(avatarChoice, (ok, message) =>
                    {
                        if (!this) return;
                        if (!ok) { if (feedback) feedback.text = message; return; }
                        CommitAvatar();
                    });
                    return;
                }
                CommitAvatar();

                void CommitAvatar()
                {
                if (draftAvatar != null)
                {
                    if (customAvatar != null) Destroy(customAvatar);
                    customAvatar = draftAvatar;
                    draftAvatar = null;
                }
                PlayerProgress.Data.avatar = avatarChoice;
                PlayerProgress.Store();
                RefreshIdentity();
                CloseModal();
                }
            });
            Select();
        }

        private void SetAvatar(RawImage image, int choice, Texture2D custom)
        {
            if (choice == PlayerAvatarFile.Custom && custom != null)
            {
                image.texture = custom;
                FitCrop(image);
                return;
            }
            var avatar = avatars[Mathf.Clamp(choice, 0, avatars.Length - 1)];
            image.texture = avatar.texture;
            image.uvRect = avatar.uv;
        }

        private void ClearDraft()
        {
            if (draftAvatar != null) Destroy(draftAvatar);
            draftAvatar = null;
            draftBytes = null;
        }

        private RectTransform OpenModal(string title, int width, int height)
        {
            var eventSystem = EventSystem.current;
            if (modal == null && eventSystem != null)
                modalSource = eventSystem.currentSelectedGameObject?.GetComponent<Button>();
            if (modal != null) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); }
            if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
            modal = Plate(transform, "Modal", new Vector2(5000, 3500), Vector2.zero, new Color(.04f, .06f, .04f, .83f)).rectTransform;
            modal.GetComponent<Image>().raycastTarget = true;
            var panel = TdGuiScreen.Picture(modal, "Wood frame", Theme.Get("settings/table"), new Vector2(width, height), Vector2.zero).rectTransform;
            var heading = Left(panel, title, width - 116, 52, -25, height * .5f - 53, 34, Cream);
            heading.resizeTextForBestFit = true;
            heading.resizeTextMinSize = 17;
            heading.resizeTextMaxSize = 34;
            var close = TdGuiScreen.Button(panel, "Đóng", Theme.Get("settings/button_close"), new Vector2(51, 51),
                new Vector2(width * .5f - 51, height * .5f - 52));
            close.onClick.AddListener(() => { GuiAudio.Click(); CloseModal(); });
            return panel;
        }

        private void CloseModal()
        {
            ClearDraft();
            if (modal == null) return;
            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal = null;
            if (modalSource != null && modalSource.isActiveAndEnabled) modalSource.Select();
            modalSource = null;
        }

        private RectTransform Paper(Transform parent, int width, int height, float y)
        {
            return TdGuiScreen.Picture(parent, "Parchment", parchment, new Vector2(width, height), new Vector2(0, y)).rectTransform;
        }

        private Button WoodButton(Transform parent, string label, int x, int y, UnityAction action, int width = 179)
        {
            var size = new Vector2(width, 52);
            var button = TdGuiScreen.Button(parent, label, Theme.Get("difficulty/button_empty_2"), size, new Vector2(x, y));
            Caption(button.transform, "Label", label, size - new Vector2(16, 3), Vector2.zero, 24, Cream);
            button.onClick.AddListener(() => { GuiAudio.Click(); action(); });
            return button;
        }

        private static Button Flat(Transform parent, string name, string label, Vector2 size, Vector2 at, Color color, UnityAction action)
        {
            var button = TdGuiScreen.Button(parent, name, null, size, at);
            button.image.color = color;
            if (label.Length > 0) Caption(button.transform, "Label", label, size, Vector2.zero, 23, Cream);
            button.onClick.AddListener(() => { GuiAudio.Click(); action(); });
            return button;
        }

        private static Text Left(Transform parent, string value, int width, int height, float x, float y, int font, Color color) =>
            Caption(parent, "Label", value, new Vector2(width, height), new Vector2(x, y), font, color, TextAnchor.MiddleLeft);

        private static RectTransform Scroll(Transform parent, string name, Vector2 size, Vector2 position, int contentHeight)
        {
            var frame = Plate(parent, name, size, position, Panel);
            frame.raycastTarget = true;
            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            var viewport = TdGuiScreen.Rect(frame.transform, "Viewport", new Vector2(size.x - 29, size.y), new Vector2(-11, 0));
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = TdGuiScreen.Rect(viewport, "Rows", new Vector2(viewport.rect.width, Mathf.Max(size.y, contentHeight)), Vector2.zero);
            content.anchorMin = content.anchorMax = new Vector2(.5f, 1);
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45;
            if (contentHeight > size.y)
            {
                var track = Plate(frame.transform, "Track", new Vector2(16, size.y), new Vector2(size.x * .5f - 9, 0), Ink);
                track.raycastTarget = true;
                var bearing = TdGuiScreen.Rect(track.transform, "Sliding Area", Vector2.zero, Vector2.zero);
                bearing.anchorMin = Vector2.zero;
                bearing.anchorMax = Vector2.one;
                var handle = Plate(bearing, "Handle", Vector2.zero, Vector2.zero, Gold);
                handle.raycastTarget = true;
                var scrollbar = track.gameObject.AddComponent<Scrollbar>();
                scrollbar.handleRect = handle.rectTransform;
                scrollbar.targetGraphic = handle;
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
                scroll.verticalScrollbar = scrollbar;
                scroll.verticalNormalizedPosition = 1;
            }
            return content;
        }

        private static Button ScrollRow(RectTransform list, int top, int height, string title, UnityAction action)
        {
            var row = Flat(list, title, "", new Vector2(list.rect.width - 2, height - 5), Vector2.zero, Row, action);
            PlaceAtTop((RectTransform)row.transform, top, height - 5);
            return row;
        }

        private static void PlaceAtTop(RectTransform value, int top, int height)
        {
            value.anchorMin = value.anchorMax = new Vector2(.5f, 1);
            value.anchoredPosition = new Vector2(0, -top - height * .5f);
        }

        private static void FitCrop(RawImage image)
        {
            float fit = image.rectTransform.rect.width / image.rectTransform.rect.height;
            float aspect = (float)image.texture.width / image.texture.height;
            float cropWidth = Mathf.Min(1, fit / aspect);
            float cropHeight = Mathf.Min(1, aspect / fit);
            image.uvRect = new Rect((1 - cropWidth) * .5f, (1 - cropHeight) * .5f, cropWidth, cropHeight);
        }

        private static string StageTitle(string scene) => int.TryParse(scene?.Replace("Level", ""), out int n) &&
            n > 0 && n <= Levels.Length ? Levels[n - 1] : scene;

        private static string DateLabel(long ticks) => ticks > 0 && ticks <= DateTime.MaxValue.Ticks
            ? new DateTime(ticks, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy  HH:mm") : "—";

        private static string Points(int value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
    }
}
