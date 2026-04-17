using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using PCLink.Core.Input;
using PCLink.Core.Protocol;
using Xunit;

namespace PCLink.Tests.Input
{
    public class HidTransferPipelineTests
    {
        // ── Helpers ───────────────────────────────────────────────────────────

        private static TcpConnection CreateTestConnection(Stream stream)
        {
            var ctor = typeof(TcpConnection).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Stream) }, null)
                ?? throw new InvalidOperationException("Internal ctor not found.");
            return (TcpConnection)ctor.Invoke(new object[] { stream });
        }

        // ── Pipeline: Sender → MemoryStream → Receiver ────────────────────────

        [Fact]
        public async Task Pipeline_KeyboardReport_ReceivedWithCorrectType()
        {
            using var pipe = new MemoryStream();
            var sender = CreateTestConnection(pipe);

            // ─ 送信 ─────────────────────────────────────────────
            var transferService = new HidTransferService();
            using var sendCts = new CancellationTokenSource();
            await transferService.StartAsync(sender, sendCts.Token);

            var report = new KeyboardHidReport
            {
                Modifiers = 0x02,
                KeyCodes  = new byte[] { 0x04, 0x00, 0x00, 0x00, 0x00, 0x00 }
            };
            await transferService.SendReportAsync(HidReportType.Keyboard, report.ToBytes());

            // Channel の flush を待つ
            await Task.Delay(150);
            sendCts.Cancel();
            await transferService.StopAsync();

            // ─ 受信 ─────────────────────────────────────────────
            pipe.Position = 0;
            var receiver = CreateTestConnection(pipe);

            HidReportType? receivedType = null;
            byte[]         receivedData = null;

            var receiverService = new HidReceiverService();
            receiverService.OnHidReportReceived += (_, e) =>
            {
                receivedType = e.ReportType;
                receivedData = e.Data;
            };

            using var recvCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try { await receiverService.StartAsync(receiver, recvCts.Token); }
            catch (OperationCanceledException) { }

            // ─ 検証 ─────────────────────────────────────────────
            Assert.NotNull(receivedType);
            Assert.Equal(HidReportType.Keyboard, receivedType!.Value);

            var restored = KeyboardHidReport.FromBytes(receivedData!);
            Assert.Equal(0x02, restored.Modifiers);
            Assert.Equal(0x04, restored.KeyCodes[0]);
        }

        [Fact]
        public async Task Pipeline_MouseReport_ReceivedCorrectly()
        {
            using var pipe = new MemoryStream();
            var sender = CreateTestConnection(pipe);

            var transferService = new HidTransferService();
            using var sendCts = new CancellationTokenSource();
            await transferService.StartAsync(sender, sendCts.Token);

            var mouse = new MouseHidReport { Buttons = 0x01, DeltaX = 10, DeltaY = -5 };
            await transferService.SendReportAsync(HidReportType.Mouse, mouse.ToBytes());
            await Task.Delay(150);
            sendCts.Cancel();
            await transferService.StopAsync();

            pipe.Position = 0;
            var receiver = CreateTestConnection(pipe);

            MouseHidReport receivedMouse = null;
            var receiverService = new HidReceiverService();
            receiverService.OnHidReportReceived += (_, e) =>
            {
                if (e.ReportType == HidReportType.Mouse)
                    receivedMouse = MouseHidReport.FromBytes(e.Data);
            };

            using var recvCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try { await receiverService.StartAsync(receiver, recvCts.Token); }
            catch (OperationCanceledException) { }

            Assert.NotNull(receivedMouse);
            Assert.Equal(0x01, receivedMouse!.Buttons);
            Assert.Equal(10,   receivedMouse.DeltaX);
            Assert.Equal(-5,   receivedMouse.DeltaY);
        }

        [Fact]
        public async Task Pipeline_PenReport_ReceivedCorrectly()
        {
            using var pipe = new MemoryStream();
            var sender = CreateTestConnection(pipe);

            var transferService = new HidTransferService();
            using var sendCts = new CancellationTokenSource();
            await transferService.StartAsync(sender, sendCts.Token);

            var pen = new PenHidReport
            {
                InRange  = true, Touching = true,
                X = 1024, Y = 2048, Pressure = 512
            };
            await transferService.SendReportAsync(HidReportType.Pen, pen.ToBytes());
            await Task.Delay(150);
            sendCts.Cancel();
            await transferService.StopAsync();

            pipe.Position = 0;
            var receiver = CreateTestConnection(pipe);

            PenHidReport receivedPen = null;
            var receiverService = new HidReceiverService();
            receiverService.OnHidReportReceived += (_, e) =>
            {
                if (e.ReportType == HidReportType.Pen)
                    receivedPen = PenHidReport.FromBytes(e.Data);
            };

            using var recvCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try { await receiverService.StartAsync(receiver, recvCts.Token); }
            catch (OperationCanceledException) { }

            Assert.NotNull(receivedPen);
            Assert.True(receivedPen!.InRange);
            Assert.Equal(1024, receivedPen.X);
            Assert.Equal(512,  receivedPen.Pressure);
        }

        [Fact]
        public async Task Pipeline_MultipleReports_AllReceived()
        {
            using var pipe = new MemoryStream();
            var sender = CreateTestConnection(pipe);

            var transferService = new HidTransferService();
            using var sendCts = new CancellationTokenSource();
            await transferService.StartAsync(sender, sendCts.Token);

            await transferService.SendReportAsync(HidReportType.Keyboard,
                new KeyboardHidReport { Modifiers = 0x01 }.ToBytes());
            await transferService.SendReportAsync(HidReportType.Mouse,
                new MouseHidReport { DeltaX = 5, DeltaY = 5 }.ToBytes());
            await transferService.SendReportAsync(HidReportType.Pen,
                new PenHidReport { InRange = true }.ToBytes());

            await Task.Delay(200);
            sendCts.Cancel();
            await transferService.StopAsync();

            pipe.Position = 0;
            var receiver = CreateTestConnection(pipe);

            int count = 0;
            var receiverService = new HidReceiverService();
            receiverService.OnHidReportReceived += (_, __) => Interlocked.Increment(ref count);

            using var recvCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try { await receiverService.StartAsync(receiver, recvCts.Token); }
            catch (OperationCanceledException) { }

            Assert.Equal(3, count);
        }

        // ── HidTransferService unit tests ─────────────────────────────────────

        [Fact]
        public async Task TransferService_EnqueueWhileNotStarted_DoesNotThrow()
        {
            var service = new HidTransferService();
            // Should not throw even without Start
            service.EnqueueReport(HidReportType.Mouse, new byte[7]);
            await service.StopAsync();
        }

        [Fact]
        public async Task TransferService_StopBeforeStart_DoesNotThrow()
        {
            var service = new HidTransferService();
            await service.StopAsync();
        }

        // ── HidPacket timing ─────────────────────────────────────────────────

        [Fact]
        public async Task HidPacket_TimestampIsSet()
        {
            using var pipe = new MemoryStream();
            var sender = CreateTestConnection(pipe);

            var transferService = new HidTransferService();
            using var sendCts = new CancellationTokenSource();
            await transferService.StartAsync(sender, sendCts.Token);

            long before = DateTime.UtcNow.Ticks;
            await transferService.SendReportAsync(HidReportType.Keyboard,
                new KeyboardHidReport().ToBytes());
            await Task.Delay(150);
            long after = DateTime.UtcNow.Ticks;
            sendCts.Cancel();
            await transferService.StopAsync();

            pipe.Position = 0;
            var receiver = CreateTestConnection(pipe);

            long receivedTicks = 0;
            var recvService = new HidReceiverService();
            // Read raw from stream to check timestamp
            var (_, payload) = await receiver.ReceivePacketAsync();
            var pkt = HidPacket.FromBytes(payload);
            receivedTicks = pkt.TimestampUtcTicks;

            Assert.InRange(receivedTicks, before, after + TimeSpan.TicksPerSecond);
        }
    }
}
