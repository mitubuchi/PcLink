using System;
using System.Threading;
using System.Threading.Tasks;
using PCLink.Core.Config;

namespace PCLink.Core.Protocol
{
    public class ConnectionManager : IDisposable
    {
        private TcpConnection _controlConnection;
        private TcpConnection _heartbeatConnection;
        private ConnectionState _state = ConnectionState.Disconnected;
        private bool _disposed;
        private int _sequenceNumber;

        public ConnectionState State
        {
            get => _state;
            private set
            {
                if (_state == value) return;
                _state = value;
                OnStateChanged?.Invoke(this, value);
            }
        }

        public event EventHandler<ConnectionState> OnStateChanged;

        public async Task ConnectAsync(ConnectionProfile profile, CancellationToken ct = default)
        {
            State = ConnectionState.Connecting;
            try
            {
                _controlConnection = new TcpConnection();
                using (var timeout = new CancellationTokenSource(profile.ConnectionTimeoutMs))
                using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token))
                {
                    await _controlConnection.ConnectAsync(profile.HostIpAddress, profile.ControlPort, linked.Token)
                        .ConfigureAwait(false);
                }

                _controlConnection.OnError += OnConnectionError;
                _controlConnection.OnDisconnected += OnConnectionDisconnected;

                State = ConnectionState.Connected;
            }
            catch (Exception)
            {
                State = ConnectionState.Error;
                throw;
            }
        }

        public async Task DisconnectAsync()
        {
            if (_controlConnection != null)
            {
                await _controlConnection.DisconnectAsync().ConfigureAwait(false);
                _controlConnection.Dispose();
                _controlConnection = null;
            }
            if (_heartbeatConnection != null)
            {
                await _heartbeatConnection.DisconnectAsync().ConfigureAwait(false);
                _heartbeatConnection.Dispose();
                _heartbeatConnection = null;
            }
            State = ConnectionState.Disconnected;
        }

        public async Task StartHeartbeatAsync(CancellationToken ct)
        {
            if (_controlConnection == null || !_controlConnection.IsConnected)
                throw new InvalidOperationException("Not connected.");

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var seq = (uint)Interlocked.Increment(ref _sequenceNumber);
                    var header = PacketHeader.Create(PacketType.Heartbeat, 0, seq);

                    await _controlConnection.SendPacketAsync(header, null, ct).ConfigureAwait(false);
                    await Task.Delay(2000, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    OnConnectionError(this, ex);
                    break;
                }
            }
        }

        private void OnConnectionError(object sender, Exception ex)
        {
            State = ConnectionState.Error;
        }

        private void OnConnectionDisconnected(object sender, EventArgs e)
        {
            State = ConnectionState.Disconnected;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _controlConnection?.Dispose();
            _heartbeatConnection?.Dispose();
        }
    }
}
