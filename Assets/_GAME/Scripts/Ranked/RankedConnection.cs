using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace TowerDefense.Ranked
{
    internal sealed class RankedConnection : IDisposable
    {
        private const int MaxMessage = 131072;
        private const int MaxPending = 48;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly TcpClient client;
        private readonly NetworkStream stream;
        private readonly ConcurrentQueue<string> inbox = new ConcurrentQueue<string>();
        private volatile bool closed;
        public bool Closed => closed;

        public RankedConnection(TcpClient client)
        {
            this.client = client;
            client.NoDelay = true;
            client.SendTimeout = 150;
            stream = client.GetStream();
            new Thread(Read) { IsBackground = true, Name = "Ranked connection" }.Start();
        }

        public bool TryRead(out string data) => inbox.TryDequeue(out data);

        public void Send(string data)
        {
            if (closed) return;
            try
            {
                var bytes = Utf8.GetBytes(data + "\n");
                if (bytes.Length <= MaxMessage) stream.Write(bytes, 0, bytes.Length);
            }
            catch (Exception error) when (error is IOException || error is ObjectDisposedException || error is SocketException)
            {
                Dispose();
            }
        }

        private void Read()
        {
            try
            {
                using (var message = new MemoryStream())
                {
                    var buffer = new byte[4096];
                    int size;
                    while (!closed && (size = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        for (int i = 0; i < size; i++)
                        {
                            if (buffer[i] != '\n')
                            {
                                if (message.Length >= MaxMessage) return;
                                message.WriteByte(buffer[i]);
                                continue;
                            }

                            if (inbox.Count >= MaxPending) return;
                            inbox.Enqueue(Utf8.GetString(message.GetBuffer(), 0, (int)message.Length));
                            message.SetLength(0);
                        }
                    }
                }
            }
            catch (Exception error) when (error is IOException || error is ObjectDisposedException ||
                                          error is SocketException || error is DecoderFallbackException) { }
            finally { Dispose(); }
        }

        public void Dispose()
        {
            closed = true;
            client.Close();
        }
    }
}
