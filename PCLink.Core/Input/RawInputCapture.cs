using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PCLink.Core.Input
{
    /// <summary>
    /// RawInput API でキーボード・マウスイベントを取得するクラス。
    /// WinForms の WndProc から ProcessMessage を呼び出す。
    /// </summary>
    public class RawInputCapture
    {
        public event EventHandler<KeyboardHidReport> OnKeyboardInput;
        public event EventHandler<MouseHidReport>    OnMouseInput;

        private byte _mouseButtons; // 現在のボタン押下状態ビットマスク

        // ── Registration ─────────────────────────────────────────────────────

        public void Register(IntPtr hwnd)
        {
            var devices = new[]
            {
                new NativeMethods.RAWINPUTDEVICE
                {
                    usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC,
                    usUsage     = NativeMethods.HID_USAGE_KEYBOARD,
                    dwFlags     = NativeMethods.RIDEV_INPUTSINK,
                    hwndTarget  = hwnd
                },
                new NativeMethods.RAWINPUTDEVICE
                {
                    usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC,
                    usUsage     = NativeMethods.HID_USAGE_MOUSE,
                    dwFlags     = NativeMethods.RIDEV_INPUTSINK,
                    hwndTarget  = hwnd
                }
            };

            NativeMethods.RegisterRawInputDevices(
                devices,
                devices.Length,
                Marshal.SizeOf<NativeMethods.RAWINPUTDEVICE>());
        }

        public void Unregister()
        {
            var devices = new[]
            {
                new NativeMethods.RAWINPUTDEVICE
                {
                    usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC,
                    usUsage     = NativeMethods.HID_USAGE_KEYBOARD,
                    dwFlags     = NativeMethods.RIDEV_REMOVE,
                    hwndTarget  = IntPtr.Zero
                },
                new NativeMethods.RAWINPUTDEVICE
                {
                    usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC,
                    usUsage     = NativeMethods.HID_USAGE_MOUSE,
                    dwFlags     = NativeMethods.RIDEV_REMOVE,
                    hwndTarget  = IntPtr.Zero
                }
            };

            NativeMethods.RegisterRawInputDevices(
                devices,
                devices.Length,
                Marshal.SizeOf<NativeMethods.RAWINPUTDEVICE>());
        }

        // ── Message Processing ───────────────────────────────────────────────

        /// <summary>WinForms の WndProc から WM_INPUT (0x00FF) を渡す。</summary>
        public void ProcessMessage(WindowMessage m)
        {
            if (m.Msg != WindowMessage.WM_INPUT) return;

            int headerSize = Marshal.SizeOf<NativeMethods.RAWINPUTHEADER>();
            int size = 0;

            // 必要なバッファサイズを取得
            NativeMethods.GetRawInputData(m.LParam, NativeMethods.RID_INPUT,
                IntPtr.Zero, ref size, headerSize);

            if (size <= 0) return;

            var buffer = new byte[size];
            var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                IntPtr ptr = handle.AddrOfPinnedObject();
                int read = NativeMethods.GetRawInputData(m.LParam, NativeMethods.RID_INPUT,
                    ptr, ref size, headerSize);
                if (read <= 0) return;

                var header  = Marshal.PtrToStructure<NativeMethods.RAWINPUTHEADER>(ptr);
                IntPtr data = ptr + headerSize;

                if (header.dwType == NativeMethods.RIM_TYPEKEYBOARD)
                    ProcessKeyboard(Marshal.PtrToStructure<NativeMethods.RAWKEYBOARD>(data));
                else if (header.dwType == NativeMethods.RIM_TYPEMOUSE)
                    ProcessMouse(Marshal.PtrToStructure<NativeMethods.RAWMOUSE>(data));
            }
            finally
            {
                handle.Free();
            }
        }

        // ── Keyboard ─────────────────────────────────────────────────────────

        private readonly List<byte> _activeKeys = new List<byte>(6);

        private void ProcessKeyboard(NativeMethods.RAWKEYBOARD raw)
        {
            bool isKeyUp  = (raw.Flags & NativeMethods.RI_KEY_BREAK) != 0;
            byte hidCode  = VKeyToHid(raw.VKey);
            byte modifier = VKeyToModifier(raw.VKey);

            if (modifier != 0)
            {
                // モディファイアキーの処理
                // 実際の状態は GetKeyState で取得するが、ここでは簡易実装
                var report = new KeyboardHidReport
                {
                    Modifiers = isKeyUp ? (byte)0 : modifier,
                    KeyCodes  = new byte[6]
                };
                OnKeyboardInput?.Invoke(this, report);
                return;
            }

            if (hidCode == 0) return;

            if (!isKeyUp)
            {
                if (!_activeKeys.Contains(hidCode) && _activeKeys.Count < 6)
                    _activeKeys.Add(hidCode);
            }
            else
            {
                _activeKeys.Remove(hidCode);
            }

            var keyCodes = new byte[6];
            _activeKeys.CopyTo(keyCodes, 0);

            OnKeyboardInput?.Invoke(this, new KeyboardHidReport
            {
                Modifiers = 0,
                KeyCodes  = keyCodes
            });
        }

        // ── Mouse ─────────────────────────────────────────────────────────────

        private void ProcessMouse(NativeMethods.RAWMOUSE raw)
        {
            var flags = raw.ButtonFlags;

            if ((flags & NativeMethods.RI_MOUSE_LEFT_BUTTON_DOWN)   != 0) _mouseButtons |= 0x01;
            if ((flags & NativeMethods.RI_MOUSE_LEFT_BUTTON_UP)     != 0) _mouseButtons &= unchecked((byte)~0x01);
            if ((flags & NativeMethods.RI_MOUSE_RIGHT_BUTTON_DOWN)  != 0) _mouseButtons |= 0x02;
            if ((flags & NativeMethods.RI_MOUSE_RIGHT_BUTTON_UP)    != 0) _mouseButtons &= unchecked((byte)~0x02);
            if ((flags & NativeMethods.RI_MOUSE_MIDDLE_BUTTON_DOWN) != 0) _mouseButtons |= 0x04;
            if ((flags & NativeMethods.RI_MOUSE_MIDDLE_BUTTON_UP)   != 0) _mouseButtons &= unchecked((byte)~0x04);

            short wheel = (flags & NativeMethods.RI_MOUSE_WHEEL) != 0
                ? (short)raw.ButtonData
                : (short)0;

            OnMouseInput?.Invoke(this, new MouseHidReport
            {
                Buttons    = _mouseButtons,
                DeltaX     = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, raw.lLastX)),
                DeltaY     = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, raw.lLastY)),
                WheelDelta = wheel
            });
        }

        // ── VKey Mapping ─────────────────────────────────────────────────────

        /// <summary>Windows Virtual Key コードを USB HID Usage に変換する。</summary>
        private static byte VKeyToHid(ushort vkey)
        {
            // A–Z
            if (vkey >= 0x41 && vkey <= 0x5A) return (byte)(vkey - 0x41 + 0x04);
            // 1–9
            if (vkey >= 0x31 && vkey <= 0x39) return (byte)(vkey - 0x31 + 0x1E);
            // 0
            if (vkey == 0x30) return 0x27;
            // F1–F12
            if (vkey >= 0x70 && vkey <= 0x7B) return (byte)(vkey - 0x70 + 0x3A);

            switch (vkey)
            {
                case 0x08: return 0x2A; // Backspace
                case 0x09: return 0x2B; // Tab
                case 0x0D: return 0x28; // Enter
                case 0x1B: return 0x29; // Escape
                case 0x20: return 0x2C; // Space
                case 0x25: return 0x50; // Left arrow
                case 0x26: return 0x52; // Up arrow
                case 0x27: return 0x4F; // Right arrow
                case 0x28: return 0x51; // Down arrow
                case 0x2E: return 0x4C; // Delete
                case 0x24: return 0x4A; // Home
                case 0x23: return 0x4D; // End
                case 0x21: return 0x4B; // Page Up
                case 0x22: return 0x4E; // Page Down
                default:   return 0;
            }
        }

        /// <summary>モディファイアキーのビットマスクを返す。非モディファイアは 0。</summary>
        private static byte VKeyToModifier(ushort vkey)
        {
            switch (vkey)
            {
                case 0xA2: return 0x01; // Left Ctrl
                case 0xA0: return 0x02; // Left Shift
                case 0xA4: return 0x04; // Left Alt
                case 0x5B: return 0x08; // Left Win
                case 0xA3: return 0x10; // Right Ctrl
                case 0xA1: return 0x20; // Right Shift
                case 0xA5: return 0x40; // Right Alt
                case 0x5C: return 0x80; // Right Win
                default:   return 0;
            }
        }
    }
}
