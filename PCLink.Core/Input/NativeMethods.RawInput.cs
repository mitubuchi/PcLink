using System;
using System.Runtime.InteropServices;

namespace PCLink.Core.Input
{
    internal static partial class NativeMethods
    {
        // ── Constants ─────────────────────────────────────────────────────────

        internal const uint RID_INPUT        = 0x10000003;
        internal const uint RIM_TYPEMOUSE    = 0;
        internal const uint RIM_TYPEKEYBOARD = 1;

        /// <summary>バックグラウンドでも受信 (ウィンドウがフォアグラウンドでなくてもOK)</summary>
        internal const uint RIDEV_INPUTSINK  = 0x00000100;
        /// <summary>登録解除</summary>
        internal const uint RIDEV_REMOVE     = 0x00000001;

        internal const ushort HID_USAGE_PAGE_GENERIC = 0x01;
        internal const ushort HID_USAGE_KEYBOARD     = 0x06;
        internal const ushort HID_USAGE_MOUSE        = 0x02;

        internal const ushort RI_KEY_BREAK  = 0x01;   // key-up
        internal const ushort RI_MOUSE_WHEEL = 0x0400;
        internal const ushort RI_MOUSE_LEFT_BUTTON_DOWN  = 0x0001;
        internal const ushort RI_MOUSE_LEFT_BUTTON_UP    = 0x0002;
        internal const ushort RI_MOUSE_RIGHT_BUTTON_DOWN = 0x0004;
        internal const ushort RI_MOUSE_RIGHT_BUTTON_UP   = 0x0008;
        internal const ushort RI_MOUSE_MIDDLE_BUTTON_DOWN = 0x0010;
        internal const ushort RI_MOUSE_MIDDLE_BUTTON_UP   = 0x0020;

        // ── P/Invoke ──────────────────────────────────────────────────────────

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool RegisterRawInputDevices(
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)]
            RAWINPUTDEVICE[] pRawInputDevices,
            int uiNumDevices,
            int cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern int GetRawInputData(
            IntPtr hRawInput,
            uint   uiCommand,
            IntPtr pData,
            ref int pcbSize,
            int    cbSizeHeader);

        // ── Structures ────────────────────────────────────────────────────────

        [StructLayout(LayoutKind.Sequential)]
        internal struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint   dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct RAWINPUTHEADER
        {
            public uint   dwType;
            public uint   dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct RAWMOUSE
        {
            public ushort usFlags;
            /// <summary>ulButtons の下位 16bit = usButtonFlags, 上位16bit = usButtonData</summary>
            public uint   ulButtons;
            public uint   ulRawButtons;
            public int    lLastX;
            public int    lLastY;
            public uint   ulExtraInformation;

            internal ushort ButtonFlags => (ushort)(ulButtons & 0xFFFF);
            internal ushort ButtonData  => (ushort)((ulButtons >> 16) & 0xFFFF);
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct RAWKEYBOARD
        {
            public ushort MakeCode;
            public ushort Flags;
            public ushort Reserved;
            public ushort VKey;
            public uint   Message;
            public ulong  ExtraInformation;
        }
    }
}
