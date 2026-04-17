using System;
using System.IO;

namespace PCLink.Core.Input
{
    /// <summary>
    /// USB HID マウスレポート (7バイト固定)。
    /// [0] Buttons  [1-2] DeltaX  [3-4] DeltaY  [5-6] WheelDelta
    /// Buttons: bit0=左ボタン, bit1=右ボタン, bit2=中ボタン
    /// </summary>
    public class MouseHidReport
    {
        public const int ReportSize = 7;

        public byte  Buttons    { get; set; }
        public short DeltaX     { get; set; }
        public short DeltaY     { get; set; }
        public short WheelDelta { get; set; }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream(ReportSize))
            using (var w  = new BinaryWriter(ms))
            {
                w.Write(Buttons);
                w.Write(DeltaX);
                w.Write(DeltaY);
                w.Write(WheelDelta);
                return ms.ToArray();
            }
        }

        public static MouseHidReport FromBytes(byte[] data)
        {
            if (data == null || data.Length < ReportSize)
                throw new ArgumentException($"Data must be at least {ReportSize} bytes.", nameof(data));

            using (var ms = new MemoryStream(data))
            using (var r  = new BinaryReader(ms))
            {
                return new MouseHidReport
                {
                    Buttons    = r.ReadByte(),
                    DeltaX     = r.ReadInt16(),
                    DeltaY     = r.ReadInt16(),
                    WheelDelta = r.ReadInt16()
                };
            }
        }
    }
}
