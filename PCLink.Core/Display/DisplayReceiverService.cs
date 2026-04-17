using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PCLink.Core.Protocol;

namespace PCLink.Core.Display
{
    /// <summary>
    /// メインPC側で動作する受信 → デコード → Bitmap 発行サービス。
    /// 将来的に IddCx 仮想ディスプレイドライバへの橋渡しになる。
    /// 今は PictureBox への描画に使用する。
    /// </summary>
    public class DisplayReceiverService
    {
        public event EventHandler<Bitmap> OnFrameReceived;

        // ── Public API ────────────────────────────────────────────────────────

        public async Task StartAsync(TcpConnection connection, CancellationToken ct)
        {
            // フレームチャンク再構成バッファ (大フレーム分割対応)
            byte[] frameBuffer = null;
            int    frameBufferOffset = 0;
            int    expectedTotal     = 0;
            int    lastFrameNumber   = -1;

            while (!ct.IsCancellationRequested)
            {
                (PacketHeader header, byte[] payload) result;
                try
                {
                    result = await connection.ReceivePacketAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }
                catch (EndOfStreamException)       { break; }
                catch { break; }

                if (result.header.Type != PacketType.DisplayFrame) continue;
                if (result.payload == null || result.payload.Length == 0) continue;

                // チャンク再構成
                byte[] complete = ReassembleChunk(
                    result.payload,
                    (int)result.header.SequenceNumber,
                    ref frameBuffer,
                    ref frameBufferOffset,
                    ref expectedTotal,
                    ref lastFrameNumber);

                if (complete == null) continue;

                // DisplayFrame をデコードして Bitmap に変換
                DisplayFrame frame;
                try { frame = DisplayFrame.FromBytes(complete); }
                catch { continue; }

                Bitmap bmp = DecodeToBitmap(frame);
                if (bmp == null) continue;

                OnFrameReceived?.Invoke(this, bmp);
            }
        }

        // ── Private helpers ───────────────────────────────────────────────────

        /// <summary>
        /// 分割送信されたチャンクを再構成する。
        /// 完成したフレームのバイト列、または未完成の場合は null を返す。
        /// </summary>
        private static byte[] ReassembleChunk(
            byte[] chunk, int seqNum,
            ref byte[] buffer, ref int offset, ref int expected, ref int lastFrame)
        {
            // チャンクの先頭バイトが DisplayFrame ヘッダー開始であるかを確認
            // (シーケンス番号がフレーム番号のチャンクインデックスになっている)
            // 簡易実装: 先頭チャンクの場合はフレームサイズを読んでバッファを確保
            if (chunk.Length >= DisplayFrame.HeaderSize)
            {
                // 最初の 4 バイト以降でフレームを構成できるか確認
                // 先頭チャンクを判別: 直前の seqNum + 1 でない場合は先頭とみなす
                bool isFirst = (buffer == null) || (seqNum != lastFrame + 1);

                if (isFirst)
                {
                    // ペイロードのサイズを読んで totalSize を算出
                    int dataLength = ReadInt32At(chunk, 37);
                    expected = DisplayFrame.HeaderSize + dataLength;
                    buffer   = new byte[expected];
                    offset   = 0;
                }
            }

            if (buffer == null) return null;

            int copy = Math.Min(chunk.Length, buffer.Length - offset);
            Buffer.BlockCopy(chunk, 0, buffer, offset, copy);
            offset += copy;
            lastFrame = seqNum;

            if (offset >= expected)
            {
                var complete = buffer;
                buffer = null;
                offset = 0;
                return complete;
            }

            return null;
        }

        private static int ReadInt32At(byte[] data, int index)
        {
            if (data.Length < index + 4) return 0;
            return BitConverter.ToInt32(data, index);
        }

        private static Bitmap DecodeToBitmap(DisplayFrame frame)
        {
            if (frame.EncodedData == null || frame.EncodedData.Length == 0)
                return null;

            try
            {
                switch (frame.Encoding)
                {
                    case FrameEncoding.Jpeg:
                        return JpegFrameEncoder.Decode(frame.EncodedData);

                    case FrameEncoding.Raw:
                        return BgraToArgbBitmap(frame.EncodedData, frame.Width, frame.Height);

                    default:
                        return null;
                }
            }
            catch
            {
                return null;
            }
        }

        private static Bitmap BgraToArgbBitmap(byte[] bgra, int w, int h)
        {
            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var bmpData = bmp.LockBits(
                new Rectangle(0, 0, w, h),
                System.Drawing.Imaging.ImageLockMode.WriteOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                System.Runtime.InteropServices.Marshal.Copy(bgra, 0, bmpData.Scan0,
                    Math.Min(bgra.Length, w * h * 4));
            }
            finally { bmp.UnlockBits(bmpData); }
            return bmp;
        }
    }
}
