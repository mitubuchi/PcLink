using System;
using System.IO;

namespace PCLink.Core.Input
{
    /// <summary>
    /// マルチタッチ HID レポート (最大10点, 101バイト固定)。
    /// [0] ContactCount  [1..100] 10 × TouchPoint (各10バイト)
    /// </summary>
    public class TouchHidReport
    {
        public const int MaxPoints   = 10;
        public const int PointSize   = 10;   // Active(1)+ContactId(1)+X(2)+Y(2)+W(2)+H(2)
        public const int ReportSize  = 1 + MaxPoints * PointSize; // 101

        public byte        ContactCount { get; set; }
        public TouchPoint[] Points      { get; set; } = new TouchPoint[MaxPoints];

        public TouchHidReport()
        {
            for (int i = 0; i < MaxPoints; i++)
                Points[i] = new TouchPoint();
        }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream(ReportSize))
            using (var w  = new BinaryWriter(ms))
            {
                w.Write(ContactCount);
                var pts = Points ?? new TouchPoint[MaxPoints];
                for (int i = 0; i < MaxPoints; i++)
                {
                    var p = (pts.Length > i && pts[i] != null) ? pts[i] : new TouchPoint();
                    w.Write(p.Active ? (byte)1 : (byte)0);
                    w.Write(p.ContactId);
                    w.Write(p.X);
                    w.Write(p.Y);
                    w.Write(p.Width);
                    w.Write(p.Height);
                }
                return ms.ToArray();
            }
        }

        public static TouchHidReport FromBytes(byte[] data)
        {
            if (data == null || data.Length < ReportSize)
                throw new ArgumentException($"Data must be at least {ReportSize} bytes.", nameof(data));

            using (var ms = new MemoryStream(data))
            using (var r  = new BinaryReader(ms))
            {
                var report = new TouchHidReport
                {
                    ContactCount = r.ReadByte()
                };
                for (int i = 0; i < MaxPoints; i++)
                {
                    report.Points[i] = new TouchPoint
                    {
                        Active    = r.ReadByte() != 0,
                        ContactId = r.ReadByte(),
                        X         = r.ReadUInt16(),
                        Y         = r.ReadUInt16(),
                        Width     = r.ReadUInt16(),
                        Height    = r.ReadUInt16()
                    };
                }
                return report;
            }
        }

        public class TouchPoint
        {
            public bool   Active    { get; set; }
            public byte   ContactId { get; set; }
            public ushort X        { get; set; }
            public ushort Y        { get; set; }
            public ushort Width    { get; set; }
            public ushort Height   { get; set; }
        }
    }
}
