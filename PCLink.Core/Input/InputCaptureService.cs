using System;

namespace PCLink.Core.Input
{
    /// <summary>
    /// RawInputCapture と PointerInputCapture を統合して管理するサービスクラス。
    /// WinForms 側は Start() を呼び出してから、WndProc で ProcessMessage() を呼ぶ。
    /// </summary>
    public class InputCaptureService : IDisposable
    {
        private readonly RawInputCapture     _rawInput;
        private readonly PointerInputCapture _pointer;
        private bool _started;
        private bool _disposed;

        // ── 統合イベント ─────────────────────────────────────────────────────

        public event EventHandler<KeyboardHidReport> OnKeyboardInput;
        public event EventHandler<MouseHidReport>    OnMouseInput;
        public event EventHandler<PenHidReport>      OnPenInput;
        public event EventHandler<TouchHidReport>    OnTouchInput;

        public InputCaptureService()
        {
            _rawInput = new RawInputCapture();
            _pointer  = new PointerInputCapture();

            _rawInput.OnKeyboardInput += (s, e) => OnKeyboardInput?.Invoke(this, e);
            _rawInput.OnMouseInput    += (s, e) => OnMouseInput?.Invoke(this, e);
            _pointer.OnPenInput       += (s, e) => OnPenInput?.Invoke(this, e);
            _pointer.OnTouchInput     += (s, e) => OnTouchInput?.Invoke(this, e);
        }

        /// <summary>キャプチャを開始する。hwnd は受信ウィンドウのハンドル。</summary>
        public void Start(IntPtr hwnd)
        {
            if (_started) return;
            _rawInput.Register(hwnd);
            _started = true;
        }

        /// <summary>キャプチャを停止する。</summary>
        public void Stop()
        {
            if (!_started) return;
            _rawInput.Unregister();
            _started = false;
        }

        /// <summary>WinForms WndProc からウィンドウメッセージを処理する。</summary>
        public void ProcessMessage(WindowMessage m)
        {
            if (!_started) return;
            _rawInput.ProcessMessage(m);
            _pointer.ProcessMessage(m);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }
    }
}
