using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using PCLink.Core.Protocol;

namespace PCLink.Core.Input
{
    /// <summary>
    /// サブPC側で動作。InputCaptureService のイベントを受けて
    /// TcpConnection でメインPCへ HID レポートを転送するサービス。
    /// Channel&lt;T&gt; で入力スレッドをブロックせずにバッファリングする。
    /// </summary>
    public class HidTransferService : IDisposable
    {
        private Channel<(HidReportType Type, byte[] Data)> _channel;
        private Task   _sendTask;
        private int    _seqNum;
        private bool   _disposed;

        // ── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// バックグラウンド送信ループを開始する。
        /// このメソッドはセットアップを行って即座に返る。
        /// </summary>
        public Task StartAsync(TcpConnection connection, CancellationToken ct)
        {
            _channel = Channel.CreateBounded<(HidReportType, byte[])>(
                new BoundedChannelOptions(256)
                {
                    FullMode        = BoundedChannelFullMode.DropOldest,
                    SingleReader    = true
                });

            _sendTask = RunSendLoopAsync(connection, ct);
            return Task.CompletedTask;
        }

        /// <summary>送信キューを閉じ、残りのパケットが送信されるまで待機する。</summary>
        public async Task StopAsync()
        {
            _channel?.Writer.TryComplete();
            if (_sendTask != null)
            {
                try { await _sendTask.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
        }

        /// <summary>
        /// HID レポートを送信キューに入れる。
        /// 入力スレッドから呼び出しても安全 (ノンブロッキング)。
        /// </summary>
        public void EnqueueReport(HidReportType type, byte[] data)
        {
            _channel?.Writer.TryWrite((type, data));
        }

        /// <summary>非同期版 EnqueueReport (テスト・低頻度用)。</summary>
        public async Task SendReportAsync(
            HidReportType type,
            byte[] data,
            CancellationToken ct = default)
        {
            if (_channel == null) return;
            await _channel.Writer.WriteAsync((type, data), ct).ConfigureAwait(false);
        }

        // ── Internal send loop ───────────────────────────────────────────────

        private async Task RunSendLoopAsync(TcpConnection connection, CancellationToken ct)
        {
            var reader = _channel.Reader;
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    bool hasData;
                    try
                    {
                        hasData = await reader.WaitToReadAsync(ct).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) { break; }

                    if (!hasData) break; // channel completed

                    while (reader.TryRead(out var item))
                    {
                        var packet = new HidPacket
                        {
                            ReportType        = item.Type,
                            ReportData        = item.Data ?? Array.Empty<byte>(),
                            TimestampUtcTicks = DateTime.UtcNow.Ticks
                        };

                        var payload   = packet.ToBytes();
                        var seqNum    = (uint)Interlocked.Increment(ref _seqNum);
                        var header    = PacketHeader.Create(PacketType.HidReport, (uint)payload.Length, seqNum);

                        try
                        {
                            await connection.SendPacketAsync(header, payload, ct).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) { return; }
                        catch { /* 接続エラーは上位で処理 */ }
                    }
                }
            }
            finally
            {
                _channel?.Writer.TryComplete();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _channel?.Writer.TryComplete();
        }
    }
}
