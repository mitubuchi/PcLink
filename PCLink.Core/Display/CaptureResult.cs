using System.Drawing;

namespace PCLink.Core.Display
{
    public class CaptureResult
    {
        public static readonly CaptureResult NoFrame =
            new CaptureResult { HasNewFrame = false };

        public bool      HasNewFrame  { get; set; }
        public int       Width        { get; set; }
        public int       Height       { get; set; }
        /// <summary>BGRA32 ピクセルデータ</summary>
        public byte[]    RawBgraData  { get; set; }
        /// <summary>前回フレームから変化した矩形領域 (差分転送用)</summary>
        public Rectangle DirtyRect   { get; set; }
    }
}
