using System;
using System.Drawing;
using System.IO;

namespace PCLink.Core.Display
{
    /// <summary>
    /// エンコード済みフレームデータ。
    /// バイナリ形式: [0] Encoding  [1-4] Width  [5-8] Height
    ///   [9-12] FrameNumber  [13-20] TimestampUtcTicks
    ///   [21-36] DirtyRect (4xint)  [37-40] DataLength  [41..] EncodedData
    /// </summary>
    public class DisplayFrame
    {
        public const int HeaderSize = 41;

        public int           Width             { get; set; }
        public int           Height            { get; set; }
        public int           FrameNumber       { get; set; }
        public long          TimestampUtcTicks { get; set; }
        public FrameEncoding Encoding          { get; set; } = FrameEncoding.Jpeg;
        public byte[]        EncodedData       { get; set; } = Array.Empty<byte>();
        public Rectangle     DirtyRect         { get; set; }

        public byte[] ToBytes()
        {
            var data = EncodedData ?? Array.Empty<byte>();
            using (var ms = new MemoryStream(HeaderSize + data.Length))
            using (var w  = new BinaryWriter(ms))
            {
                w.Write((byte)Encoding);
                w.Write(Width);
                w.Write(Height);
                w.Write(FrameNumber);
                w.Write(TimestampUtcTicks);
                w.Write(DirtyRect.X);
                w.Write(DirtyRect.Y);
                w.Write(DirtyRect.Width);
                w.Write(DirtyRect.Height);
                w.Write(data.Length);
                w.Write(data);
                return ms.ToArray();
            }
        }

        public static DisplayFrame FromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length < HeaderSize)
                throw new ArgumentException($"Data must be at least {HeaderSize} bytes.", nameof(bytes));

            using (var ms = new MemoryStream(bytes))
            using (var r  = new BinaryReader(ms))
            {
                var enc    = (FrameEncoding)r.ReadByte();
                var width  = r.ReadInt32();
                var height = r.ReadInt32();
                var frame  = r.ReadInt32();
                var ticks  = r.ReadInt64();
                var rx     = r.ReadInt32();
                var ry     = r.ReadInt32();
                var rw     = r.ReadInt32();
                var rh     = r.ReadInt32();
                var len    = r.ReadInt32();
                var data   = len > 0 ? r.ReadBytes(len) : Array.Empty<byte>();

                return new DisplayFrame
                {
                    Encoding          = enc,
                    Width             = width,
                    Height            = height,
                    FrameNumber       = frame,
                    TimestampUtcTicks = ticks,
                    DirtyRect         = new Rectangle(rx, ry, rw, rh),
                    EncodedData       = data
                };
            }
        }
    }
}
