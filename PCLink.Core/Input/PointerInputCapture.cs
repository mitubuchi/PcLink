using System;

namespace PCLink.Core.Input
{
    /// <summary>
    /// WM_POINTER メッセージ群でペン・タッチ入力を取得するクラス。
    /// WinForms の WndProc から ProcessMessage を呼び出す。
    /// </summary>
    public class PointerInputCapture
    {
        public event EventHandler<PenHidReport>   OnPenInput;
        public event EventHandler<TouchHidReport> OnTouchInput;

        // デジタイザの論理座標範囲 (スクリーン解像度に応じて調整)
        private int _screenWidth  = 1920;
        private int _screenHeight = 1080;

        public void SetScreenResolution(int width, int height)
        {
            _screenWidth  = width  > 0 ? width  : 1920;
            _screenHeight = height > 0 ? height : 1080;
        }

        /// <summary>WM_POINTERDOWN / WM_POINTERUPDATE / WM_POINTERUP を処理する。</summary>
        public void ProcessMessage(WindowMessage m)
        {
            if (m.Msg != WindowMessage.WM_POINTERDOWN   &&
                m.Msg != WindowMessage.WM_POINTERUPDATE &&
                m.Msg != WindowMessage.WM_POINTERUP     &&
                m.Msg != WindowMessage.WM_POINTERLEAVE)
                return;

            uint pointerId = NativeMethods.GetPointerIdFromWParam(m.WParam);

            if (!NativeMethods.GetPointerInfo(pointerId, out var info))
                return;

            switch (info.pointerType)
            {
                case NativeMethods.PT_PEN:
                    ProcessPen(pointerId, info, m.Msg);
                    break;
                case NativeMethods.PT_TOUCH:
                    ProcessTouch(pointerId, info, m.Msg);
                    break;
            }
        }

        // ── Pen ──────────────────────────────────────────────────────────────

        private void ProcessPen(uint pointerId, NativeMethods.POINTER_INFO info, int msg)
        {
            if (!NativeMethods.GetPointerPenInfo(pointerId, out var penInfo))
                return;

            bool inRange  = (info.pointerFlags & NativeMethods.POINTER_FLAG_INRANGE)   != 0;
            bool touching = (info.pointerFlags & NativeMethods.POINTER_FLAG_INCONTACT) != 0;
            bool barrel   = (penInfo.penFlags & NativeMethods.PEN_FLAG_BARREL) != 0;
            bool eraser   = (penInfo.penFlags & NativeMethods.PEN_FLAG_ERASER) != 0;

            ushort pressure = (penInfo.penMask & NativeMethods.PEN_MASK_PRESSURE) != 0
                ? (ushort)Math.Min(1023, penInfo.pressure)
                : (ushort)0;

            short tiltX = (penInfo.penMask & NativeMethods.PEN_MASK_TILT_X) != 0
                ? (short)Math.Max(-90, Math.Min(90, penInfo.tiltX))
                : (short)0;

            short tiltY = (penInfo.penMask & NativeMethods.PEN_MASK_TILT_Y) != 0
                ? (short)Math.Max(-90, Math.Min(90, penInfo.tiltY))
                : (short)0;

            // スクリーン座標を 0–32767 に正規化
            ushort x = NormalizeCoord(info.ptPixelLocation.x, _screenWidth);
            ushort y = NormalizeCoord(info.ptPixelLocation.y, _screenHeight);

            if (msg == WindowMessage.WM_POINTERLEAVE)
            {
                inRange  = false;
                touching = false;
            }

            OnPenInput?.Invoke(this, new PenHidReport
            {
                InRange      = inRange,
                Touching     = touching,
                BarrelButton = barrel,
                Eraser       = eraser,
                X            = x,
                Y            = y,
                Pressure     = pressure,
                TiltX        = tiltX,
                TiltY        = tiltY
            });
        }

        // ── Touch ─────────────────────────────────────────────────────────────

        private readonly TouchHidReport.TouchPoint[] _touchPoints =
            new TouchHidReport.TouchPoint[TouchHidReport.MaxPoints];

        private void ProcessTouch(uint pointerId, NativeMethods.POINTER_INFO info, int msg)
        {
            if (!NativeMethods.GetPointerTouchInfo(pointerId, out var touchInfo))
                return;

            bool active = msg != WindowMessage.WM_POINTERLEAVE &&
                          (info.pointerFlags & NativeMethods.POINTER_FLAG_INCONTACT) != 0;

            byte id    = (byte)(info.pointerId & 0x0F);  // 0–9 に収める
            int  slot  = id < TouchHidReport.MaxPoints ? id : 0;

            ushort x = NormalizeCoord(info.ptPixelLocation.x, _screenWidth);
            ushort y = NormalizeCoord(info.ptPixelLocation.y, _screenHeight);

            // 接触矩形からサイズを計算 (論理ピクセル → 0–65535 スケール)
            int w = Math.Abs(touchInfo.rcContact.right  - touchInfo.rcContact.left);
            int h = Math.Abs(touchInfo.rcContact.bottom - touchInfo.rcContact.top);
            ushort width  = (ushort)Math.Min(ushort.MaxValue, w);
            ushort height = (ushort)Math.Min(ushort.MaxValue, h);

            _touchPoints[slot] = new TouchHidReport.TouchPoint
            {
                Active    = active,
                ContactId = id,
                X         = x,
                Y         = y,
                Width     = width,
                Height    = height
            };

            byte count = 0;
            var copy   = new TouchHidReport.TouchPoint[TouchHidReport.MaxPoints];
            for (int i = 0; i < TouchHidReport.MaxPoints; i++)
            {
                copy[i] = _touchPoints[i] ?? new TouchHidReport.TouchPoint();
                if (copy[i].Active) count++;
            }

            OnTouchInput?.Invoke(this, new TouchHidReport
            {
                ContactCount = count,
                Points       = copy
            });
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static ushort NormalizeCoord(int pixel, int screenSize)
        {
            if (screenSize <= 0) return 0;
            long normalized = (long)pixel * 32767 / screenSize;
            return (ushort)Math.Max(0, Math.Min(32767, normalized));
        }
    }
}
