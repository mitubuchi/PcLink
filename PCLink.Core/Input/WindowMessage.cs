using System;

namespace PCLink.Core.Input
{
    /// <summary>
    /// PCLink.Core で使用するプラットフォーム非依存のウィンドウメッセージ表現。
    /// WinForms 側は System.Windows.Forms.Message からこの構造体に変換して渡す。
    /// </summary>
    public struct WindowMessage
    {
        public IntPtr HWnd;
        public int    Msg;
        public IntPtr WParam;
        public IntPtr LParam;

        // ── Well-known message IDs ────────────────────────────────────────────
        public const int WM_INPUT         = 0x00FF;
        public const int WM_POINTERUPDATE = 0x0245;
        public const int WM_POINTERDOWN   = 0x0246;
        public const int WM_POINTERUP     = 0x0247;
        public const int WM_POINTERLEAVE  = 0x024A;
    }
}
