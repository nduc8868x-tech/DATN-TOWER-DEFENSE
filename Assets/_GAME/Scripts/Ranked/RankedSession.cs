using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using Photon.Realtime;
using System.Threading.Tasks;
using UnityEngine;

namespace TowerDefense.Ranked
{
    public sealed class RankedSession : MonoBehaviour, INetworkRunnerCallbacks
    {
        private const int ProtocolVersion = 6;
        private const int FirstRoomCode = 10000, LastRoomCode = 99999;
        private const int RatingWindow = 200, ConfirmSeconds = 12;
        private const string Lobby = "RankedLobby", Battle = "RankedBattle";
        [Serializable]
        private sealed class Message
        {
            public string type, text, assignedName;
            public int version, target, value;
            public RankedState state;
        }

        public static RankedSession Current { get; private set; }
        public RankedState State { get; private set; }
        public int Side { get; private set; }
        public string Status { get; private set; }
        public bool Busy => searching || runner != null || starting || startTask != null || disconnecting;
        public bool Starting => starting;
        public bool Ready => State != null && localReady && remoteReady;
        public bool Searching => searching;
        public bool AwaitingConfirmation => searching && opponentName != null && !starting;
        public bool Accepted { get; private set; }
        public string Opponent => opponentName;
        public string PlayerName => playerName;
        public int RoomId { get; private set; }
        public bool InPrivateRoom => RoomId != 0;
        public bool IsPrivateHost => InPrivateRoom && host;
        public bool CanReadyInRoom => InPrivateRoom && !starting && !RoomReady &&
            (IsPrivateHost || (opponentName != null && connection != null && !connection.Closed));
        public bool RoomReady { get; private set; }
        public bool OpponentRoomReady { get; private set; }
        public int RoomSearchSeconds => RoomReady && !starting
            ? 1 + (int)(Time.realtimeSinceStartupAsDouble - roomReadyAt)
            : 0;
        public int ConfirmationSeconds => Mathf.Max(0, Mathf.CeilToInt(timeout - Time.realtimeSinceStartup));
        private enum Admission { Queue, Private }
        private Admission admission;
        private bool searching, peerAccepted, pendingBattle;
        private string opponentName;
        private bool host, starting, localReady, remoteReady, resultSent;
        private bool helloSent;
        private RankedRules rules;
        private RankedConnection connection;
        private NetworkRunner runner;
        private PlayerRef remotePlayer;
        private Task<StartGameResult> startTask;
        private Task shutdownTask;
        private bool disconnecting;
        private float timeout, nextSnapshot, retryAt;
        private double lastTime, elapsed, roomReadyAt;
        private string playerName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public static RankedSession Ensure()
        {
            if (Current != null) return Current;
            var root = new GameObject("Ranked Local Session");
            DontDestroyOnLoad(root);
            Current = root.AddComponent<RankedSession>();
            Application.runInBackground = true;
            return Current;
        }

        public bool Open(string name, bool asHost)
        {
            if (asHost) return CreateRoom(name);
            Status = "Nhập mã phòng để tham gia.";
            return false;
        }

        public bool FindMatch(string name)
        {
            if (!SetPlayer(name)) return false;
            admission = Admission.Queue;
            searching = true;
            retryAt = 0;
            Status = $"Đang tìm đối thủ trên Photon (chênh tối đa {RatingWindow} Elo)…";
            BeginRankedQueue();
            return true;
        }

        public bool CreateRoom(string name)
        {
            bool useDefault = string.IsNullOrWhiteSpace(name);
            return OpenRoom(useDefault ? "Chủ phòng" : name, true, UnityEngine.Random.Range(FirstRoomCode, LastRoomCode + 1),
                Admission.Private, rememberName: !useDefault);
        }

        public bool JoinRoom(string name, string code)
        {
            if (Busy) return false;
            if (code == null || code.Trim().Length != 5 || !int.TryParse(code.Trim(), out int room) ||
                room < FirstRoomCode || room > LastRoomCode)
            {
                Status = "Nhập ID phòng 5 số do chủ phòng gửi.";
                return false;
            }
            var profileName = NormalizeName(name);
            return OpenRoom(profileName.Length == 0 ? "Khách" : profileName, false, room, Admission.Private, rememberName: false);
        }

