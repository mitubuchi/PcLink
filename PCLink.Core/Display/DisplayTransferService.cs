using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using PCLink.Core.Protocol;

namespace PCLink.Core.Display
{
    /// <summary>
    /// サブPC側で動作するキャプチャ → エンコード → 転送パイプライン。
    /// </summary>
    public class DisplayTransferService : IDisposable
    {
        public const int MaxPacketPayload = 65536;

        private readonly IDxgiScreenCapture _capture;
        private readonly Func<byte[], int, int, int, byte[]> _encoder;

        private int   _frameNumber;
        private int   _fpsCounter;
        private float _currentFps;
        private Task  _sendTask;
        private bool  _disposed;

        /// <summary>直近 1 秒間の実転送 FPS。</summary>
        public float CurrentFps => _currentFps;

        // ── Constructors ─────────────────────────────────────────────────────

        /// <summary>本番用コンストラクタ (DXGI → GDI フォールバック)。</summary>
        public DisplayTransferService() : this(null, null) { }

        /// <summary>テスト用: キャプチャとエンコーダを外部から注入できる。</summary>
        public DisplayTransferService(
            IDxgiScreenCapture capture,
            Func<byte[], int, int, int, byte[]> encoder)
        {
            _capture = capture ?? CreateBestCapture();
            _encoder = encoder ?? ((bgra, w, h, q) => JpegFrameEncoder.Encode(bgra, w, h, q));
        }

        // ── Public API ────────────────────────────────────────────────────────

        public async Task StartAsync(TcpConnection connection, int targetFps, CancellationToken ct)
        {
            if (!_capture.Initialize())
                throw new InvalidOperationException("Screen capture initialization failed.");

            _sendTask = RunPipelineAsync(connection, targetFps, ct);
            await _sendTask.ConfigureAwait(false);
        }

        public async Task StopAsync()
        {
            _capture.Release();
            if (_sendTask != null)
            {
                try { await _sendTask.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
        }

        // ── Pipeline ──────────────────────────────────────────────────────────

        private async Task RunPipelineAsync(TcpConnection connection, int targetFps, CancellationToken ct)
        {
            if (targetFps <= 0) targetFps = 30;
            long intervalTicks = TimeSpan.TicksPerSecond / targetFps;

            var fpsTimer    = Stopwatch.StartNew();
            int frameCount  = 0;
            int quality     = 80;

            while (!ct.IsCancellationRequested)
            {
                long frameStart = Stopwatch.GetTimestamp();

                var result = _capture.TryCapture();
                if (result.HasNewFrame && result.DirtyRect != System.Drawing.Rectangle.Empty)
                {
                    byte[] encoded = _encoder(result.RawBgraData, result.Width, result.Height, quality);

                    var frame = new DisplayFrame
                    {
                        Width             = result.Width,
                        Height            = result.Height,
                        FrameNumber       = Interlocked.Increment(ref _frameNumber),
                        TimestampUtcTicks = DateTime.UtcNow.Ticks,
                        Encoding          = FrameEncoding.Jpeg,
                        EncodedData       = encoded,
                        DirtyRect         = result.DirtyRect
                    };

                    await SendFrameAsync(connection, frame, ct).ConfigureAwait(false);
                    frameCount++;
                }

                // FPS 計測 (1秒ごとに更新)
                if (fpsTimer.Elapsed.TotalSeconds >= 1.0)
                {
                    _currentFps = frameCount / (float)fpsTimer.Elapsed.TotalSeconds;
                    frameCount  = 0;
                    fpsTimer.Restart();
                }

                // インターバル調整
                long elapsed = Stopwatch.GetTimestamp() - frameStart;
                long remaining = intervalTicks - elapsed * TimeSpan.TicksPerSecond / Stopwatch.Frequency;
                if (remaining > 0)
                {
                    int delayMs = (int)(remaining / TimeSpan.TicksPerMillisecond);
                    try { await Task.Delay(Math.Max(1, delayMs), ct).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }

        private async Task SendFrameAsync(TcpConnection connection, DisplayFrame frame, CancellationToken ct)
        {
            byte[] payload = frame.ToBytes();

            // 大きいフレームは MaxPacketPayload 単位で分割送信
            int offset = 0;
            uint seqNum = (uint)frame.FrameNumber;

            while (offset < payload.Length)
            {
                int chunkSize = Math.Min(MaxPacketPayload, payload.Length - offset);
                var chunk = new byte[chunkSize];
                Buffer.BlockCopy(payload, offset, chunk, 0, chunkSize);

                var header = PacketHeader.Create(PacketType.DisplayFrame, (uint)chunkSize, seqNum);
                await connection.SendPacketAsync(header, chunk, ct).ConfigureAwait(false);

                offset += chunkSize;
                seqNum++;
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static IDxgiScreenCapture CreateBestCapture()
        {
            var dxgi = new DxgiScreenCapture();
            if (dxgi.Initialize()) { dxgi.Release(); return new DxgiScreenCapture(); }
            dxgi.Dispose();
            return new GdiScreenCapture();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _capture?.Release();
        }
    }
}
