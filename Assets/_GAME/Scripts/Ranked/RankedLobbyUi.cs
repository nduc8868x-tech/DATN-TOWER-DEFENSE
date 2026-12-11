using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public sealed class RankedLobbyUi : RankedFrontUi
    {
        [SerializeField] private Texture2D knightPortrait;
        [SerializeField] private Texture2D magePortrait;
        private static readonly Vector2[] PortraitCorners =
        {
            new Vector2(.14f, 0), new Vector2(0, .14f), new Vector2(0, .86f), new Vector2(.14f, 1),
            new Vector2(.86f, 1), new Vector2(1, .86f), new Vector2(1, .14f), new Vector2(.86f, 0)
        };
        private static readonly Rect KnightCrop = new Rect(30f / 333, 113f / 314, 164f / 333, 164f / 314);
        private static readonly Rect MageCrop = new Rect(37f / 388, 149f / 338, 165f / 388, 165f / 338);
        private RankedSession session;
        private Text status, rating, opponent, opponentDetail;
        private InputField player;
        private Button find, create, accept, decline, cancel;
        private RectTransform waitingFlag, foundFlag;
        private RectTransform matchmaking, privateRoom, vacantSlot, opponentSlot;
        private RawImage ownPortrait, otherPortrait;
        private Text roomName, roomOpponent, ownReadiness, opponentReadiness, roomStatus, copied;
        private Text roomSearch, readyCaption, readySearchHint;
        private Button roomId, ready;
        private int displayedSearchSeconds;
        private float copiedUntil;

        private IEnumerator Start()
        {
            session = RankedSession.Ensure();
            Prepare();
            matchmaking = FullRect(transform, "Matchmaking");
            privateRoom = FullRect(transform, "Private Room");
            BuildMatchmaking(matchmaking);
            BuildPrivateRoom(privateRoom);
            Refresh();
            yield return FadeIn();
        }

        private void BuildMatchmaking(Transform root)
        {
            Backdrop(root, arena, new Color32(106, 123, 103, 255), new Color32(41, 56, 48, 255));
            var leftDoor = Texture(root, "Left Gate", door, new Vector2(335, 960), new Vector2(-715, -18));
            leftDoor.color = new Color(.54f, .51f, .45f);
            var rightDoor = Texture(root, "Right Gate", door, new Vector2(335, 960), new Vector2(715, -18));
            rightDoor.uvRect = new Rect(1, 0, -1, 1);
            rightDoor.color = leftDoor.color;
            Header(root, "PHÒNG ĐẤU HẠNG", "RankedOverview");
            Caption(root, "Connection Mode", "Đầm Lầy Độc  ·  1v1 trực tuyến qua Photon", new Vector2(540, 40),
                new Vector2(-395, 325), 23, Cream, TextAnchor.MiddleLeft);

            var ownBanner = new Vector2(-243, 59);
            var otherBanner = new Vector2(243, 59);
            var bannerSize = new Vector2(327, 358);
            var muted = new Color32(145, 140, 116, 255);
            Banner(root, bannerSize, ownBanner, Moss, Teal);
            Banner(root, bannerSize, otherBanner, Ink, muted);
            Crest(root, flag, 148, ownBanner + Vector2.up * 32, Gold);
            waitingFlag = FullRect(root, "Waiting Crest");
            foundFlag = FullRect(root, "Opponent Crest");
            Crest(waitingFlag, lockedFlag, 148, otherBanner + Vector2.up * 32, muted);
            Crest(foundFlag, flag, 148, otherBanner + Vector2.up * 32, Red);
            Caption(root, "Versus", "VS", new Vector2(108, 84), new Vector2(0, 64), 54, Gold);
            opponent = Caption(root, "Opponent", "", new Vector2(300, 44), new Vector2(243, -21), 28, Cream);
            opponentDetail = Caption(root, "Opponent Details", "", new Vector2(300, 36), new Vector2(243, -62), 19, muted);

            player = Input(root, "Player Name", "Nhập tên người chơi", PlayerName(), new Vector2(270, 48), new Vector2(-243, -22));
            player.readOnly = PlayerProgress.HasProfileName;
            rating = Caption(root, "Rating", "", new Vector2(260, 37), new Vector2(-243, -68), 21, Teal);
            player.onValueChanged.AddListener(RefreshRating);
            RefreshRating(player.text);

            status = Caption(root, "Connection Status", "", new Vector2(1040, 64), new Vector2(0, -190), 24, Cream);
            find = Control(root, "Find Match", "TÌM TRẬN", new Vector2(300, 62), new Vector2(171, -278),
                () => session.FindMatch(player.text), 26);
            create = Control(root, "Create Private Room", "TẠO PHÒNG ID", new Vector2(300, 62), new Vector2(-171, -278),
                CreatePrivateRoom, 24);
            accept = Control(root, "Accept", "CHẤP NHẬN", new Vector2(300, 62), new Vector2(171, -278), session.AcceptMatch, 26);
            decline = Control(root, "Decline", "TỪ CHỐI", new Vector2(300, 62), new Vector2(-171, -278), session.DeclineMatch, 24);
            cancel = Control(root, "Cancel", "HỦY", new Vector2(240, 57), new Vector2(0, -278), session.Cancel, 23);
        }

        private void BuildPrivateRoom(Transform root)
        {
            Backdrop(root, arena, new Color32(75, 122, 123, 255), new Color32(25, 44, 58, 255));
            Header(root, "PHÒNG CHỜ 1V1", "RankedOverview");
            Caption(root, "Room Type", "Đầm Lầy Độc  ·  Không tính Elo", new Vector2(540, 40),
                new Vector2(-395, 320), 23, Cream, TextAnchor.MiddleLeft);
            roomSearch = Caption(root, "Room Search Timer", "", new Vector2(460, 62), new Vector2(0, 375), 34, Teal);
            roomId = Control(root, "Copy Room ID", "", new Vector2(245, 64), new Vector2(621, 375), () =>
            {
                GUIUtility.systemCopyBuffer = session.RoomId.ToString();
                copiedUntil = Time.unscaledTime + 1.5f;
            }, 26);
            copied = Caption(root, "Copied", "Đã sao chép ID", new Vector2(245, 34), new Vector2(621, 322), 20, Teal);

            var center = FullRect(root, "Duel");
            var top = new Vector2(0, 213);
            var bottom = new Vector2(0, -132);
            var muted = new Color32(141, 175, 183, 255);

            PaintSlot(center, "Your Portrait", top, 184, Teal, new Color32(39, 91, 88, 255));
            ownPortrait = Texture(center, "Your Character", null, Vector2.one * 158, top);
            roomName = Caption(center, "Your Name", "", new Vector2(440, 42), top + Vector2.down * 116, 32, Cream);
            ownReadiness = Caption(center, "Your Readiness", "", new Vector2(346, 31), top + Vector2.down * 151, 22, Teal);
            Caption(center, "Versus", "VS", new Vector2(110, 75), new Vector2(0, -13), 60, Gold);

            vacantSlot = FullRect(center, "Vacant Slot");
            PaintSlot(vacantSlot, "Empty Player Slot", bottom, 132, new Color32(75, 111, 124, 210),
                new Color32(29, 55, 69, 228));
            Caption(vacantSlot, "Question Mark", "?", Vector2.one * 115, bottom, 86, muted);

            opponentSlot = FullRect(center, "Occupied Slot");
            PaintSlot(opponentSlot, "Opponent Portrait", bottom, 156, new Color32(181, 164, 235, 255),
                new Color32(65, 60, 106, 255));
            otherPortrait = Texture(opponentSlot, "Opponent Character", null, Vector2.one * 132, bottom);
            roomOpponent = Caption(center, "Opponent Name", "", new Vector2(440, 42), bottom + Vector2.down * 105, 29, Cream);
            opponentReadiness = Caption(center, "Opponent Readiness", "", new Vector2(346, 31), bottom + Vector2.down * 140, 22, muted);
            roomStatus = Caption(root, "Room Status", "", new Vector2(820, 46), new Vector2(0, -382), 24, Cream);
            ready = Control(root, "Ready", "SẴN SÀNG", new Vector2(326, 76), new Vector2(591, -380), () =>
            {
                if (session.RoomReady) session.CancelRoomSearch();
                else session.ReadyInRoom();
            }, 30);
            readyCaption = ready.GetComponentInChildren<Text>();
            readySearchHint = Caption(ready.transform, "Search Status", "Đang tìm trận", new Vector2(270, 25),
                new Vector2(0, -17), 18, Teal);
            readySearchHint.raycastTarget = false;
        }

        private static void PaintSlot(Transform parent, string name, Vector2 position, float size, Color rim, Color fill)
        {
            Draw(TdGuiScreen.Rect(parent, name + " Rim", Vector2.one * size, position), PortraitCorners,
                null, rim, Color.Lerp(rim, fill, .55f));
            Draw(TdGuiScreen.Rect(parent, name, Vector2.one * (size - 8), position), PortraitCorners,
                null, fill, new Color32(15, 26, 38, 245));
        }

        private void CreatePrivateRoom()
        {
            if (!session.CreateRoom(player.text)) return;
            Refresh();
            StartCoroutine(FadeIn());
        }

        protected override void GoBack(string previous)
        {
            if (session.IsPrivateHost && !session.Starting)
            {
                session.Cancel();
                Refresh();
                StartCoroutine(FadeIn());
                return;
            }
            if (session.Starting || !GuiNavigation.Go(previous, showLoadingOverlay: false)) return;
            if (session.AwaitingConfirmation) session.DeclineMatch();
            else session.Cancel();
        }

        private void RefreshRating(string name) => rating.text = $"Elo   {RankedSession.Rating(name)}";

        private void Update()
        {
            if (status != null) Refresh();
        }

        private void Refresh()
        {
            bool inRoom = session.InPrivateRoom;
            matchmaking.gameObject.SetActive(!inRoom);
            privateRoom.gameObject.SetActive(inRoom);
            if (inRoom)
            {
                RefreshRoom();
                return;
            }
            copiedUntil = 0;
            bool busy = session.Busy;
            bool confirmation = session.AwaitingConfirmation;
            player.interactable = !busy;
            find.gameObject.SetActive(!busy);
            create.gameObject.SetActive(!busy);
            accept.gameObject.SetActive(confirmation);
            accept.interactable = !session.Accepted;
            decline.gameObject.SetActive(confirmation);
            cancel.gameObject.SetActive(busy && !session.Starting && !confirmation);
            waitingFlag.gameObject.SetActive(!confirmation);
            foundFlag.gameObject.SetActive(confirmation);
            opponent.text = confirmation ? session.Opponent : "Chờ đối thủ";
            opponentDetail.text = confirmation ? $"Còn {session.ConfirmationSeconds} giây" : "";
            status.text = string.IsNullOrEmpty(session.Status) ? "Tìm đối thủ gần Elo hoặc tạo phòng để mời bạn." : session.Status;
        }

        private void RefreshRoom()
        {
            bool hasOpponent = session.Opponent != null;
            vacantSlot.gameObject.SetActive(!hasOpponent);
            opponentSlot.gameObject.SetActive(hasOpponent);
            bool host = session.IsPrivateHost;
            ownPortrait.texture = host ? knightPortrait : magePortrait;
            ownPortrait.uvRect = host ? KnightCrop : MageCrop;
            otherPortrait.texture = host ? magePortrait : knightPortrait;
            otherPortrait.uvRect = host ? MageCrop : KnightCrop;
            SetCaption(roomId, $"ID  {session.RoomId}");
            roomId.interactable = !session.Starting;
            copied.enabled = Time.unscaledTime < copiedUntil;
            roomName.text = session.PlayerName;
            ownReadiness.text = session.RoomReady ? "Đã sẵn sàng" : "Bạn";
            roomOpponent.text = hasOpponent ? session.Opponent : "Chờ đối thủ";
            roomOpponent.color = hasOpponent ? Cream : new Color32(170, 193, 195, 255);
            opponentReadiness.text = !hasOpponent ? "" : session.OpponentRoomReady ? "Đã sẵn sàng" : "Chưa sẵn sàng";
            opponentReadiness.color = session.OpponentRoomReady ? Teal : Cream;
            roomStatus.text = session.Starting || !hasOpponent ? session.Status
                : session.RoomReady ? "Đang chờ đối thủ sẵn sàng…" : "Cả hai sẵn sàng để vào trận.";
            int searchSeconds = session.RoomSearchSeconds;
            bool searching = searchSeconds > 0;
            if (searchSeconds != displayedSearchSeconds)
            {
                displayedSearchSeconds = searchSeconds;
                roomSearch.text = searching ? $"ĐANG TÌM TRẬN  ·  {searchSeconds} GIÂY" : "";
            }
            ready.interactable = session.CanReadyInRoom || searching;
            readyCaption.text = session.Starting ? "ĐANG VÀO TRẬN" : searching ? "HỦY" : "SẴN SÀNG";
            readyCaption.rectTransform.anchoredPosition = searching ? Vector2.up * 11 : Vector2.zero;
            readySearchHint.enabled = searching;
        }
    }
}
