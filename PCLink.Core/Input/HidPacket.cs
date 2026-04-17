using System;
using System.IO;

namespace PCLink.Core.Input
{
    /// <summary>
    /// HID レポートをネットワーク転送するためのパケット。
    /// バイナリ形式: [0] ReportType  [1-8] TimestampUtcTicks  [9-12] DataLength  [13..] ReportData
    /// </summary>
    public class HidPacket
    {
        public const int HeaderSize = 13; // 1 + 8 + 4

        public HidReportType ReportType        { get; set; }
        public byte[]        ReportData        { get; set; } = Array.Empty<byte>();
        public long          TimestampUtcTicks { get; set; }

        public byte[] ToBytes()
        {
            var data = ReportData ?? Array.Empty<byte>();
            using (var ms = new MemoryStream(HeaderSize + data.Length))
            using (var w  = new BinaryWriter(ms))
            {
                w.Write((byte)ReportType);
                w.Write(TimestampUtcTicks);
                w.Write(data.Length);
                w.Write(data);
                return ms.ToArray();
            }
        }

        public static HidPacket FromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length < HeaderSize)
                throw new ArgumentException($"Data must be at least {HeaderSize} bytes.", nameof(bytes));

            using (var ms = new MemoryStream(bytes))
            using (var r  = new BinaryReader(ms))
            {
                var type   = (HidReportType)r.ReadByte();
                var ticks  = r.ReadInt64();
                var length = r.ReadInt32();
                var data   = length > 0 ? r.ReadBytes(length) : Array.Empty<byte>();

                return new HidPacket
                {
                    ReportType        = type,
                    TimestampUtcTicks = ticks,
                    ReportData        = data
                };
            }
        }
    }
}
