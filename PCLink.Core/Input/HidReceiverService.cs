using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PCLink.Core.Protocol;

namespace PCLink.Core.Input
{
    /// <summary>
    /// メインPC側で動作。TcpConnection から HidPacket を受信し、
    /// OnHidReportReceived イベントで上位レイヤーに通知するサービス。
    /// Phase 以降は VHF ドライバへの橋渡しとなる。
    /// </summary>
    public class HidReceiverService
    {
        public event EventHandler<(HidReportType ReportType, byte[] Data)> OnHidReportReceived;

        // ── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// 受信ループを開始する。CancellationToken か EndOfStream まで継続する。
        /// </summary>
        public async Task StartAsync(TcpConnection connection, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                (PacketHeader header, byte[] payload) result;
                try
                {
                    result = await connection.ReceivePacketAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }
                catch (EndOfStreamException)       { break; } // 送信側が閉じた
                catch { break; }

                if (result.header.Type != PacketType.HidReport) continue;
                if (result.payload == null || result.payload.Length < HidPacket.HeaderSize) continue;

                HidPacket packet;
                try
                {
                    packet = HidPacket.FromBytes(result.payload);
                }
                catch { continue; }

                OnHidReportReceived?.Invoke(this, (packet.ReportType, packet.ReportData));

                // 将来: 受信したレポートを VHF 仮想 HID ドライバへ注入する
                LogReport(packet);
            }
        }

        // ── Logging (stub) ────────────────────────────────────────────────────

        private static void LogReport(HidPacket packet)
        {
            // Phase 4 以降で VHF ドライバへの注入処理に置き換える
            System.Diagnostics.Debug.WriteLine(
                $"[HidReceiver] {packet.ReportType} received, {packet.ReportData.Length} bytes, " +
                $"ts={new DateTime(packet.TimestampUtcTicks, DateTimeKind.Utc):HH:mm:ss.fff}");
        }
    }
}
