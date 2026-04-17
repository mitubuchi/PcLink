using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PCLink.Core.Display
{
    /// <summary>
    /// 接続されているモニター一覧を返すクラス。
    /// EnumDisplayMonitors / GetMonitorInfo P/Invoke を使用。
    /// </summary>
    public static class MonitorEnumerator
    {
        [ThreadStatic]
        private static List<ScreenCaptureInfo> _enumResults;

        public static IEnumerable<ScreenCaptureInfo> GetMonitors()
        {
            _enumResults = new List<ScreenCaptureInfo>();
            var callback = new NativeMethods.MonitorEnumProc(MonitorCallback);
            NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
            var results = _enumResults;
            _enumResults = null;
            return results;
        }

        private static bool MonitorCallback(
            IntPtr hMon, IntPtr hdcMon,
            ref NativeMethods.RECT_NATIVE lprcMon, IntPtr dwData)
        {
            var info = new NativeMethods.MONITORINFOEX
            {
                cbSize = (uint)Marshal.SizeOf<NativeMethods.MONITORINFOEX>()
            };

            if (NativeMethods.GetMonitorInfo(hMon, ref info))
            {
                _enumResults?.Add(new ScreenCaptureInfo
                {
                    Width         = info.rcMonitor.right  - info.rcMonitor.left,
                    Height        = info.rcMonitor.bottom - info.rcMonitor.top,
                    RefreshRateHz = 60,
                    MonitorName   = info.szDevice ?? string.Empty
                });
            }
            return true;
        }
    }
}
