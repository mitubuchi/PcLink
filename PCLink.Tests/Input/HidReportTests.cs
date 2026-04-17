using System;
using PCLink.Core.Input;
using Xunit;

namespace PCLink.Tests.Input
{
    public class HidReportTests
    {
        // ── KeyboardHidReport ─────────────────────────────────────────────────

        [Fact]
        public void Keyboard_ToBytes_IsFixedSize()
        {
            var report = new KeyboardHidReport();
            Assert.Equal(KeyboardHidReport.ReportSize, report.ToBytes().Length);
        }

        [Fact]
        public void Keyboard_RoundTrip_PreservesAllFields()
        {
            var original = new KeyboardHidReport
            {
                Modifiers = 0x03, // Left Ctrl + Left Shift
                KeyCodes  = new byte[] { 0x04, 0x05, 0x06, 0x00, 0x00, 0x00 }
            };

            var bytes    = original.ToBytes();
            var restored = KeyboardHidReport.FromBytes(bytes);

            Assert.Equal(original.Modifiers, restored.Modifiers);
            Assert.Equal(original.KeyCodes,  restored.KeyCodes);
        }

        [Fact]
        public void Keyboard_FromBytes_TooShort_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                KeyboardHidReport.FromBytes(new byte[3]));
        }

        [Fact]
        public void Keyboard_ModifierOnly_ZeroKeyCodes()
        {
            var report = new KeyboardHidReport { Modifiers = 0xFF };
            var bytes  = report.ToBytes();

            Assert.Equal(0xFF, bytes[0]);
            Assert.Equal(0x00, bytes[1]); // Reserved
            for (int i = 2; i < 8; i++)
                Assert.Equal(0x00, bytes[i]);
        }

        // ── MouseHidReport ────────────────────────────────────────────────────

        [Fact]
        public void Mouse_ToBytes_IsFixedSize()
        {
            var report = new MouseHidReport();
            Assert.Equal(MouseHidReport.ReportSize, report.ToBytes().Length);
        }

        [Fact]
        public void Mouse_RoundTrip_PreservesAllFields()
        {
            var original = new MouseHidReport
            {
                Buttons    = 0x01, // left button
                DeltaX     = -50,
                DeltaY     = 120,
                WheelDelta = -3
            };

            var restored = MouseHidReport.FromBytes(original.ToBytes());

            Assert.Equal(original.Buttons,    restored.Buttons);
            Assert.Equal(original.DeltaX,     restored.DeltaX);
            Assert.Equal(original.DeltaY,     restored.DeltaY);
            Assert.Equal(original.WheelDelta, restored.WheelDelta);
        }

        [Fact]
        public void Mouse_RightClick_BitPattern()
        {
            var report = new MouseHidReport { Buttons = 0x02 };
            Assert.Equal(0x02, report.ToBytes()[0]);
        }

        // ── PenHidReport ──────────────────────────────────────────────────────

        [Fact]
        public void Pen_ToBytes_IsFixedSize()
        {
            var report = new PenHidReport();
            Assert.Equal(PenHidReport.ReportSize, report.ToBytes().Length);
        }

        [Fact]
        public void Pen_RoundTrip_PreservesAllFields()
        {
            var original = new PenHidReport
            {
                InRange      = true,
                Touching     = true,
                BarrelButton = false,
                Eraser       = false,
                X            = 16383,
                Y            = 8192,
                Pressure     = 512,
                TiltX        = -45,
                TiltY        = 30
            };

            var restored = PenHidReport.FromBytes(original.ToBytes());

            Assert.Equal(original.InRange,      restored.InRange);
            Assert.Equal(original.Touching,     restored.Touching);
            Assert.Equal(original.BarrelButton, restored.BarrelButton);
            Assert.Equal(original.Eraser,       restored.Eraser);
            Assert.Equal(original.X,            restored.X);
            Assert.Equal(original.Y,            restored.Y);
            Assert.Equal(original.Pressure,     restored.Pressure);
            Assert.Equal(original.TiltX,        restored.TiltX);
            Assert.Equal(original.TiltY,        restored.TiltY);
        }

        [Fact]
        public void Pen_EraserFlag_EncodesCorrectly()
        {
            var report = new PenHidReport { InRange = true, Eraser = true };
            var bytes  = report.ToBytes();
            Assert.Equal(0x09, bytes[0]); // bit0(InRange) | bit3(Eraser)
        }

        [Theory]
        [InlineData(true,  true,  false, false, 0x03)]
        [InlineData(false, false, true,  true,  0x0C)]
        [InlineData(true,  false, true,  false, 0x05)]
        public void Pen_FlagBitMask(bool inRange, bool touching, bool barrel, bool eraser, byte expected)
        {
            var report = new PenHidReport
            {
                InRange = inRange, Touching = touching,
                BarrelButton = barrel, Eraser = eraser
            };
            Assert.Equal(expected, report.ToBytes()[0]);
        }

        // ── TouchHidReport ────────────────────────────────────────────────────

        [Fact]
        public void Touch_ToBytes_IsFixedSize()
        {
            var report = new TouchHidReport();
            Assert.Equal(TouchHidReport.ReportSize, report.ToBytes().Length);
        }

        [Fact]
        public void Touch_RoundTrip_SinglePoint()
        {
            var original = new TouchHidReport { ContactCount = 1 };
            original.Points[0] = new TouchHidReport.TouchPoint
            {
                Active    = true,
                ContactId = 3,
                X         = 1000,
                Y         = 2000,
                Width     = 50,
                Height    = 50
            };

            var restored = TouchHidReport.FromBytes(original.ToBytes());

            Assert.Equal(1,    restored.ContactCount);
            Assert.True(restored.Points[0].Active);
            Assert.Equal(3,    restored.Points[0].ContactId);
            Assert.Equal(1000, restored.Points[0].X);
            Assert.Equal(2000, restored.Points[0].Y);
        }

        [Fact]
        public void Touch_RoundTrip_MaxPoints()
        {
            var original = new TouchHidReport { ContactCount = TouchHidReport.MaxPoints };
            for (int i = 0; i < TouchHidReport.MaxPoints; i++)
                original.Points[i] = new TouchHidReport.TouchPoint
                {
                    Active = true, ContactId = (byte)i,
                    X = (ushort)(i * 100), Y = (ushort)(i * 50)
                };

            var restored = TouchHidReport.FromBytes(original.ToBytes());

            for (int i = 0; i < TouchHidReport.MaxPoints; i++)
            {
                Assert.True(restored.Points[i].Active);
                Assert.Equal((byte)i, restored.Points[i].ContactId);
                Assert.Equal((ushort)(i * 100), restored.Points[i].X);
            }
        }

        // ── HidPacket ─────────────────────────────────────────────────────────

        [Fact]
        public void HidPacket_RoundTrip_WithKeyboardData()
        {
            var report = new KeyboardHidReport { Modifiers = 0x01, KeyCodes = new byte[] { 0x04, 0, 0, 0, 0, 0 } };
            var original = new HidPacket
            {
                ReportType        = HidReportType.Keyboard,
                ReportData        = report.ToBytes(),
                TimestampUtcTicks = DateTime.UtcNow.Ticks
            };

            var bytes    = original.ToBytes();
            var restored = HidPacket.FromBytes(bytes);

            Assert.Equal(original.ReportType,        restored.ReportType);
            Assert.Equal(original.TimestampUtcTicks, restored.TimestampUtcTicks);
            Assert.Equal(original.ReportData,        restored.ReportData);
        }

        [Fact]
        public void HidPacket_FromBytes_TooShort_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                HidPacket.FromBytes(new byte[HidPacket.HeaderSize - 1]));
        }
    }
}