        public void ReadyInRoom()
        {
            if (!CanReadyInRoom) return;
            RoomReady = true;
            roomReadyAt = Time.realtimeSinceStartupAsDouble;
            if (opponentName != null)
            {
                Send("room-ready");
                TryStartPrivateMatch();
            }
        }

        public void CancelRoomSearch()
        {
            if (!InPrivateRoom || starting || !RoomReady) return;
            RoomReady = false;
            if (opponentName != null) Send("room-unready");
        }

        public void AcceptMatch()
        {
            if (!AwaitingConfirmation || Accepted || ConfirmationSeconds == 0) return;
            Accepted = true;
            Status = "Đã chấp nhận. Đang chờ đối thủ…";
            if (host) TryStartRankedMatch();
            else Send("accept");
        }

        public void DeclineMatch()
        {
            if (!AwaitingConfirmation) return;
            Send("decline");
            Fail("Đã từ chối trận.");
        }

        private bool SetPlayer(string name, bool rememberName = true)
        {
            if (Busy) return false;
            name = NormalizeName(name);
            if (string.IsNullOrEmpty(name))
            {
                Status = "Nhập tên người chơi trước khi kết nối.";
                return false;
            }

            playerName = name;
            if (rememberName) PlayerProgress.RememberInGameName(name);
            return true;
        }

        private bool OpenRoom(string name, bool asHost, int port, Admission mode, bool rememberName = true)
        {
            if (!SetPlayer(name, rememberName)) return false;
            admission = mode;
            host = asHost;
            Side = asHost ? 0 : 1;
            RoomId = mode == Admission.Private ? port : 0;
            string sessionName = mode == Admission.Private ? PrivateSessionName(port) : "";
            BeginFusionStart(asHost ? GameMode.Host : GameMode.Client, sessionName,
                mode == Admission.Private ? "Đang tạo phòng Photon…" : "Đang kết nối phòng Photon…");
            return true;
        }

        private static string PrivateSessionName(int roomCode) => $"datn-private-{roomCode}";

        private void BeginRankedQueue()
        {
            if (!searching || runner != null || startTask != null || disconnecting || Time.realtimeSinceStartup < retryAt) return;
            BeginFusionStart(GameMode.AutoHostOrClient, null, "Đang kết nối máy chủ Photon…", matchmaking: true);
        }

        private void BeginFusionStart(GameMode mode, string sessionName, string connectingStatus, bool matchmaking = false)
        {
            if (runner != null || startTask != null || disconnecting)
            {
                Status = "Đang đóng kết nối Photon cũ…";
                return;
            }
            try
            {
                Application.runInBackground = true;
                runner = new GameObject("Photon Ranked Runner").AddComponent<NetworkRunner>();
                runner.ProvideInput = true;
                runner.AddCallbacks(this);
                var args = new StartGameArgs
                {
                    GameMode = mode,
                    SessionName = sessionName,
                    PlayerCount = 2,
                    IsOpen = true,
                    IsVisible = matchmaking,
                    MatchmakingMode = MatchmakingMode.FillRoom,
                    CustomLobbyName = matchmaking ? "DATN_Ranked_1v1" : null,
                    SessionProperties = matchmaking ? new Dictionary<string, SessionProperty>
                    {
                        { "ratingBand", (SessionProperty)Mathf.Max(0, Rating(playerName) / RatingWindow) },
                        { "protocol", (SessionProperty)ProtocolVersion }
                    } : null
                };
                startTask = runner.StartGame(args);
                timeout = Time.realtimeSinceStartup + 30f;
                Status = connectingStatus;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Photon ranked session could not start: {error.Message}");
                Fail("Không kết nối được Photon. Kiểm tra App ID và mạng rồi thử lại.");
            }
        }

