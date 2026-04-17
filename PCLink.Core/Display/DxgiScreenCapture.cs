using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PCLink.Core.Display
{
    /// <summary>
    /// DXGI Desktop Duplication API でデスクトップをキャプチャする実装。
    /// GPU がない環境では Initialize() が false を返すため、
    /// GdiScreenCapture へのフォールバックが必要。
    /// </summary>
    public class DxgiScreenCapture : IDxgiScreenCapture, IDisposable
    {
        private NativeMethods.ID3D11Device        _device;
        private NativeMethods.ID3D11DeviceContext _context;
        private NativeMethods.IDXGIOutputDuplication _duplication;
        private int  _width;
        private int  _height;
        private bool _initialized;
        private bool _disposed;

        // ── IDxgiScreenCapture ───────────────────────────────────────────────

        public bool Initialize(int monitorIndex = 0)
        {
            try
            {
                // 1. D3D11 デバイスを作成
                int hr = NativeMethods.D3D11CreateDevice(
                    IntPtr.Zero,
                    NativeMethods.D3D_DRIVER_TYPE_HARDWARE,
                    IntPtr.Zero,
                    NativeMethods.D3D11_CREATE_DEVICE_BGRA_SUPPORT,
                    IntPtr.Zero,
                    0,
                    NativeMethods.D3D11_SDK_VERSION,
                    out _device,
                    IntPtr.Zero,
                    out _context);

                if (hr < 0) return false;

                // 2. DXGI Factory → Adapter → Output → Output1 を取得
                var iidFactory = NativeMethods.IID_IDXGIFactory1;
                hr = NativeMethods.CreateDXGIFactory1(ref iidFactory, out var factory);
                if (hr < 0) return false;

                hr = factory.EnumAdapters1(0, out var adapter);
                if (hr < 0) { Marshal.ReleaseComObject(factory); return false; }

                hr = adapter.EnumOutputs((uint)monitorIndex, out var output);
                if (hr < 0) { ReleaseAll(adapter, factory); return false; }

                // IDXGIOutput → IDXGIOutput1 に QueryInterface
                var output1 = output as NativeMethods.IDXGIOutput1;
                if (output1 == null)
                {
                    ReleaseAll(output, adapter, factory);
                    return false;
                }

                // 3. Output Duplication を取得
                hr = output1.DuplicateOutput(_device, out _duplication);
                ReleaseAll(output1, adapter, factory);
                if (hr < 0) return false;

                // 4. 解像度を取得
                _duplication.GetDesc(out var desc);
                _width  = (int)desc.ModeDesc.Width;
                _height = (int)desc.ModeDesc.Height;

                _initialized = true;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public CaptureResult TryCapture()
        {
            if (!_initialized || _duplication == null)
                return CaptureResult.NoFrame;

            try
            {
                // フレームを取得 (タイムアウト 0ms = ノンブロッキング)
                int hr = _duplication.AcquireNextFrame(0, out var frameInfo, out var resource);

                if (hr == NativeMethods.DXGI_ERROR_WAIT_TIMEOUT)
                    return CaptureResult.NoFrame;

                if (hr < 0)
                {
                    HandleAccessLost(hr);
                    return CaptureResult.NoFrame;
                }

                try
                {
                    if (frameInfo.AccumulatedFrames == 0)
                        return CaptureResult.NoFrame;

                    byte[] pixels = CapturePixels();
                    var dirty = ComputeDirtyRect(frameInfo);

                    return new CaptureResult
                    {
                        HasNewFrame = true,
                        Width       = _width,
                        Height      = _height,
                        RawBgraData = pixels,
                        DirtyRect   = dirty
                    };
                }
                finally
                {
                    if (resource != null) Marshal.ReleaseComObject(resource);
                    _duplication.ReleaseFrame();
                }
            }
            catch
            {
                return CaptureResult.NoFrame;
            }
        }

        public void Release()
        {
            Dispose();
        }

        // ── Private helpers ───────────────────────────────────────────────────

        private byte[] CapturePixels()
        {
            // MapDesktopSurface でデスクトップバッファに直接アクセス
            int hr = _duplication.MapDesktopSurface(out var mapped);
            if (hr < 0)
            {
                // MapDesktopSurface が使えない場合は空バッファを返す
                // (D3D11 Staging Texture 方式は Phase 4+ で実装)
                return new byte[_width * _height * 4];
            }

            try
            {
                int byteCount = _height * mapped.Pitch;
                var pixels = new byte[byteCount];
                Marshal.Copy(mapped.pBits, pixels, 0, byteCount);

                // Pitch が Width*4 でない場合はコンパクト化
                if (mapped.Pitch == _width * 4) return pixels;

                var compact = new byte[_width * _height * 4];
                for (int row = 0; row < _height; row++)
                    Buffer.BlockCopy(pixels, row * mapped.Pitch,
                                     compact, row * _width * 4,
                                     _width * 4);
                return compact;
            }
            finally
            {
                _duplication.UnMapDesktopSurface();
            }
        }

        private Rectangle ComputeDirtyRect(NativeMethods.DXGI_OUTDUPL_FRAME_INFO frameInfo)
        {
            if (frameInfo.TotalMetadataBufferSize == 0)
                return new Rectangle(0, 0, _width, _height);

            // 差分矩形を取得して包含矩形を計算
            uint bufSize = frameInfo.TotalMetadataBufferSize;
            var buf = Marshal.AllocHGlobal((int)bufSize);
            try
            {
                _duplication.GetFrameDirtyRects(bufSize, buf, out uint needed);
                int count = (int)(needed / Marshal.SizeOf<NativeMethods.RECT_DXGI>());
                if (count == 0) return new Rectangle(0, 0, _width, _height);

                int minX = int.MaxValue, minY = int.MaxValue;
                int maxX = 0, maxY = 0;

                for (int i = 0; i < count; i++)
                {
                    var r = Marshal.PtrToStructure<NativeMethods.RECT_DXGI>(buf + i * Marshal.SizeOf<NativeMethods.RECT_DXGI>());
                    minX = Math.Min(minX, r.left);
                    minY = Math.Min(minY, r.top);
                    maxX = Math.Max(maxX, r.right);
                    maxY = Math.Max(maxY, r.bottom);
                }

                return new Rectangle(minX, minY, maxX - minX, maxY - minY);
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        private void HandleAccessLost(int hr)
        {
            if (hr == NativeMethods.DXGI_ERROR_ACCESS_LOST)
            {
                // デスクトップ構成変更後は再初期化が必要
                Dispose();
                _initialized = false;
            }
        }

        private static void ReleaseAll(params object[] objs)
        {
            foreach (var o in objs)
                if (o != null) try { Marshal.ReleaseComObject(o); } catch { }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_duplication != null) { try { Marshal.ReleaseComObject(_duplication); } catch { } _duplication = null; }
            if (_context != null)    { try { Marshal.ReleaseComObject(_context);    } catch { } _context = null; }
            if (_device != null)     { try { Marshal.ReleaseComObject(_device);     } catch { } _device = null; }

            _initialized = false;
        }
    }
}
