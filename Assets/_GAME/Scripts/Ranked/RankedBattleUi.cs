using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public sealed class RankedBattleUi : RankedUi
    {
        [SerializeField] private RawImage terrain;
        [SerializeField] private Texture2D flag;
        [SerializeField] private Sprite buildPad;
        [SerializeField] private Sprite[] soldierArt, projectileArt;
        [SerializeField] private GameObject buildMenuPrefab;
        [SerializeField] private GameObject[] towerPrefabs;
        [SerializeField] private Sprite orderFrame;

        private static readonly Vector2 ViewSize = new Vector2(1600, 900);
        private static readonly string[] GroupNames = { "Thường", "Nhanh", "Giáp" };
        private const int WalkFrames = 4;
        private readonly Dictionary<int, March> marches = new Dictionary<int, March>();
        private readonly List<int> retired = new List<int>();
        private readonly Board[] boards = new Board[2];
        private readonly Button[] send = new Button[3], build = new Button[3];
        private static readonly string[] BuyNames = { "BuyArrow", "BuyMagic", "BuyRock" };
        private RankedSession session;
        private Text clock, ownHud, enemyHud, gold, meter, order, hint, warning;
        private Image energyFill;
        private RectTransform buildMenu;
        private RankedRouteGuide guide;
        private int pendingPurchase = -1, dragLane = -1;
        private bool dragging;
        private Button upgrade, camp, leave;
        private Transform overlay;
        private int slot = -1, lane = -1, frame;

        private sealed class Board
        {
            public RectTransform squads;
            public Button[] plots;
            public Image[] pads;
            public RectTransform[] anchors;
            public GameObject[] towerViews;
            public int[] displayedTowers;
            public Text[] levels;
            public ShotView[] shots;
            public int side;
        }

        private sealed class ShotView
        {
            public Image image;
            public int tick, type;
            public float elapsed;
            public Vector2 origin, target;
        }

        private sealed class March
        {
            public RectTransform rect;
            public Button button;
            public readonly Image[] units = new Image[3];
            public Text signal;
            public int seen;
            public Vector2 position;
        }

        private void Start()
        {
            session = RankedSession.Ensure();
            GuiAudio.Ensure();
            SetBackdrop(1);
            // The authored terrain also previews the map in the Unity scene.
            terrain.transform.SetAsLastSibling();
            if (session.State == null)
            {
                Dialog("PHÒNG ĐÃ ĐÓNG", "Tạo hoặc vào phòng từ sảnh đấu trường.", false);
                return;
            }

            if (session.Side == 1) terrain.uvRect = new Rect(1, 0, -1, 1);
            terrain.raycastTarget = true;
            BindPointer(terrain.gameObject, EventTriggerType.PointerClick, _ => ClearBuildSelection());
            var routeLayer = TdGuiScreen.Rect(transform, "Route Highlight", ViewSize, Vector2.zero);
            guide = routeLayer.gameObject.AddComponent<RankedRouteGuide>();
            guide.raycastTarget = false;
            boards[0] = CreateBoard("Your Field", session.Side, true);
            boards[1] = CreateBoard("Opponent Field", 1 - session.Side, false);
            CreateHud();
            CreateBuildMenu();
            session.BattleReady();
        }

        private Board CreateBoard(string name, int side, bool local)
        {
            var root = TdGuiScreen.Rect(transform, name, ViewSize, Vector2.zero);
            int count = RankedField.PlotCount;
            var board = new Board
            {
                side = side, plots = new Button[count], pads = new Image[count],
                anchors = new RectTransform[count], towerViews = new GameObject[count],
                displayedTowers = new int[count], levels = new Text[count], shots = new ShotView[count]
            };

            Vector2 baseAt = MapPoint(RankedField.Base(side));
            var baseFlag = Texture(root, local ? "Route Drag Handle" : "Enemy Base Flag",
                flag, new Vector2(66, 76), baseAt + new Vector2(0, 57));
            baseFlag.color = local ? Teal : Red;
            Caption(root, "Base Label", local ? "NHÀ BẠN" : "NHÀ ĐỊCH", new Vector2(134, 32),
                baseAt + new Vector2(0, -66), 20, Cream);
            if (local)
            {
                baseFlag.raycastTarget = true;
                BindPointer(baseFlag.gameObject, EventTriggerType.BeginDrag, OnRouteDrag);
                BindPointer(baseFlag.gameObject, EventTriggerType.Drag, OnRouteDrag);
                BindPointer(baseFlag.gameObject, EventTriggerType.EndDrag, OnRouteDrop);
            }

            for (int i = 0; i < count; i++)
            {
                int index = i;
                var position = MapPoint(RankedField.Plot(i, side));
                RectTransform anchor;
                if (local)
                {
                    var button = TdGuiScreen.Button(root, "Plot " + i, null, new Vector2(88, 80), position);
                    button.image.color = new Color(1, 1, 1, .01f);
                    button.onClick.AddListener(() => { GuiAudio.Click(); SelectPlot(index); });
                    anchor = (RectTransform)button.transform;
                    var pad = TdGuiScreen.Picture(anchor, "Build Pad", buildPad, new Vector2(67, 53), Vector2.zero);
                    pad.preserveAspect = true;
                    board.plots[i] = button;
                    board.pads[i] = pad;
                }
                else anchor = TdGuiScreen.Rect(root, "Tower Anchor " + i, Vector2.zero, position);
                board.anchors[i] = anchor;
                board.levels[i] = Caption(anchor, "Level", "", new Vector2(40, 26), new Vector2(0, -17), 16, Cream);
            }

            board.squads = TdGuiScreen.Rect(root, "Marching Units", Vector2.zero, Vector2.zero);
            var shots = TdGuiScreen.Rect(root, "Shots", Vector2.zero, Vector2.zero);
            for (int i = 0; i < board.shots.Length; i++)
            {
                var image = TdGuiScreen.Picture(shots, "Projectile " + i, null, new Vector2(24, 24), Vector2.zero);
                image.preserveAspect = true;
                image.enabled = false;
                board.shots[i] = new ShotView { image = image };
            }
            return board;
        }

        private Vector2 MapPoint(RankedField.Point point)
        {
            if (session.Side == 1) point = RankedField.Mirror(point);
            return new Vector2((point.x / RankedField.Width - .5f) * ViewSize.x,
                (.5f - point.y / RankedField.Height) * ViewSize.y);
        }

        private static void BindPointer(GameObject target, EventTriggerType type, System.Action<PointerEventData> action)
        {
            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(data => action((PointerEventData)data));
            trigger.triggers.Add(entry);
        }

        private void OnRouteDrag(PointerEventData pointer)
        {
            if (session.State == null || session.State.winner != -2) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(terrain.rectTransform, pointer.position,
                pointer.pressEventCamera, out var local)) return;
            if (!dragging) ClearBuildSelection();
            dragging = true;
            dragLane = local.x < -495 || Mathf.Abs(local.y + 5) < 54 ? -1 : local.y > -5 ? 0 : 1;
            guide.Show(dragLane, true);
        }

        private void OnRouteDrop(PointerEventData pointer)
        {
            OnRouteDrag(pointer);
            if (dragging && dragLane >= 0)
            {
                lane = dragLane;
                GuiAudio.Click();
            }
            dragging = false;
            dragLane = -1;
            guide.Show(lane, false);
        }

        private void CreateHud()
        {
            var overview = Texture(transform, "Minimap", terrain.texture, new Vector2(235, 132), new Vector2(-661, 354));
            overview.uvRect = terrain.uvRect;
            Plate(overview.transform, "Your Base Dot", new Vector2(10, 10), new Vector2(-91, 0), Teal);
            Plate(overview.transform, "Enemy Base Dot", new Vector2(10, 10), new Vector2(91, 0), Red);
            Plate(transform, "Score", new Vector2(620, 52), new Vector2(0, 412), Ink);
            ownHud = Caption(transform, "Your Health", "", new Vector2(200, 44), new Vector2(-199, 412), 21, Teal);
            clock = Caption(transform, "Match Clock", "", new Vector2(213, 44), new Vector2(0, 412), 19, Cream);
            enemyHud = Caption(transform, "Enemy Health", "", new Vector2(200, 44), new Vector2(199, 412), 21, Red);
            leave = Control(transform, "Leave Battle", "RỜI TRẬN", new Vector2(123, 43), new Vector2(706, 412), ConfirmLeave, 18);
            warning = Caption(transform, "Incoming Warnings", "", new Vector2(550, 31), new Vector2(0, 356), 19, Red);

            Plate(transform, "Camp Background", new Vector2(321, 56), new Vector2(-622, -397), Ink);
            gold = Caption(transform, "Gold", "", new Vector2(100, 48), new Vector2(-726, -397), 19, Cream);
            camp = Control(transform, "Upgrade Camp", "NÂNG TRẠI  80 V", new Vector2(186, 43), new Vector2(-573, -397),
                () => session.Order("camp"), 17);

            var fillAt = new Vector2(515, -309);
            Plate(transform, "Energy Background", new Vector2(144, 29), fillAt, Ink);
            energyFill = Plate(transform, "Energy Fill", new Vector2(144, 29), fillAt, new Color32(46, 115, 90, 255));
            energyFill.rectTransform.pivot = new Vector2(0, .5f);
            energyFill.rectTransform.anchoredPosition = fillAt - Vector2.right * 72;
            meter = Caption(transform, "Energy", "", new Vector2(144, 30), fillAt, 18, Cream);
            hint = Caption(transform, "Attack Hint", "", new Vector2(190, 29), new Vector2(686, -309), 17, Cream);
            for (int i = 0; i < send.Length; i++)
            {
                int kind = i;
                var button = TdGuiScreen.Button(transform, "Send " + GroupNames[i], orderFrame,
                    new Vector2(96, 93), new Vector2(517 + 104 * i, -380));
                button.onClick.AddListener(() => { GuiAudio.Click(); session.Order("send", lane, kind); });
                var soldier = TdGuiScreen.Picture(button.transform, "Soldier", soldierArt[i * WalkFrames],
                    new Vector2(58, 55), new Vector2(0, 10));
                soldier.preserveAspect = true;
                Caption(button.transform, "Cost", $"{GroupNames[i]} · {RankedRules.TroopCost(i)}",
                    new Vector2(100, 28), new Vector2(0, -31), 15, Cream);
                send[i] = button;
            }
            order = Caption(transform, "Order Feedback", "", new Vector2(580, 34), new Vector2(0, -384), 19, Teal);
        }

        private void CreateBuildMenu()
        {
            buildMenu = (RectTransform)Instantiate(buildMenuPrefab, transform, false).transform;
            buildMenu.name = "Ranked Build Menu";
            buildMenu.localScale = Vector3.one * .84f;
            var buildView = buildMenu.GetComponent<BuildMenuSelectionView>();
            buildView.enabled = false;
            buildView.Hide();
            foreach (string path in new[] { "BuySp", "Sell", "RallyButton" })
                buildMenu.Find(path).gameObject.SetActive(false);
            for (int i = 0; i < build.Length; i++)
                build[i] = BindBuildButton(BuyNames[i], i + 1);
            upgrade = BindBuildButton("Upgrade", 0);
            buildMenu.gameObject.SetActive(false);
        }

        private Button BindBuildButton(string path, int type)
        {
            var button = buildMenu.Find(path).GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                GuiAudio.Click();
                if (slot < 0) return;
                if (pendingPurchase != type)
                {
                    pendingPurchase = type;
                    return;
                }
                session.Order(type == 0 ? "upgrade" : "build", slot, type);
                ClearBuildSelection();
            });
            return button;
        }

        private void SelectPlot(int index)
        {
            if (!session.Ready || session.State.winner != -2) return;
            if (slot == index) { ClearBuildSelection(); return; }
            slot = index;
            pendingPurchase = -1;
            buildMenu.anchoredPosition = MapPoint(RankedField.Plot(slot, session.Side));
            buildMenu.gameObject.SetActive(true);
            RefreshBuildMenu(session.State.players[session.Side]);
        }

        private void ClearBuildSelection()
        {
            slot = pendingPurchase = -1;
            if (buildMenu != null) buildMenu.gameObject.SetActive(false);
        }

        private void RefreshBuildMenu(RankedPlayer me)
        {
            if (slot < 0) return;
            int level = me.levels[slot];
            for (int i = 0; i < build.Length; i++)
                SetBuildOption(build[i], level == 0, RankedRules.TowerCost(i + 1), pendingPurchase == i + 1, me.gold);
            SetBuildOption(upgrade, level > 0 && level < 3, RankedRules.UpgradeCost(level), pendingPurchase == 0, me.gold);
        }

        private static void SetBuildOption(Button button, bool visible, int cost, bool pending, int gold)
        {
            button.gameObject.SetActive(visible);
            if (!visible) return;
            button.interactable = gold >= cost;
            button.GetComponent<BuildPurchaseButtonView>().Refresh(button, cost + " V", pending);
        }

        private void Update()
        {
            if (boards[0] == null) return;
            var state = session.State;
            if (state == null)
            {
                if (overlay == null) Dialog("MẤT KẾT NỐI", session.Status, false);
                return;
            }

            var me = state.players[session.Side];
            var opponent = state.players[1 - session.Side];
            bool active = state.winner == -2;
            int seconds = (RankedRules.Limit - state.tick + RankedRules.Rate - 1) / RankedRules.Rate;
            string phase = state.tick < RankedRules.Prep ? $"Chuẩn bị {(RankedRules.Prep - state.tick + 9) / 10}s" :
                state.tick >= RankedRules.DoubleDamage ? "Xuyên nhà ×2" : state.tick >= RankedRules.Surge ? "Hồi NL +7/s" : "Giao tranh";
            clock.text = $"{seconds / 60:00}:{seconds % 60:00}   ·   {phase}";
            ownHud.text = $"{me.name}   {me.hp}/20";
            enemyHud.text = $"{opponent.name}   {opponent.hp}/20";
            gold.text = $"{me.gold} V";
            meter.text = $"{me.energy}/{me.capacity} NL";
            energyFill.rectTransform.sizeDelta = new Vector2(144 * (me.energy / (float)me.capacity), 29);
            RefreshBoards(state);
            RefreshMarch(state, me);
            order.text = session.Status ?? "";

            bool canOrder = active && session.Ready;
            camp.interactable = canOrder && me.capacity < 80 && me.gold >= RankedRules.CampCost;
            SetCaption(camp, me.capacity == 80 ? "TRẠI CẤP 2" : "NÂNG TRẠI  80 V");
            for (int i = 0; i < send.Length; i++)
                send[i].interactable = canOrder && lane >= 0 && state.tick >= RankedRules.Prep &&
                    me.energy >= RankedRules.TroopCost(i);
            hint.text = lane < 0 ? "Kéo cờ chọn nhánh" : lane == 0 ? "Nhánh trên" : "Nhánh dưới";
            if (canOrder) RefreshBuildMenu(me);
            else ClearBuildSelection();

            if (active) return;
            leave.interactable = false;
            if (overlay != null && overlay.name == "Confirm Leave") CloseDialog();
            if (overlay == null)
            {
                string title = state.winner == -1 ? "HÒA" : state.winner == session.Side ? "CHIẾN THẮNG" : "THẤT BẠI";
                ShowMatchResult(state, title);
            }
        }

        private void RefreshBoards(RankedState state)
        {
            int a = 0, b = 0;
            foreach (var squad in state.squads)
            {
                if (squad.owner == session.Side || squad.warning <= 0) continue;
                if (squad.lane == 0) a += squad.count;
                else b += squad.count;
            }
            warning.text = a + b == 0 ? "" : $"QUÂN ĐỊCH SẮP TỚI   ·   A {a}    B {b}";
            foreach (var board in boards)
            {
                var player = state.players[board.side];
                bool local = board.side == session.Side;
                for (int i = 0; i < board.anchors.Length; i++)
                {
                    int level = player.levels[i];
                    int type = player.towers[i];
                    if (local)
                    {
                        board.pads[i].enabled = level == 0;
                        board.pads[i].color = slot == i ? Color.yellow : Color.white;
                    }
                    int appearance = type == 0 ? 0 : (type - 1) * 2 + Mathf.Min(2, level);
                    if (appearance != board.displayedTowers[i])
                    {
                        if (board.towerViews[i] != null) Destroy(board.towerViews[i]);
                        board.towerViews[i] = appearance > 0 ? CreateTowerView(board.anchors[i], towerPrefabs[appearance - 1]) : null;
                        board.displayedTowers[i] = appearance;
                    }
                    board.levels[i].text = level > 0 ? level.ToString() : "";
                    UpdateShot(board.shots[i], player.shots[i], board.side, i, type);
                }
            }
        }

        private static GameObject CreateTowerView(RectTransform anchor, GameObject prefab)
        {
            const float pixelsPerWorldUnit = 49;
            var view = TdGuiScreen.Rect(anchor, "Built Tower", Vector2.zero, Vector2.zero);
            var renderers = prefab.GetComponentsInChildren<SpriteRenderer>();
            System.Array.Sort(renderers, (a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
            foreach (var renderer in renderers)
            {
                var sprite = renderer.sprite;
                if (sprite == null || !renderer.enabled) continue;
                // Read the campaign prefab artwork without instantiating its solo combat scripts.
                Matrix4x4 toAnchor = Matrix4x4.Scale(prefab.transform.localScale) *
                    prefab.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Vector3 center = toAnchor.MultiplyPoint3x4(sprite.bounds.center);
                Vector3 scale = toAnchor.lossyScale;
                var picture = TdGuiScreen.Picture(view, renderer.name, sprite,
                    new Vector2(sprite.bounds.size.x * Mathf.Abs(scale.x), sprite.bounds.size.y * Mathf.Abs(scale.y)) * pixelsPerWorldUnit,
                    (Vector2)center * pixelsPerWorldUnit);
                picture.rectTransform.localRotation = toAnchor.rotation;
                picture.rectTransform.localScale = new Vector3(renderer.flipX ? -1 : 1, renderer.flipY ? -1 : 1, 1);
                picture.color = renderer.color;
            }
            return view.gameObject;
        }

        private void UpdateShot(ShotView effect, RankedShot shot, int side, int slotIndex, int type)
        {
            if (shot.tick > effect.tick)
            {
                effect.tick = shot.tick;
                effect.type = type;
                effect.elapsed = 0;
                effect.origin = MapPoint(RankedField.Plot(slotIndex, side)) + new Vector2(0, 42);
                effect.target = MapPoint(RankedField.Position(1 - side, shot.lane, shot.progress)) + new Vector2(0, 12);
                effect.image.sprite = projectileArt[type - 1];
                effect.image.enabled = true;
            }
            if (!effect.image.enabled) return;

            effect.elapsed += Time.unscaledDeltaTime;
            float fraction = Mathf.Clamp01(effect.elapsed / (effect.type == RankedRules.Stone ? .42f : .24f));
            var direction = effect.target - effect.origin;
            effect.image.rectTransform.anchoredPosition = Vector2.Lerp(effect.origin, effect.target, fraction) +
                Vector2.up * (Mathf.Sin(Mathf.PI * fraction) * (effect.type == RankedRules.Stone ? 60 : 10));
            effect.image.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            effect.image.enabled = fraction < 1;
        }

        private March CreateMarch(Board board, RankedSquad squad)
        {
            int id = squad.id;
            var march = new March { position = MapPoint(RankedField.Position(squad.owner, squad.lane, squad.progress)) };
            if (squad.owner == session.Side)
            {
                march.button = TdGuiScreen.Button(board.squads, "Squad " + id, null, new Vector2(93, 64), Vector2.zero);
                march.button.image.color = new Color(1, 1, 1, .01f);
                march.button.onClick.AddListener(() => { GuiAudio.Click(); session.Order("redirect", id); });
                march.rect = (RectTransform)march.button.transform;
            }
            else march.rect = TdGuiScreen.Rect(board.squads, "Enemy Squad " + id, Vector2.zero, Vector2.zero);
            for (int i = 0; i < march.units.Length; i++)
            {
                march.units[i] = TdGuiScreen.Picture(march.rect, "Unit " + i, null,
                    new Vector2(53, 53), new Vector2(-i * 22, 7 - i * 5));
                march.units[i].preserveAspect = true;
            }
            march.signal = Caption(march.rect, "Route Signal", "", new Vector2(160, 30), new Vector2(18, 42), 20, Cream);
            return march;
        }

        private void RefreshMarch(RankedState state, RankedPlayer me)
        {
            frame++;
            foreach (var squad in state.squads)
            {
                bool own = squad.owner == session.Side;
                var board = own ? boards[1] : boards[0];
                if (!marches.TryGetValue(squad.id, out var march))
                {
                    march = CreateMarch(board, squad);
                    marches.Add(squad.id, march);
                }
                bool queued = squad.warning > 0 && squad.progress == 0 && !squad.redirected;
                bool redirect = state.winner == -2 && own && !squad.redirected && squad.warning == 0 &&
                    squad.progress < RankedRules.Fork && me.energy >= RankedRules.RedirectCost;
                if (march.button != null)
                {
                    march.button.interactable = redirect;
                    march.button.image.raycastTarget = redirect;
                }
                string route = squad.lane == 0 ? "A" : "B";
                march.signal.text = squad.warning > 0 ? (squad.redirected ? "ĐỔI › " : "ĐẾN › ") + route :
                    redirect ? "ĐỔI TUYẾN" : "";
                march.signal.color = own ? Teal : Red;
                int step = Mathf.FloorToInt(Time.unscaledTime * 9) % WalkFrames;
                Vector2 at = MapPoint(RankedField.Position(squad.owner, squad.lane, squad.progress));
                Vector2 next = MapPoint(RankedField.Position(squad.owner, squad.lane, squad.progress + .015f));
                for (int i = 0; i < march.units.Length; i++)
                {
                    var unit = march.units[i];
                    unit.enabled = !queued && i < squad.count;
                    if (!unit.enabled) continue;
                    int sprite = squad.kind * WalkFrames + (squad.warning > 0 ? 0 : (step + i) % WalkFrames);
                    unit.sprite = soldierArt[sprite];
                    float face = next.x < at.x - .5f ? -1 : 1;
                    unit.rectTransform.localScale = new Vector3(face, 1, 1);
                    unit.rectTransform.anchoredPosition = new Vector2(-i * 23 * face, 7 - i * 6);
                }
                if (queued) at += new Vector2((own ? 1 : -1) * (73 + (squad.id % 3) * 24), 27 + 21 * squad.lane);
                march.position = Vector2.Lerp(march.position, at, Mathf.Min(1, Time.unscaledDeltaTime * 15));
                march.rect.anchoredPosition = march.position + new Vector2(0, (own ? -10 : 10) + 6 * (squad.id % 3 - 1));
                march.seen = frame;
            }
            foreach (var pair in marches)
                if (pair.Value.seen != frame) retired.Add(pair.Key);
            foreach (int id in retired)
            {
                Destroy(marches[id].rect.gameObject);
                marches.Remove(id);
            }
            retired.Clear();
        }

        private void ConfirmLeave()
        {
            if (overlay == null) Dialog("RỜI TRẬN?", "Rời trận đang diễn ra tính là thua.", true);
        }

        private void CloseDialog()
        {
            Destroy(overlay.gameObject);
            overlay = null;
        }

        private void Dialog(string title, string summary, bool confirm)
        {
            var panel = TdGuiScreen.Rect(transform, confirm ? "Confirm Leave" : "Result", ViewSize, Vector2.zero);
            overlay = panel;
            Plate(panel, "Backdrop", new Vector2(5000, 3000), Vector2.zero, new Color(.04f, .04f, .03f, .78f)).raycastTarget = true;
            Plate(panel, "Trim", new Vector2(710, 324), Vector2.zero, Cream);
            Plate(panel, "Dialog Board", new Vector2(702, 316), Vector2.zero, Wood);
            Caption(panel, "Outcome", title, new Vector2(650, 75), new Vector2(0, 86), 46, confirm ? Red : Teal);
            Caption(panel, "Summary", summary, new Vector2(635, 118), new Vector2(0, -12), 26, Cream);
            if (confirm)
            {
                Control(panel, "Cancel Leave", "Ở LẠI", new Vector2(218, 55), new Vector2(-134, -104), CloseDialog);
                Control(panel, "Confirm Forfeit", "CHỊU THUA", new Vector2(218, 55), new Vector2(134, -104), () =>
                {
                    session.Order("forfeit");
                    if (session.State != null && session.State.tick == 0 && session.State.winner == -2)
                        session.ReturnToLobby();
                });
            }
            else Control(panel, "Return to Lobby", "VỀ SẢNH 1V1", new Vector2(254, 57), new Vector2(0, -104), session.ReturnToLobby);
        }

        private void ShowMatchResult(RankedState state, string title)
        {
            var root = TdGuiScreen.Rect(transform, "Online Match Result", ViewSize, Vector2.zero);
            overlay = root;
            // Keep the final battlefield visible behind the result, including the built towers.
            Plate(root, "Battlefield Dim", new Vector2(5000, 3000), Vector2.zero,
                new Color(.025f, .035f, .025f, .72f)).raycastTarget = true;
            bool victory = state.winner == session.Side;
            string art = victory ? "win/" : "failed/";
            var frame = TdGuiScreen.Picture(root, "Wood Result Board", Theme.Get(art + "table"),
                new Vector2(1230, 740), Vector2.zero);
            frame.raycastTarget = true;
            Caption(root, "Result Title", title, new Vector2(930, 94), new Vector2(0, 298), 69,
                victory ? new Color32(255, 213, 112, 255) : new Color32(231, 188, 163, 255));
            Caption(root, "Result Mode", state.rated ? "ĐẤU HẠNG 1V1" : "PHÒNG RIÊNG 1V1",
                new Vector2(620, 42), new Vector2(0, 230), 25, Cream);

            string duration = $"{state.tick / RankedRules.Rate / 60:00}:{state.tick / RankedRules.Rate % 60:00}";
            ResultSide(root, state.players[session.Side], -286, state.rated, duration);
            ResultSide(root, state.players[1 - session.Side], 286, state.rated, duration);
            Caption(root, "Versus", "VS", new Vector2(108, 70), new Vector2(0, 0), 43, Cream);
            if (state.forfeited)
                Caption(root, "Forfeit Note", "TRẬN KẾT THÚC DO MỘT NGƯỜI RỜI TRẬN",
                    new Vector2(840, 33), new Vector2(0, -258), 20, Cream);
            var back = TdGuiScreen.Button(root, "Return to Lobby", Theme.Get("shop/button_empty"),
                new Vector2(320, 76), new Vector2(0, -323));
            Caption(back.transform, "Caption", "VỀ SẢNH", new Vector2(282, 63), Vector2.zero, 31, Cream);
            back.onClick.AddListener(() => { GuiAudio.Click(); session.ReturnToLobby(); });
        }

        private static void ResultSide(Transform root, RankedPlayer player, float x, bool rated, string duration)
        {
            Plate(root, player.name + " Card Border", new Vector2(492, 390), new Vector2(x, -25),
                new Color32(185, 149, 93, 255));
            Plate(root, player.name + " Card", new Vector2(482, 380), new Vector2(x, -25),
                new Color32(223, 188, 134, 250));
            var dark = new Color32(66, 37, 20, 255);
            Caption(root, player.name + " Name", player.name, new Vector2(440, 55),
                new Vector2(x, 134), 36, dark);
            string delta = player.ratingChange > 0 ? "+" + player.ratingChange : player.ratingChange.ToString();
            string[] labels = { "Elo", "Tháp xây", "Máu nhà", "Thời gian" };
            int towers = 0;
            foreach (int level in player.levels) if (level > 0) towers++;
            string[] values = { rated ? $"{player.rating}  ({delta})" : "Không tính Elo",
                towers.ToString(), player.hp + "/20", duration };
            for (int i = 0; i < labels.Length; i++)
            {
                float y = 63 - i * 76;
                Caption(root, player.name + " " + labels[i], labels[i], new Vector2(190, 50),
                    new Vector2(x - 129, y), 25, dark, TextAnchor.MiddleLeft);
                Caption(root, player.name + " Value " + i, values[i], new Vector2(235, 50),
                    new Vector2(x + 113, y), 26, dark, TextAnchor.MiddleRight);
            }
        }
    }
}
