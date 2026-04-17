using System;
using System.IO;

namespace PCLink.Core.Input
{
    /// <summary>
    /// Windows Ink ペン入力の HID Digitizer レポート (11バイト固定)。
    /// [0] Flags  [1-2] X  [3-4] Y  [5-6] Pressure  [7-8] TiltX  [9-10] TiltY
    /// Flags: bit0=InRange, bit1=Touching, bit2=BarrelButton, bit3=Eraser
    /// </summary>
    public class PenHidReport
    {
        public const int ReportSize = 11;

        private const byte FlagInRange      = 0x01;
        private const byte FlagTouching     = 0x02;
        private const byte FlagBarrelButton = 0x04;
        private const byte FlagEraser       = 0x08;

        public bool   InRange      { get; set; }
        public bool   Touching     { get; set; }
        public bool   BarrelButton { get; set; }
        public bool   Eraser       { get; set; }
        /// <summary>絶対座標 X (0–32767)</summary>
        public ushort X            { get; set; }
        /// <summary>絶対座標 Y (0–32767)</summary>
        public ushort Y            { get; set; }
        /// <summary>筆圧 (0–1023)</summary>
        public ushort Pressure     { get; set; }
        /// <summary>傾き X (-90–90 度)</summary>
        public short  TiltX        { get; set; }
        /// <summary>傾き Y (-90–90 度)</summary>
        public short  TiltY        { get; set; }

        public byte[] ToBytes()
        {
            byte flags = 0;
            if (InRange)      flags |= FlagInRange;
            if (Touching)     flags |= FlagTouching;
            if (BarrelButton) flags |= FlagBarrelButton;
            if (Eraser)       flags |= FlagEraser;

            using (var ms = new MemoryStream(ReportSize))
            using (var w  = new BinaryWriter(ms))
            {
                w.Write(flags);
                w.Write(X);
                w.Write(Y);
                w.Write(Pressure);
                w.Write(TiltX);
                w.Write(TiltY);
                return ms.ToArray();
            }
        }

        public static PenHidReport FromBytes(byte[] data)
        {
            if (data == null || data.Length < ReportSize)
                throw new ArgumentException($"Data must be at least {ReportSize} bytes.", nameof(data));

            using (var ms = new MemoryStream(data))
            using (var r  = new BinaryReader(ms))
            {
                byte flags = r.ReadByte();
                return new PenHidReport
                {
                    InRange      = (flags & FlagInRange)      != 0,
                    Touching     = (flags & FlagTouching)     != 0,
                    BarrelButton = (flags & FlagBarrelButton) != 0,
                    Eraser       = (flags & FlagEraser)       != 0,
                    X            = r.ReadUInt16(),
                    Y            = r.ReadUInt16(),
                    Pressure     = r.ReadUInt16(),
                    TiltX        = r.ReadInt16(),
                    TiltY        = r.ReadInt16()
                };
            }
        }
    }
}