        private static string NormalizeName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Length > 20) return "";
            foreach (char character in name)
                if (!char.IsLetterOrDigit(character) && character != ' ' && character != '_' && character != '-') return "";
            return name;
        }

        private void Update()
        {
            if (disconnecting && shutdownTask != null && shutdownTask.IsCompleted)
            {
                shutdownTask = null;
                disconnecting = false;
            }

            if (searching && runner == null && startTask == null && !disconnecting && Time.realtimeSinceStartup >= retryAt)
                BeginRankedQueue();

            if (startTask != null && startTask.IsCompleted)
            {
                var completed = startTask;
                startTask = null;
                if (completed.IsFaulted || completed.IsCanceled || !completed.Result.Ok)
                {
                    string reason = completed.IsFaulted ? completed.Exception?.GetBaseException().Message
                        : completed.IsCanceled ? "Kết nối bị hủy." : completed.Result.ErrorMessage;
                    Debug.LogWarning($"Photon ranked session failed: {reason}");
                    if (searching) Requeue("Đang tìm kết nối Photon khác…");
                    else Fail("Không vào được phòng Photon. Kiểm tra ID phòng và mạng.");
                    return;
                }

                host = runner != null && runner.IsServer;
                Side = host ? 0 : 1;
                if (connection == null || connection.Closed) connection = new RankedConnection(runner);
                if (remotePlayer.IsRealPlayer) connection.SetRemote(remotePlayer);
                timeout = Time.realtimeSinceStartup + (searching ? 60f : 10f);
                Status = searching ? "Đã kết nối Photon. Đang tìm người chơi…"
                    : host ? "Đang chờ người chơi thứ hai…" : "Đang kết nối đến phòng…";
                TrySendHello();
            }
            else if (startTask != null && Time.realtimeSinceStartup >= timeout)
            {
                if (searching) Requeue("Máy chủ Photon phản hồi chậm. Đang kết nối lại…");
                else Fail("Kết nối phòng Photon quá thời gian chờ.");
                return;
            }

            if (pendingBattle && !GuiNavigation.Loading)
            {
                pendingBattle = false;
                if (!GuiNavigation.Go(Battle, useCampaignGate: true)) Fail("Không mở được đấu trường.");
            }
            TrySendHello();
            if (connection == null) return;
            connection.Flush();
            for (int i = 0; i < 48 && connection != null && connection.TryRead(out var data); i++)
            {
                Message message;
                try { message = JsonUtility.FromJson<Message>(data); }
                catch (ArgumentException) { Fail("Dữ liệu phòng không hợp lệ."); return; }
                if (message != null) Receive(message);
            }
            if (connection == null) return;

            if (connection.Closed)
            {
                if (searching)
                {
                    Requeue("Đối thủ rời phòng. Đang tìm trận lại…");
                    return;
                }
                if (host && State != null && State.winner == -2 && localReady && remoteReady)
                {
                    rules.Apply(1, "forfeit", 0, 0);
                    Publish();
                    return;
                }
                if (IsPrivateHost && !starting)
                {
                    ResetPrivateOpponent("Đối thủ đã rời phòng.");
                    return;
                }
                if (State == null || State.winner == -2)
                    Fail("Đã mất kết nối với người chơi còn lại.");
                return;
            }

            bool waitingForHandshake = !starting && !(InPrivateRoom && opponentName != null);
            bool loadingBattle = starting && (!remoteReady || !localReady);
            if ((waitingForHandshake || loadingBattle) && Time.realtimeSinceStartup >= timeout)
            {
                if (searching)
                {
                    Send("decline");
                    if (Accepted || opponentName == null) Requeue("Đang tìm đối thủ khác…");
                    else Fail("Đã hết thời gian chấp nhận.");
                }
                else if (IsPrivateHost && !starting) ResetPrivateOpponent("Đang chờ đối thủ…");
                else Fail("Kết nối phòng quá thời gian chờ.");
                return;
            }
            if (!host || !localReady || !remoteReady || State.winner != -2) return;

            double now = Time.realtimeSinceStartupAsDouble;
            elapsed += now - lastTime;
            lastTime = now;
            // Catch up in bounded chunks without extending the match after short stalls.
            for (int frameSteps = 0; elapsed >= 1.0 / RankedRules.Rate && frameSteps < 20; frameSteps++)
            {
                elapsed -= 1.0 / RankedRules.Rate;
                rules.Step();
            }
            if (State.winner != -2 || now >= nextSnapshot)
            {
                Publish();
                nextSnapshot = (float)now + .1f;
            }
        }

        private void Receive(Message message)
        {
            if (!starting && message.type != "error" && message.version != ProtocolVersion)
            {
                const string versionError = "Hai phiên game cần dùng cùng bản Đấu trường.";
                if (host) Send("error", text: versionError);
                if (IsPrivateHost) ResetPrivateOpponent("Đang chờ đối thủ…");
                else Fail(versionError);
                return;
            }
            if (host && !starting && opponentName == null && message.type == "hello")
            {
                var opponent = NormalizeName(message.text);
                if (admission == Admission.Private && opponent.Equals(playerName, StringComparison.OrdinalIgnoreCase))
                    opponent = playerName.Equals("Khách", StringComparison.OrdinalIgnoreCase) ? "Khách 2" : "Khách";
                if (opponent.Length == 0 || opponent.Equals(playerName, StringComparison.OrdinalIgnoreCase))
                {
                    const string reason = "Hai người chơi cần dùng hai tên khác nhau (1–20 ký tự).";
                    Send("error", text: reason);
                    if (IsPrivateHost) ResetPrivateOpponent("Đang chờ đối thủ…");
                    else Fail(reason);
                    return;
                }
                if (message.value != (int)admission)
                {
                    Send("error", text: "ID này không thuộc loại phòng đã chọn.");
                    if (searching) Requeue("Đang tìm đối thủ trên Photon…");
                    else if (IsPrivateHost) ResetPrivateOpponent("Đang chờ đối thủ…");
                    else Fail("Loại phòng không khớp.");
                    return;
                }
                if (searching)
                {
                    int difference = Math.Abs(Rating(playerName) - Rating(opponent));
                    if (difference > RatingWindow)
                    {
                        Send("unmatched");
                        Requeue("Chưa có đối thủ gần Elo. Đang tìm tiếp…");
                        return;
                    }
                    PresentMatch(opponent);
                    Send("offer", text: playerName);
                }
                else if (InPrivateRoom)
                {
                    opponentName = opponent;
                    Send("room-joined", text: playerName, assignedName: opponent);
                    if (RoomReady) Send("room-ready");
                }
                else StartMatch(opponent);
                return;
            }
            if (!host && InPrivateRoom && !starting && opponentName == null && message.type == "room-joined")
            {
                opponentName = message.text;
                playerName = message.assignedName;
                return;
            }
            if (InPrivateRoom && !starting && opponentName != null &&
                (message.type == "room-ready" || message.type == "room-unready"))
            {
                OpponentRoomReady = message.type == "room-ready";
                if (OpponentRoomReady) TryStartPrivateMatch();
                return;
            }
            if (!host && searching && message.type == "offer" && opponentName == null)
            {
                PresentMatch(message.text);
                return;
            }
            if (searching && (message.type == "unmatched" || message.type == "decline"))
            {
                Requeue(message.type == "unmatched" ? "Chưa có đối thủ gần Elo. Đang tìm tiếp…" :
                    "Đối thủ chưa chấp nhận. Đang tìm trận lại…");
                return;
            }
            if (host && AwaitingConfirmation && message.type == "accept")
            {
                peerAccepted = true;
                TryStartRankedMatch();
                return;
            }
            // A private host may already have committed the start before receiving a guest's cancellation.
            if (!host && !starting && (!searching || Accepted) &&
                (!InPrivateRoom || opponentName != null) && message.type == "start" && message.state?.players?.Length == 2)
            {
                State = message.state;
                GoToBattle();
                return;
            }
            if (!host && message.type == "error")
            {
                Fail(message.text);
                return;
            }
            if (!starting) return;
            if (message.type == "ready")
            {
                remoteReady = true;
                if (localReady) Status = "";
                lastTime = Time.realtimeSinceStartupAsDouble;
                return;
            }
            if (!host && message.type == "state" && message.state?.players?.Length == 2)
            {
                State = message.state;
                return;
            }
            if (host && localReady && remoteReady && message.type == "order")
            {
                bool applied = rules.Apply(1, message.text, message.target, message.value);
                if (applied) Publish();
                else Send("notice", text: "Lệnh không còn hợp lệ hoặc thiếu tài nguyên.");
            }
            if (!host && message.type == "notice") Status = message.text;
        }

        private void PresentMatch(string name)
        {
            opponentName = name;
            timeout = Time.realtimeSinceStartup + ConfirmSeconds;
            Status = "Đã tìm thấy đối thủ.";
        }

        private void TryStartRankedMatch()
        {
            if (Accepted && peerAccepted && ConfirmationSeconds > 0) StartMatch(opponentName);
        }

        private void TryStartPrivateMatch()
        {
            if (host && RoomReady && OpponentRoomReady) StartMatch(opponentName);
        }

        private void ResetPrivateOpponent(string message)
        {
            ClosePeer();
            if (opponentName != null) RoomReady = false;
            opponentName = null;
            OpponentRoomReady = false;
            timeout = Time.realtimeSinceStartup + 60f;
            Status = message;
        }

        private void StartMatch(string opponent)
        {
            rules = new RankedRules(playerName, opponent, Rating(playerName), Rating(opponent), admission != Admission.Private);
            State = rules.State;
            Send("start", state: State);
            GoToBattle();
        }

        private void Requeue(string message)
        {
            ClosePeer();
            ShutdownRunner();
            opponentName = null;
            Accepted = peerAccepted = false;
            helloSent = false;
            retryAt = Time.realtimeSinceStartup + 2f;
            Status = message;
        }

        private void GoToBattle()
        {
            searching = false;
            starting = true;
            pendingBattle = true;
            timeout = Time.realtimeSinceStartup + 20;
            Status = "Đang vào đấu trường…";
        }

        public void BattleReady()
        {
            localReady = true;
            if (remoteReady) Status = "";
            lastTime = Time.realtimeSinceStartupAsDouble;
            Send("ready");
        }

        public void Order(string action, int target = 0, int value = 0)
        {
            if (State == null || !localReady || !remoteReady || State.winner != -2) return;
            Status = "";
            if (!host)
            {
                Send("order", target, value, action);
                return;
            }
            if (rules.Apply(0, action, target, value)) Publish();
            else Status = "Lệnh không còn hợp lệ hoặc thiếu tài nguyên.";
        }

        private void Publish()
        {
            if (!resultSent && State.winner != -2)
            {
                resultSent = true;
                RankedLadder.RecordMatch(State);
            }
            Send("state", state: State);
        }

        public void ReturnToLobby()
        {
            Cancel();
            GuiNavigation.Go(Lobby);
        }

        public void Cancel()
        {
            StopConnection();
            State = null;
            rules = null;
            elapsed = 0;
            starting = localReady = remoteReady = resultSent = false;
            searching = pendingBattle = Accepted = peerAccepted = false;
            RoomId = 0;
            RoomReady = OpponentRoomReady = false;
            opponentName = null;
            helloSent = false;
            Status = "";
        }

        private void Fail(string message)
        {
            Cancel();
            Status = message;
        }

        private void Send(string type, int target = 0, int value = 0, string text = null, RankedState state = null,
                          string assignedName = null)
        {
            connection?.Send(JsonUtility.ToJson(new Message { version = ProtocolVersion, type = type, text = text, target = target,
                value = value, state = state, assignedName = assignedName }));
        }

        public static int Rating(string name) => RankedLadder.Rating(NormalizeName(name));

        private void StopConnection()
        {
            ClosePeer();
            ShutdownRunner();
        }

        private void ClosePeer()
        {
            connection?.Dispose();
            connection = null;
            remotePlayer = default;
            helloSent = false;
        }

        private void ShutdownRunner()
        {
            var oldRunner = runner;
            runner = null;
            startTask = null;
            if (!oldRunner) return;
            oldRunner.RemoveCallbacks(this);
            disconnecting = true;
            shutdownTask = ShutdownAndDestroy(oldRunner);
        }

        private static async Task ShutdownAndDestroy(NetworkRunner oldRunner)
        {
            try
            {
                if (oldRunner && oldRunner.IsRunning) await oldRunner.Shutdown();
            }
            catch (Exception error) { Debug.LogWarning($"Photon runner shutdown: {error.Message}"); }
            finally
            {
                if (oldRunner) Destroy(oldRunner.gameObject);
            }
        }

        private void TrySendHello()
        {
            if (helloSent || connection == null || connection.Closed || runner == null || !runner.IsRunning) return;
            if (host && !remotePlayer.IsRealPlayer) return;
            helloSent = true;
            Send("hello", value: (int)admission, text: playerName);
        }

        public void OnPlayerJoined(NetworkRunner source, PlayerRef player)
        {
            if (source != runner || player == source.LocalPlayer) return;
            remotePlayer = player;
            if (connection == null || connection.Closed) connection = new RankedConnection(source);
            connection.SetRemote(player);
            TrySendHello();
        }

        public void OnPlayerLeft(NetworkRunner source, PlayerRef player)
        {
            if (source != runner || player != remotePlayer) return;
            connection?.Dispose();
            if (searching) return;
            if (IsPrivateHost && !starting) ResetPrivateOpponent("Đối thủ đã rời phòng.");
        }

        public void OnReliableDataReceived(NetworkRunner source, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
        {
            if (source != runner || key != ReliableKey.FromInts(0x445444, 1, 0, 0)) return;
            if (connection == null || connection.Closed) connection = new RankedConnection(source);
            connection.Receive(data);
        }

        public void OnShutdown(NetworkRunner source, ShutdownReason reason)
        {
            if (source != runner || disconnecting) return;
            if (searching) Requeue("Mất kết nối Photon. Đang thử kết nối lại…");
            else Fail("Kết nối Photon đã đóng. Hãy thử lại.");
        }

        public void OnDisconnectedFromServer(NetworkRunner source, NetDisconnectReason reason)
        {
            if (source != runner) return;
            connection?.Dispose();
            if (searching) Requeue("Mất kết nối Photon. Đang thử kết nối lại…");
            else Fail("Mất kết nối với phòng Photon.");
        }

        public void OnConnectFailed(NetworkRunner source, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            if (source != runner) return;
            if (searching) Requeue("Không kết nối được. Đang tìm máy chủ Photon khác…");
            else Fail("Không kết nối được phòng Photon. Kiểm tra mã phòng và mạng.");
        }

        public void OnSessionListUpdated(NetworkRunner source, List<SessionInfo> sessionList) { }
        public void OnInput(NetworkRunner source, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner source, PlayerRef player, NetworkInput input) { }
        public void OnConnectedToServer(NetworkRunner source) { if (source == runner) TrySendHello(); }
        public void OnConnectRequest(NetworkRunner source, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
#pragma warning disable CS0618 // Required by Fusion's callback interface; reliable payloads use OnReliableDataReceived.
        public void OnUserSimulationMessage(NetworkRunner source, SimulationMessagePtr message) { }
#pragma warning restore CS0618
        public void OnReliableDataProgress(NetworkRunner source, PlayerRef player, ReliableKey key, float progress) { }
        public void OnCustomAuthenticationResponse(NetworkRunner source, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner source, HostMigrationToken hostMigrationToken) { }
        public void OnSceneLoadDone(NetworkRunner source) { }
        public void OnSceneLoadStart(NetworkRunner source) { }
        public void OnObjectExitAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }

        private void OnApplicationQuit()
        {
            StopConnection();
        }

        private void OnDestroy()
        {
            StopConnection();
            if (Current == this) Current = null;
        }
    }
}
