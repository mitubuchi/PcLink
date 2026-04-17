using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace PCLink.Core.Display
{
    /// <summary>
    /// System.Drawing を使った JPEG フレームエンコーダ。
    /// 入力は BGRA32 ピクセルデータ、出力は JPEG バイト列。
    /// </summary>
    public static class JpegFrameEncoder
    {
        private static readonly ImageCodecInfo JpegCodec = GetJpegCodec();

        /// <summary>BGRA32 データを JPEG バイト列にエンコードする。</summary>
        public static byte[] Encode(byte[] bgraData, int width, int height, int quality = 80)
        {
            if (bgraData == null)      throw new ArgumentNullException(nameof(bgraData));
            if (width  <= 0)           throw new ArgumentException("width must be > 0.");
            if (height <= 0)           throw new ArgumentException("height must be > 0.");
            if (bgraData.Length < width * height * 4)
                throw new ArgumentException("bgraData is too small for given dimensions.");
            quality = Math.Max(1, Math.Min(100, quality));

            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                var bmpData = bmp.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format32bppArgb);
                try
                {
                    int stride = Math.Abs(bmpData.Stride);
                    if (stride == width * 4)
                    {
                        Marshal.Copy(bgraData, 0, bmpData.Scan0, width * height * 4);
                    }
                    else
                    {
                        for (int row = 0; row < height; row++)
                        {
                            IntPtr dest = bmpData.Scan0 + row * bmpData.Stride;
                            Marshal.Copy(bgraData, row * width * 4, dest, width * 4);
                        }
                    }
                }
                finally
                {
                    bmp.UnlockBits(bmpData);
                }

                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, (long)quality);

                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, JpegCodec, encoderParams);
                    return ms.ToArray();
                }
            }
        }

        /// <summary>JPEG バイト列を Bitmap にデコードする。呼び出し元が Dispose を担う。</summary>
        public static Bitmap Decode(byte[] jpegData)
        {
            if (jpegData == null || jpegData.Length == 0)
                throw new ArgumentException("jpegData is empty.", nameof(jpegData));

            using (var ms = new MemoryStream(jpegData))
            {
                // new Bitmap(ms) はストリームを閉じると壊れる可能性があるため、
                // FromStream → Clone でスタンドアロンな Bitmap を返す。
                using (var tmp = new Bitmap(ms))
                {
                    return new Bitmap(tmp);
                }
            }
        }

        private static ImageCodecInfo GetJpegCodec()
        {
            foreach (var codec in ImageCodecInfo.GetImageEncoders())
                if (codec.MimeType == "image/jpeg") return codec;
            throw new InvalidOperationException("JPEG codec not found.");
        }
    }
}
