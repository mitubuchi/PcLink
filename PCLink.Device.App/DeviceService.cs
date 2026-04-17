using System.Net;
using System.Net.Sockets;
using PCLink.Core.Config;
using PCLink.Core.Display;
using PCLink.Core.Input;
using PCLink.Core.Protocol;
using PCLink.Core.Storage;

namespace PCLink.Device.App;

public sealed class DeviceService : IDisposable
{
    // ── Feature flags ─────────────────────────────────────────────────────
    public bool EnableDisplay  { get; set; } = true;
    public bool EnableKeyboard { get; set; } = true;
    public bool EnablePen      { get; set; } = true;
    public bool EnableTouch    { get; set; } = true;
    public bool EnableStorage  { get; set; } = false;

    // ── State ─────────────────────────────────────────────────────────────
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    // ── Events ────────────────────────────────────────────────────────────
    public event EventHandler<ConnectionState>? StateChanged;
    public event EventHandler<string>?          HostConnected;
    public event EventHandler?                  HostDisconnected;
    public event EventHandler<string>?          LogMessage;

    // ── Internals ─────────────────────────────────────────────────────────
    private TcpListener?            _listener;
    private TcpConnection?          _connection;
    private DisplayTransferService? _displayTransfer;
    private HidTransferService?     _hidTransfer;
    private InputCaptureService?    _inputCapture;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    // ── Public API ────────────────────────────────────────────────────────

    /// <summary>
    /// TCP サーバーとして Host からの接続を待ち受ける。
    /// 接続が確立されると機能サービスを起動し、切断後に再待機する。
    /// </summary>
    public async Task StartListeningAsync(
        ConnectionProfile profile, IntPtr hwnd, CancellationToken ct)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        try
        {
            _listener = new TcpListener(IPAddress.Any, profile.ControlPort);
            _listener.Start();
            SetState(ConnectionState.Connecting);   // = "Listening"
            Log($"待機中: 0.0.0.0:{profile.ControlPort}");

            while (!_cts.Token.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync(_cts.Token);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    Log($"AcceptError: {ex.Message}");
                    break;
                }

                _connection = new TcpConnection(client);
                string remote = (client.Client.RemoteEndPoint as System.Net.IPEndPoint)?.ToString() ?? "不明";
                Log($"Host が接続: {remote}");
                SetState(ConnectionState.Connected);
                HostConnected?.Invoke(this, remote);

                try
                {
                    await RunSessionAsync(hwnd, _cts.Token);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    Log($"セッションエラー: {ex.Message}");
                }
                finally
                {
                    await CleanupSessionAsync();
                    SetState(ConnectionState.Connecting);
                    HostDisconnected?.Invoke(this, EventArgs.Empty);
                    Log("Host が切断しました。再待機中...");
                }
            }
        }
        finally
        {
            _listener?.Stop();
            SetState(ConnectionState.Disconnected);
            Log("待機を終了しました。");
        }
    }

    public async Task StopAsync()
    {
        _cts?.Cancel();
        _listener?.Stop();
        await CleanupSessionAsync();
    }

    // ── Session lifecycle ─────────────────────────────────────────────────

    private async Task RunSessionAsync(IntPtr hwnd, CancellationToken ct)
    {
        var tasks = new List<Task>();

        if (EnableDisplay)
        {
            _displayTransfer = new DisplayTransferService();
            tasks.Add(RunDisplayAsync(ct));
        }

        if ((EnableKeyboard || EnablePen || EnableTouch) && hwnd != IntPtr.Zero)
        {
            _hidTransfer  = new HidTransferService();
            _inputCapture = new InputCaptureService();
            WireInputCapture();
            _inputCapture.Start(hwnd);
            await _hidTransfer.StartAsync(_connection!, ct);
        }

        if (tasks.Count > 0)
            await Task.WhenAll(tasks);
        else
            await Task.Delay(Timeout.Infinite, ct); // keep session alive
    }

    private void WireInputCapture()
    {
        if (_inputCapture == null || _hidTransfer == null) return;

        _inputCapture.OnKeyboardInput += (_, r) =>
        {
            if (EnableKeyboard)
                _hidTransfer.EnqueueReport(HidReportType.Keyboard, r.ToBytes());
        };
        _inputCapture.OnMouseInput += (_, r) =>
        {
            if (EnableKeyboard)
                _hidTransfer.EnqueueReport(HidReportType.Mouse, r.ToBytes());
        };
        _inputCapture.OnPenInput += (_, r) =>
        {
            if (EnablePen)
                _hidTransfer.EnqueueReport(HidReportType.Pen, r.ToBytes());
        };
        _inputCapture.OnTouchInput += (_, r) =>
        {
            if (EnableTouch)
                _hidTransfer.EnqueueReport(HidReportType.Touch, r.ToBytes());
        };
    }

    private async Task RunDisplayAsync(CancellationToken ct)
    {
        try
        {
            await _displayTransfer!.StartAsync(_connection!, targetFps: 30, ct);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Log($"転送エラー: {ex.Message}"); }
    }

    private async Task CleanupSessionAsync()
    {
        _inputCapture?.Stop();
        _inputCapture?.Dispose();
        _inputCapture = null;

        if (_hidTransfer != null)
        {
            await _hidTransfer.StopAsync();
            _hidTransfer.Dispose();
            _hidTransfer = null;
        }

        if (_displayTransfer != null)
        {
            await _displayTransfer.StopAsync();
            _displayTransfer.Dispose();
            _displayTransfer = null;
        }

        if (_connection != null)
        {
            await _connection.DisconnectAsync();
            _connection.Dispose();
            _connection = null;
        }
    }

    // ── WndProc bridge ────────────────────────────────────────────────────

    /// <summary>MainForm の WndProc から呼び出す。</summary>
    public void ProcessWindowMessage(PCLink.Core.Input.WindowMessage m)
        => _inputCapture?.ProcessMessage(m);

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SetState(ConnectionState s)
    {
        State = s;
        StateChanged?.Invoke(this, s);
    }

    private void Log(string msg) => LogMessage?.Invoke(this, msg);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts?.Cancel();
        _cts?.Dispose();
        _connection?.Dispose();
        _displayTransfer?.Dispose();
        _hidTransfer?.Dispose();
        _inputCapture?.Dispose();
    }
}
