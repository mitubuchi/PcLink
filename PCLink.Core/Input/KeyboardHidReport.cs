using System;

namespace PCLink.Core.Input
{
    /// <summary>
    /// USB HID キーボードレポート (8バイト固定)。
    /// [0] Modifiers  [1] Reserved  [2-7] KeyCodes (最大6キー同時押し)
    /// </summary>
    public class KeyboardHidReport
    {
        public const int ReportSize = 8;

        public byte Modifiers { get; set; }
        public byte Reserved  { get; set; } = 0;
        public byte[] KeyCodes { get; set; } = new byte[6];

        public byte[] ToBytes()
        {
            var result = new byte[ReportSize];
            result[0] = Modifiers;
            result[1] = Reserved;
            var src = KeyCodes ?? new byte[6];
            Array.Copy(src, 0, result, 2, Math.Min(src.Length, 6));
            return result;
        }

        public static KeyboardHidReport FromBytes(byte[] data)
        {
            if (data == null || data.Length < ReportSize)
                throw new ArgumentException($"Data must be at least {ReportSize} bytes.", nameof(data));

            var keyCodes = new byte[6];
            Array.Copy(data, 2, keyCodes, 0, 6);

            return new KeyboardHidReport
            {
                Modifiers = data[0],
                Reserved  = data[1],
                KeyCodes  = keyCodes
            };
        }
    }
}
