using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace PCLink.Core.Protocol
{
    public class TcpConnection : IDisposable
    {
        private TcpClient _client;
        private Stream _stream;
        private bool _disposed;

        public event EventHandler<Exception> OnError;
        public event EventHandler OnDisconnected;

        public bool IsConnected =>
            _stream != null && (_client == null || _client.Connected);

        // Internal constructor for testing with a pre-built stream
        internal TcpConnection(Stream stream)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        }

        public TcpConnection() { }

        // For server-side: wrap an already-accepted TcpClient
        public TcpConnection(TcpClient acceptedClient)
        {
            _client = acceptedClient ?? throw new ArgumentNullException(nameof(acceptedClient));
            _stream = acceptedClient.GetStream();
        }

        public async Task ConnectAsync(string host, int port, CancellationToken ct = default)
        {
            _client = new TcpClient();
            await _client.ConnectAsync(host, port);
            _stream = _client.GetStream();
        }

        public async Task DisconnectAsync()
        {
            if (_stream != null)
            {
                try { await Task.Run(() => _stream.Close()); } catch { }
                _stream = null;
            }
            _client?.Close();
            _client = null;
            OnDisconnected?.Invoke(this, EventArgs.Empty);
        }

        public async Task SendPacketAsync(PacketHeader header, byte[] payload, CancellationToken ct = default)
        {
            if (_stream == null) throw new InvalidOperationException("Not connected.");

            var headerBytes = header.ToBytes();
            await _stream.WriteAsync(headerBytes, 0, headerBytes.Length, ct).ConfigureAwait(false);

            if (payload != null && payload.Length > 0)
                await _stream.WriteAsync(payload, 0, payload.Length, ct).ConfigureAwait(false);

            await _stream.FlushAsync(ct).ConfigureAwait(false);
        }

        public async Task<(PacketHeader Header, byte[] Payload)> ReceivePacketAsync(CancellationToken ct = default)
        {
            if (_stream == null) throw new InvalidOperationException("Not connected.");

            var headerBytes = new byte[PacketHeader.Size];
            await ReadExactAsync(_stream, headerBytes, 0, headerBytes.Length, ct).ConfigureAwait(false);
            var header = PacketHeader.FromBytes(headerBytes);

            byte[] payload = Array.Empty<byte>();
            if (header.PayloadLength > 0)
            {
                payload = new byte[header.PayloadLength];
                await ReadExactAsync(_stream, payload, 0, payload.Length, ct).ConfigureAwait(false);
            }

            return (header, payload);
        }

        private static async Task ReadExactAsync(Stream stream, byte[] buffer, int offset, int count, CancellationToken ct)
        {
            int read = 0;
            while (read < count)
            {
                int n = await stream.ReadAsync(buffer, offset + read, count - read, ct).ConfigureAwait(false);
                if (n == 0) throw new EndOfStreamException("Connection closed while reading.");
                read += n;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _stream?.Dispose();
            _client?.Dispose();
        }
    }
}
