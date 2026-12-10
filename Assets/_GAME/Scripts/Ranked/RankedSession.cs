using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace TowerDefense.Ranked
{
    public sealed class RankedSession : MonoBehaviour
    {
        public const int Port = 47829;
        private const int ProtocolVersion = 6;
        private const int QueuePort = Port + 1, FirstRoomPort = 48000, LastRoomPort = 48999;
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
        public bool Busy => searching || listener != null || connection != null || pending != null || starting;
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
        private enum Admission { Legacy, Queue, Private }
        private Admission admission;
        private bool searching, peerAccepted, pendingBattle;
        private string opponentName;
        private bool host, starting, localReady, remoteReady, resultSent;
        private RankedRules rules;
        private RankedConnection connection;
        private TcpListener listener;
        private TcpClient pending;
        private Task connecting;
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

        public bool Open(string name, bool asHost) => OpenRoom(name, asHost, Port, Admission.Legacy);

        public bool FindMatch(string name)
        {
            if (!SetPlayer(name)) return false;
            admission = Admission.Queue;
            searching = true;
            retryAt = 0;
            Status = $"Đang tìm đối thủ cùng máy (chênh tối đa {RatingWindow} Elo)…";
            return true;
        }

        public bool CreateRoom(string name)
        {
            bool useDefault = string.IsNullOrWhiteSpace(name);
            return OpenRoom(useDefault ? "Chủ phòng" : name, true, 0, Admission.Private, rememberName: !useDefault);
        }

        public bool JoinRoom(string name, string code)
        {
            if (Busy) return false;
            if (code == null || code.Trim().Length != 5 || !int.TryParse(code.Trim(), out int room) ||
                room < FirstRoomPort || room > LastRoomPort)
            {
                Status = "Nhập ID 5 số do phòng trên máy này cấp.";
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
            Side = host ? 0 : 1;
            try
            {
                if (host)
                {
                    if (mode == Admission.Private)
                    {
                        for (int attempt = 0; attempt < 16 && listener == null; attempt++)
                        {
                            port = UnityEngine.Random.Range(FirstRoomPort, LastRoomPort + 1);
                            try { StartListener(port); }
                            catch (SocketException error) when (error.SocketErrorCode == SocketError.AddressAlreadyInUse) { }
                        }
                        if (listener == null)
                        {
                            Fail("Chưa tạo được ID phòng. Thử lại.");
                            return false;
                        }
                        RoomId = port;
                    }
                    else StartListener(port);
                    Status = "Đang chờ người chơi thứ hai trên máy này…";
                }
                else
                {
                    Connect(port);
                    if (mode == Admission.Private) RoomId = port;
                    Status = "Đang kết nối đến phòng…";
                }
                return true;
            }
            catch (SocketException)
            {
                Fail("Không mở được cổng phòng. Kiểm tra phiên game còn lại.");
                return false;
            }
        }

        private void StartListener(int port)
        {
            var opening = new TcpListener(IPAddress.Loopback, port);
            opening.ExclusiveAddressUse = true;
            try { opening.Start(1); }
            catch (SocketException) { opening.Stop(); throw; }
            listener = opening;
        }

        private void Connect(int port)
        {
            pending = new TcpClient(AddressFamily.InterNetwork);
            connecting = pending.ConnectAsync(IPAddress.Loopback, port);
            timeout = Time.realtimeSinceStartup + 5;
        }

        private void SeekLocalPeer()
        {
            if (!searching || listener != null || pending != null || connection != null ||
                Time.realtimeSinceStartup < retryAt) return;
            try
            {
                StartListener(QueuePort);
                host = true;
                Side = 0;
            }
            catch (SocketException error) when (error.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                host = false;
                Side = 1;
                Connect(QueuePort);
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
            if (pendingBattle && !GuiNavigation.Loading)
            {
                pendingBattle = false;
                if (!GuiNavigation.Go(Battle, useCampaignGate: true)) Fail("Không mở được đấu trường.");
            }
            try
            {
                SeekLocalPeer();
                if (!starting && connection == null && listener != null && listener.Pending())
                {
                    var peer = listener.AcceptTcpClient();
                    connection = new RankedConnection(peer);
                    timeout = Time.realtimeSinceStartup + 10;
                }

                if (pending != null && (connecting.IsCompleted || Time.realtimeSinceStartup >= timeout))
                {
                    if (connecting.Status != TaskStatus.RanToCompletion)
                    {
                        _ = connecting.Exception;
                        if (searching) Requeue("Đang tìm đối thủ cùng máy…");
                        else Fail("Không tìm thấy phòng đang chờ với ID này.");
                        return;
                    }

                    connection = new RankedConnection(pending);
                    pending = null;
                    connecting = null;
                    timeout = Time.realtimeSinceStartup + 10;
                    Send("hello", value: (int)admission, text: playerName);
                }
            }
            catch (SocketException)
            {
                Fail("Kết nối phòng bị gián đoạn.");
                return;
            }

            if (connection == null) return;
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
                    if (searching) Requeue("Đang tìm đối thủ cùng máy…");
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
            opponentName = null;
            Accepted = peerAccepted = false;
            retryAt = Time.realtimeSinceStartup + 2f;
            Status = message;
        }

        private void GoToBattle()
        {
            searching = false;
            if (admission != Admission.Queue)
            {
                listener?.Stop();
                listener = null;
            }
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
            listener?.Stop();
            listener = null;
            ClosePeer();
        }

        private void ClosePeer()
        {
            connection?.Dispose();
            connection = null;
            pending?.Close();
            pending = null;
            if (connecting != null)
                _ = connecting.ContinueWith(failed => { _ = failed.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            connecting = null;
        }

        private void OnDestroy()
        {
            StopConnection();
            if (Current == this) Current = null;
        }
    }
}
