using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public sealed class RankedEntryUi : RankedFrontUi
    {
        [SerializeField] private bool overview;
        [SerializeField] private bool standings;
        [SerializeField] private Sprite[] troopIcons;
        [SerializeField] private Sprite[] towerIcons;
        private static readonly string[] TierMarks = { "I", "II", "III", "IV", "V", "VI" };
        private static readonly Vector2[] Shield =
        {
            new Vector2(.5f, 0), new Vector2(.1f, .27f), new Vector2(0, .76f),
            new Vector2(.23f, 1), new Vector2(.77f, 1), new Vector2(1, .76f), new Vector2(.9f, .27f)
        };
        private static readonly Vector2[] Gem =
        {
            new Vector2(.5f, 0), new Vector2(0, .5f), new Vector2(.5f, 1), new Vector2(1, .5f)
        };
        private const float SlideDuration = .72f;
        private const float ImpactDuration = .14f;
        private const float SeamTop = .559f;
        private const float SeamBottom = .409f;
        private static readonly Color Seam = new Color32(166, 145, 95, 255);
        private static readonly Color TopShade = new Color32(168, 177, 151, 255);
        private static readonly Color LowerShade = new Color32(60, 77, 62, 255);

        private IEnumerator Start()
        {
            Prepare();
            if (standings)
            {
                BuildStandings();
                yield return FadeIn();
            }
            else if (overview)
            {
                BuildOverview();
                yield return FadeIn();
            }
            else
            {
                yield return BuildModePicker();
            }
        }

        private IEnumerator BuildModePicker()
        {
            Backdrop(transform, null, Ink, Ink);
            var offline = FullRect(transform, "Left Door — Campaign");
            var online = FullRect(transform, "Right Door — Ranked");
            var forest = Theme.Get("menu/bg");
            Draw(offline, new[] { Vector2.zero, Vector2.up, new Vector2(SeamTop, 1), new Vector2(SeamBottom, 0) },
                forest != null ? forest.texture : null, TopShade, LowerShade);
            Draw(online, new[] { new Vector2(SeamBottom, 0), new Vector2(SeamTop, 1), Vector2.one, Vector2.right },
                arena, TopShade, LowerShade);
            var seamPoints = new[] { new Vector2(SeamBottom - .001f, 0),
                new Vector2(SeamTop - .001f, 1), new Vector2(SeamTop + .001f, 1), new Vector2(SeamBottom + .001f, 0) };
            var seamRect = FullRect(online, "Diagonal Seam");
            Draw(seamRect, seamPoints, null, Seam, Seam);

            Mode(offline, -430, flag, Gold, "PHÓ BẢN", "Chiến dịch offline", "CHƠI PHÓ BẢN", OpenCampaign);
            Mode(online, 400, seal, Teal, "ĐẤU HẠNG 1v1", "Đấu trường Công Thủ", "VÀO SẢNH ĐẤU HẠNG",
                () => GuiNavigation.Go("RankedOverview", showLoadingOverlay: false));

            var header = FullRect(transform, "Header");
            Header(header, "CHỌN CHẾ ĐỘ", GuiNavigation.MenuHome);
            // The header arrives at the impact after the two rigid panels meet.
            header.gameObject.SetActive(false);

            Canvas.ForceUpdateCanvases();
            float distance = ((RectTransform)transform).rect.width * .62f;
            offline.anchoredPosition = Vector2.left * distance;
            online.anchoredPosition = Vector2.right * distance;
            yield return null;
            float elapsed = 0f;
            while (elapsed < SlideDuration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                float t = Mathf.Clamp01(elapsed / SlideDuration);
                float remaining = distance * (1 - t * (.35f + .65f * t));
                offline.anchoredPosition = Vector2.left * remaining;
                online.anchoredPosition = Vector2.right * remaining;
                yield return null;
            }

            offline.anchoredPosition = online.anchoredPosition = Vector2.zero;
            header.gameObject.SetActive(true);
            var seam = seamRect.GetComponent<RankedPanelGraphic>();
            elapsed = 0f;
            while (elapsed < ImpactDuration)
            {
                float glow = 1 - elapsed / ImpactDuration;
                var tint = Color.Lerp(Seam, new Color(1f, .95f, .73f), glow);
                seam.Configure(seamPoints, null, tint, tint);
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                yield return null;
            }
            seam.Configure(seamPoints, null, Seam, Seam);
            EnableControls();
        }

        private void Mode(Transform side, float x, Texture icon, Color accent, string title, string subtitle,
            string action, UnityEngine.Events.UnityAction open)
        {
            Crest(side, icon, 150, new Vector2(x, 55), accent);
            Caption(side, "Mode Name", title, new Vector2(440, 75), new Vector2(x, -95), 58, Cream);
            Caption(side, "Mode Description", subtitle, new Vector2(420, 36), new Vector2(x, -151), 24, accent);
            Control(side, "Mode Action", action, new Vector2(374, 69), new Vector2(x, -292), open, 27);
        }

        private static void OpenCampaign()
        {
            if (!GuiNavigation.Go("Difficulty", showLoadingOverlay: false)) return;
            GuiNavigation.PendingLevel = CampaignMapProgress.SceneName;
            GuiNavigation.ReturnScene = "ModeSelect";
            GuiNavigation.CampaignReturnScene = "ModeSelect";
        }

        private void BuildOverview()
        {
            Backdrop(transform, arena, TopShade, LowerShade);
            Art(transform, "Swamp Tree", tree, 680, new Vector2(-450, -13));
            Art(transform, "Swamp Guardian", boss, 300, new Vector2(-346, -9));
            Header(transform, "ĐẤU HẠNG 1V1", "ModeSelect");
            Caption(transform, "Arena Name", "ĐẦM LẦY ĐỘC", new Vector2(690, 72), new Vector2(-385, -245),
                49, Cream, UnityEngine.TextAnchor.MiddleLeft);
            Caption(transform, "Arena Rules", "20 máu mỗi nhà  ·  Tối đa 7 phút", new Vector2(620, 40),
                new Vector2(-420, -302), 25, Cream, UnityEngine.TextAnchor.MiddleLeft);

            var at = new Vector2(435, 35);
            int score = RankedSession.Rating(PlayerName());
            int tier = RankedTiers.Tier(score);
            Color accent = RankedTiers.Colors[tier];
            Banner(transform, new Vector2(450, 500), at, Moss, accent);
            var badge = TdGuiScreen.Button(transform, "Rank Badge", null, new Vector2(236, 219), at + Vector2.up * 80);
            badge.image.color = Color.clear;
            RankEmblem(badge.transform, tier, 170);
            badge.onClick.AddListener(() => { GuiAudio.Click(); OpenTierGallery(score); });
            Caption(transform, "Rating Label", RankedTiers.Names[tier].ToUpperInvariant(), new Vector2(400, 42),
                at + Vector2.down * 64, 32, accent);
            Caption(transform, "Rating", score.ToString(), new Vector2(400, 74), at + Vector2.down * 129, 65, Cream);
            Control(transform, "Room ID", "✎  ID PHÒNG", new Vector2(212, 53), new Vector2(300, 374), OpenRoomCode, 21);
            Control(transform, "Roster", "THÁP & LÍNH", new Vector2(218, 53), new Vector2(545, 374), OpenRoster, 21);
            Control(transform, "Enter Ranked Room", "ĐẤU HẠNG", new Vector2(382, 70), new Vector2(at.x, -316),
                () => GuiNavigation.Go("RankedLobby", showLoadingOverlay: false), 30);
        }

        private RectTransform Modal(string title, Vector2 size)
        {
            var root = FullRect(transform, title);
            var shade = Plate(root, "Dismiss Area", Vector2.zero, Vector2.zero, new Color(0, 0, 0, .68f));
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.raycastTarget = true;
            var board = TdGuiScreen.Picture(root, "Wood Board", Theme.Get("settings/table"), size, Vector2.zero);
            var page = board.rectTransform;
            Caption(page, "Title", title, new Vector2(size.x - 140, 65), new Vector2(0, size.y / 2 - 62), 35, Cream);
            var close = TdGuiScreen.Button(page, "Close", Theme.Get("levels/button_close"), new Vector2(54, 54),
                new Vector2(size.x / 2 - 51, size.y / 2 - 55));
            close.onClick.AddListener(() => { GuiAudio.Click(); root.gameObject.SetActive(false); Destroy(root.gameObject); });
            return page;
        }

        private void OpenTierGallery(int score)
        {
            var page = Modal("BẬC ĐẤU HẠNG", new Vector2(1250, 665));
            var gallery = TdGuiScreen.Rect(page, "Tier Gallery", new Vector2(1100, 392), new Vector2(0, 1));
            Plate(gallery, "Metal Trim", gallery.sizeDelta + Vector2.one * 6, Vector2.zero, new Color32(165, 114, 69, 255));
            var viewport = FullRect(gallery, "Lighting Viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            var backdrop = FullRect(viewport, "Tier Lighting").gameObject.AddComponent<RankedGalleryBackdrop>();
            var currentTier = RankedTiers.Tier(score);
            int selected = currentTier;
            int count = RankedTiers.Names.Length;
            var displays = new RectTransform[count];
            var steps = new Image[count];
            var range = Caption(page, "Elo Range", "", new Vector2(520, 46), new Vector2(0, -234), 27, Cream);
            Caption(page, "Own Rating", $"Của bạn  ·  {RankedTiers.Names[currentTier]}  ·  {score} Elo",
                new Vector2(1000, 38), new Vector2(0, -278), 22, RankedTiers.Colors[currentTier]);

            var previous = GalleryArrow(gallery, "Previous Tier", "levels/button_left", -493);
            var next = GalleryArrow(gallery, "Next Tier", "levels/button_right", 493);
            previous.onClick.AddListener(() => { GuiAudio.Click(); Show(selected - 1); });
            next.onClick.AddListener(() => { GuiAudio.Click(); Show(selected + 1); });
            for (int tier = 0; tier < count; tier++)
            {
                var display = TdGuiScreen.Rect(gallery, RankedTiers.Names[tier], new Vector2(345, 300), Vector2.zero);
                displays[tier] = display;
                var emblem = TdGuiScreen.Rect(display, "Badge", Vector2.one * 230, new Vector2(0, 30));
                RankEmblem(emblem, tier, 215);
                Caption(display, "Tier Name", RankedTiers.Names[tier].ToUpperInvariant(), new Vector2(345, 48),
                    new Vector2(0, -125), 36, RankedTiers.Colors[tier]);
                steps[tier] = Plate(gallery, "Tier Step", new Vector2(23, 5), new Vector2((tier - (count - 1) / 2f) * 29, -181), Gold);
            }
            Show(currentTier);

            void Show(int tier)
            {
                selected = Mathf.Clamp(tier, 0, count - 1);
                backdrop.ShowTier(selected);
                previous.interactable = selected > 0;
                next.interactable = selected + 1 < count;
                range.text = RankedTiers.EloRange(selected);
                for (int i = 0; i < count; i++)
                {
                    int offset = i - selected;
                    var display = displays[i];
                    display.gameObject.SetActive(Mathf.Abs(offset) <= 1);
                    display.anchoredPosition = new Vector2(offset * 336, offset == 0 ? 14 : 0);
                    display.localScale = Vector3.one * (offset == 0 ? 1f : .69f);
                    steps[i].color = offset == 0 ? RankedTiers.Colors[i] : new Color32(99, 92, 68, 255);
                }
            }
        }

        private Button GalleryArrow(Transform parent, string name, string sprite, float x) =>
            TdGuiScreen.Button(parent, name, Theme.Get(sprite), new Vector2(64, 64), new Vector2(x, 31));

        private void RankEmblem(Transform parent, int tier, float size)
        {
            Color metal = RankedTiers.Colors[tier];
            var center = Vector2.zero;
            for (int ornament = 0; ornament < tier; ornament++)
            {
                float x = (ornament - (tier - 1) * .5f) * size * .19f;
                var at = new Vector2(x, size * (.48f - Mathf.Abs(x) / size * .21f));
                Draw(TdGuiScreen.Rect(parent, "Ornament", new Vector2(size * .16f, size * .32f), at), Gem, null, Cream, metal);
            }
            if (tier >= 2)
            {
                var wing = new Vector2(size * .3f, size * .49f);
                Draw(TdGuiScreen.Rect(parent, "Left Ornament", wing, new Vector2(-size * .42f, size * .04f)), Gem, null, metal, Ink);
                Draw(TdGuiScreen.Rect(parent, "Right Ornament", wing, new Vector2(size * .42f, size * .04f)), Gem, null, metal, Ink);
            }
            var shield = new Vector2(size * .83f, size);
            Draw(TdGuiScreen.Rect(parent, "Shield Shadow", shield + Vector2.one * 7, center + Vector2.down * 4), Shield, null, Ink, Ink);
            Draw(TdGuiScreen.Rect(parent, "Shield Rim", shield, center), Shield, null, Color.Lerp(metal, Cream, .58f), metal);
            Draw(TdGuiScreen.Rect(parent, "Shield", shield - Vector2.one * 14, center + Vector2.up * 2), Shield, null,
                Color.Lerp(metal, Moss, .73f), Ink);
            Art(parent, "Castle Seal", seal, size * .48f, new Vector2(0, size * .085f));
            Caption(parent, "Tier Mark", TierMarks[tier], new Vector2(size * .5f, size * .22f),
                new Vector2(0, -size * .23f), Mathf.RoundToInt(size * .15f), metal);
        }

        private void OpenRoomCode()
        {
            var page = Modal("ID PHÒNG", new Vector2(590, 325));
            var code = Input(page, "Room Code", "Nhập ID 5 số", "", new Vector2(406, 66), new Vector2(0, 18));
            code.contentType = InputField.ContentType.IntegerNumber;
            code.characterLimit = 5;
            var status = Caption(page, "Status", "", new Vector2(490, 35), new Vector2(0, -38), 21, Cream);
            Control(page, "Join by ID", "VÀO PHÒNG", new Vector2(262, 63), new Vector2(0, -98), () =>
            {
                if (GuiNavigation.Loading) return;
                var session = RankedSession.Ensure();
                if (!session.JoinRoom(PlayerName(), code.text))
                {
                    status.text = session.Status;
                    return;
                }
                if (!GuiNavigation.Go("RankedLobby", showLoadingOverlay: false)) session.Cancel();
            }, 24);
        }

        private void OpenRoster()
        {
            var page = Modal("THÁP & LÍNH", new Vector2(930, 700));
            Caption(page, "Owned Troops", "QUÁI SỞ HỮU", new Vector2(735, 38), new Vector2(0, 214), 25, Gold, TextAnchor.MiddleLeft);
            Caption(page, "Towers", "THÁP PHÒNG THỦ", new Vector2(735, 38), new Vector2(0, -43), 25, Gold, TextAnchor.MiddleLeft);
            string[] troops = { "Lính thường", "Lính nhanh", "Lính giáp" };
            string[] towers = { "Tháp cung", "Tháp phép", "Tháp đá" };
            var frame = Theme.Get("levels/btton_empty");
            for (int i = 0; i < troops.Length; i++)
            {
                float x = (i - 1) * 246;
                RosterTile(page, frame, troopIcons[i], troops[i], $"{RankedRules.TroopCost(i)} NL", new Vector2(x, 105), Teal);
                RosterTile(page, frame, towerIcons[i], towers[i], $"{RankedRules.TowerCost(i + 1)} vàng", new Vector2(x, -152), Gold);
            }
        }

        private static void RosterTile(Transform page, Sprite frame, Sprite icon, string name, string price, Vector2 at, Color accent)
        {
            TdGuiScreen.Picture(page, name + " Frame", frame, new Vector2(154, 154), at);
            TdGuiScreen.Picture(page, name + " Icon", icon, new Vector2(113, 113), at).preserveAspect = true;
            Caption(page, name, name, new Vector2(212, 35), at + Vector2.down * 94, 24, Cream);
            Caption(page, name + " Cost", price, new Vector2(195, 33), at + Vector2.down * 126, 22, accent);
        }

        private void BuildStandings()
        {
            Backdrop(transform, arena, TopShade, LowerShade);
            Header(transform, "BẢNG XẾP HẠNG ĐỈNH CAO", "RankedOverview");
            TdGuiScreen.Picture(transform, "Wood Board", Theme.Get("settings/table"), new Vector2(1120, 650), new Vector2(0, 4));
            Caption(transform, "Columns", "HẠNG             NGƯỜI CHƠI", new Vector2(920, 51), new Vector2(0, 265), 23, Cream, TextAnchor.MiddleLeft);
            Caption(transform, "Elo Column", "ELO", new Vector2(140, 51), new Vector2(375, 265), 23, Cream);
            var entries = RankedLadder.Standings();
            if (entries.Count == 0)
                Caption(transform, "Empty", "Chưa có kết quả đấu hạng trên máy này.", new Vector2(880, 90), new Vector2(0, 42), 30, Cream);

            var viewport = Plate(transform, "Standings", new Vector2(930, 418), new Vector2(0, 14), Ink);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var rows = TdGuiScreen.Rect(viewport.transform, "Rows", new Vector2(930, Mathf.Max(418, entries.Count * 57)), Vector2.zero);
            rows.anchorMin = rows.anchorMax = new Vector2(.5f, 1);
            rows.pivot = new Vector2(.5f, 1);
            scroll.content = rows;
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport.raycastTarget = entries.Count > 0;
            viewport.enabled = entries.Count > 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                float y = rows.sizeDelta.y / 2 - 29 - 57 * i;
                int tier = RankedTiers.Tier(entry.rating);
                Color color = RankedTiers.Colors[tier];
                Plate(rows, "Row", new Vector2(928, 52), new Vector2(0, y), i % 2 == 0 ? Moss : Ink);
                Caption(rows, "Position", (i + 1).ToString(), new Vector2(85, 47), new Vector2(-410, y), 24, color);
                Caption(rows, "Player", entry.name, new Vector2(421, 47), new Vector2(-140, y), 24, Cream, TextAnchor.MiddleLeft);
                Caption(rows, "Tier", RankedTiers.Names[tier], new Vector2(200, 47), new Vector2(155, y), 23, color, TextAnchor.MiddleLeft);
                Caption(rows, "Rating", entry.rating.ToString(), new Vector2(140, 47), new Vector2(375, y), 25, color);
            }

            string name = PlayerName();
            int rating = RankedSession.Rating(name);
            int place = entries.FindIndex(entry => string.Equals(entry.name, name, System.StringComparison.OrdinalIgnoreCase)) + 1;
            string position = place == 0 ? "Chưa xếp hạng" : $"Hạng {place}";
            Caption(transform, "Own Rating", $"{position}  ·  {RankedTiers.Names[RankedTiers.Tier(rating)]}  ·  {rating} Elo",
                new Vector2(940, 58), new Vector2(0, -249), 25, Gold);
        }
    }
}
