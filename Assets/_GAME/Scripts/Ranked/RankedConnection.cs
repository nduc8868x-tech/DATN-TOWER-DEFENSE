using System;
using System.Collections.Concurrent;
using System.Text;
using Fusion;
using Fusion.Sockets;

namespace TowerDefense.Ranked
{
    /// <summary>Reliable JSON message channel carried by the current Photon Fusion session.</summary>
    internal sealed class RankedConnection : IDisposable
    {
        private const int MaxMessage = 131072;
        private const int MaxPending = 48;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly ReliableKey MessageKey = ReliableKey.FromInts(0x445444, 1, 0, 0);
        private readonly NetworkRunner runner;
        private readonly ConcurrentQueue<string> inbox = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<byte[]> outgoing = new ConcurrentQueue<byte[]>();
        private PlayerRef remote;
        private volatile bool closed;
        public bool Closed => closed;

        public RankedConnection(NetworkRunner runner)
        {
            this.runner = runner;
        }

        public bool TryRead(out string data) => inbox.TryDequeue(out data);

        public void SetRemote(PlayerRef player)
        {
            remote = player;
            Flush();
        }

        public void Receive(ReadOnlySpan<byte> data)
        {
            if (closed || data.Length > MaxMessage || inbox.Count >= MaxPending) return;
            try { inbox.Enqueue(Utf8.GetString(data.ToArray())); }
            catch (DecoderFallbackException) { closed = true; }
        }

        public void Send(string data)
        {
            if (closed || string.IsNullOrEmpty(data)) return;
            byte[] bytes = Utf8.GetBytes(data);
            if (bytes.Length > MaxMessage || outgoing.Count >= MaxPending) return;
            outgoing.Enqueue(bytes);
            Flush();
        }

        public void Flush()
        {
            if (closed || !runner || !runner.IsRunning || (runner.IsServer && !remote.IsRealPlayer)) return;
            while (outgoing.TryDequeue(out var bytes))
            {
                try
                {
                    if (runner.IsServer) runner.SendReliableDataToPlayer(remote, MessageKey, bytes);
                    else runner.SendReliableDataToServer(MessageKey, bytes);
                }
                catch (Exception) { closed = true; return; }
            }
        }

        public void Dispose()
        {
            closed = true;
            while (inbox.TryDequeue(out _)) { }
            while (outgoing.TryDequeue(out _)) { }
        }
    }
}
