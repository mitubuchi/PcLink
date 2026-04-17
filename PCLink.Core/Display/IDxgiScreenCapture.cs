namespace PCLink.Core.Display
{
    /// <summary>
    /// 画面キャプチャ実装を抽象化するインターフェース。
    /// DXGI Desktop Duplication と GDI フォールバックで差し替え可能。
    /// </summary>
    public interface IDxgiScreenCapture
    {
        bool Initialize(int monitorIndex = 0);
        CaptureResult TryCapture();
        void Release();
    }
}
