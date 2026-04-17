using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace PCLink.Core.Display
{
    /// <summary>
    /// GDI (Graphics.CopyFromScreen) ベースの画面キャプチャ。
    /// DXGI が使えない環境向けフォールバック実装。
    /// </summary>
    public class GdiScreenCapture : IDxgiScreenCapture, IDisposable
    {
        private int _screenX;
        private int _screenY;
        private int _width;
        private int _height;
        private bool _initialized;
        private bool _disposed;

        private byte[] _prevFrame;

        // ── IDxgiScreenCapture ───────────────────────────────────────────────

        public bool Initialize(int monitorIndex = 0)
        {
            var monitors = MonitorEnumerator.GetMonitors();
            int idx = 0;
            foreach (var m in monitors)
            {
                if (idx++ == monitorIndex)
                {
                    _width  = m.Width;
                    _height = m.Height;
                    _screenX = 0;
                    _screenY = 0;
                    _initialized = true;
                    return true;
                }
            }

            // フォールバック: GetSystemMetrics でプライマリ画面の解像度を取得
            _width  = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
            _height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            if (_width <= 0)  _width  = 1920;
            if (_height <= 0) _height = 1080;
            _screenX = 0;
            _screenY = 0;
            _initialized = true;
            return true;
        }

        public CaptureResult TryCapture()
        {
            if (!_initialized) return CaptureResult.NoFrame;

            byte[] pixels;
            try
            {
                pixels = CaptureScreenBgra();
            }
            catch
            {
                return CaptureResult.NoFrame;
            }

            // 差分矩形を計算
            var dirty = ComputeDirtyRect(pixels, _prevFrame, _width, _height);
            _prevFrame = pixels;

            return new CaptureResult
            {
                HasNewFrame = true,
                Width       = _width,
                Height      = _height,
                RawBgraData = pixels,
                DirtyRect   = dirty
            };
        }

        public void Release() => Dispose();

        // ── Implementation ────────────────────────────────────────────────────

        private byte[] CaptureScreenBgra()
        {
            using (var bmp = new Bitmap(_width, _height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(_screenX, _screenY, 0, 0,
                        new Size(_width, _height), CopyPixelOperation.SourceCopy);
                }

                var bmpData = bmp.LockBits(
                    new Rectangle(0, 0, _width, _height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb);
                try
                {
                    int stride     = bmpData.Stride;
                    int byteCount  = stride * _height;
                    var rawData    = new byte[byteCount];
                    System.Runtime.InteropServices.Marshal.Copy(bmpData.Scan0, rawData, 0, byteCount);

                    // Stride が Width*4 でない場合はコンパクト化
                    if (stride == _width * 4) return rawData;

                    var compact = new byte[_width * _height * 4];
                    for (int row = 0; row < _height; row++)
                        Buffer.BlockCopy(rawData, row * stride,
                                         compact, row * _width * 4, _width * 4);
                    return compact;
                }
                finally
                {
                    bmp.UnlockBits(bmpData);
                }
            }
        }

        private static Rectangle ComputeDirtyRect(byte[] current, byte[] prev, int w, int h)
        {
            if (prev == null || prev.Length != current.Length)
                return new Rectangle(0, 0, w, h);

            int minX = w, minY = h, maxX = 0, maxY = 0;
            int stride = w * 4;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int off = y * stride + x * 4;
                    if (current[off]     != prev[off]     ||
                        current[off + 1] != prev[off + 1] ||
                        current[off + 2] != prev[off + 2])
                    {
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            return minX > maxX
                ? Rectangle.Empty
                : new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _prevFrame = null;
        }
    }
}
