using System;
using System.Runtime.InteropServices;

namespace PCLink.Core.Input
{
    internal static partial class NativeMethods
    {
        // ── Pointer Type Constants ─────────────────────────────────────────────

        internal const uint PT_TOUCH = 0x00000002;
        internal const uint PT_PEN   = 0x00000003;

        // ── Pointer Flags ─────────────────────────────────────────────────────

        internal const uint POINTER_FLAG_INRANGE   = 0x00000002;
        internal const uint POINTER_FLAG_INCONTACT = 0x00000004;

        // ── Pen Flags ─────────────────────────────────────────────────────────

        internal const uint PEN_FLAG_BARREL = 0x00000001;
        internal const uint PEN_FLAG_ERASER = 0x00000004;

        // ── Pen Mask ─────────────────────────────────────────────────────────

        internal const uint PEN_MASK_PRESSURE = 0x00000001;
        internal const uint PEN_MASK_TILT_X   = 0x00000004;
        internal const uint PEN_MASK_TILT_Y   = 0x00000008;

        // ── P/Invoke ──────────────────────────────────────────────────────────

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetPointerInfo(
            uint pointerId,
            out  POINTER_INFO pointerInfo);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetPointerPenInfo(
            uint pointerId,
            out  POINTER_PEN_INFO penInfo);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetPointerTouchInfo(
            uint pointerId,
            out  POINTER_TOUCH_INFO touchInfo);

        // ── Structures ────────────────────────────────────────────────────────

        [StructLayout(LayoutKind.Sequential)]
        internal struct NPOINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct NRECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINTER_INFO
        {
            public uint   pointerType;
            public uint   pointerId;
            public uint   frameId;
            public uint   pointerFlags;
            public IntPtr sourceDevice;
            public IntPtr hwndTarget;
            public NPOINT ptPixelLocation;
            public NPOINT ptHimetricLocation;
            public NPOINT ptPixelLocationRaw;
            public NPOINT ptHimetricLocationRaw;
            public uint   dwTime;
            public uint   historyCount;
            public int    InputData;
            public uint   dwKeyStates;
            public ulong  PerformanceCount;
            public uint   ButtonChangeType;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINTER_PEN_INFO
        {
            public POINTER_INFO pointerInfo;
            public uint   penFlags;
            public uint   penMask;
            public uint   pressure;
            public uint   rotation;
            public int    tiltX;
            public int    tiltY;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINTER_TOUCH_INFO
        {
            public POINTER_INFO pointerInfo;
            public uint   touchFlags;
            public uint   touchMask;
            public NRECT  rcContact;
            public NRECT  rcContactRaw;
            public uint   orientation;
            public uint   pressure;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>WM_POINTER* の wParam からポインタ ID を取得する。</summary>
        internal static uint GetPointerIdFromWParam(IntPtr wParam)
            => (uint)(wParam.ToInt64() & 0xFFFF);
    }
}
