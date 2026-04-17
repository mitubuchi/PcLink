using System.Linq;
using System.Threading.Tasks;
using Moq;
using PCLink.Core.Storage;
using Xunit;

namespace PCLink.Tests.Storage
{
    public class iScsiInitiatorManagerTests
    {
        private const string SampleIqn = "iqn.2026-04.com.pclink:myshare";
        private const string SampleIp  = "192.168.137.1";

        private static iScsiInitiatorManager CreateManager(Mock<IProcessRunner> mock)
            => new iScsiInitiatorManager(mock.Object);

        // ── ConnectAsync ───────────────────────────────────────────────────────

        [Fact]
        public async Task ConnectAsync_SuccessfulLogin_ReturnsTrue()
        {
            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(),
                    It.Is<string>(a => a.StartsWith("QAddTargetPortal")), default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = "The operation completed." });

            mock.Setup(r => r.RunAsync(It.IsAny<string>(),
                    It.Is<string>(a => a.StartsWith("LoginTarget")), default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = "session established." });

            var mgr = CreateManager(mock);
            Assert.True(await mgr.ConnectAsync(SampleIp, SampleIqn));
        }

        [Fact]
        public async Task ConnectAsync_PortalAlreadyExists_StillLogsIn()
        {
            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(),
                    It.Is<string>(a => a.StartsWith("QAddTargetPortal")), default))
                .ReturnsAsync(new ProcessResult { ExitCode = 1, StandardOutput = "already exists" });

            mock.Setup(r => r.RunAsync(It.IsAny<string>(),
                    It.Is<string>(a => a.StartsWith("LoginTarget")), default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = "session established." });

            var mgr = CreateManager(mock);
            Assert.True(await mgr.ConnectAsync(SampleIp, SampleIqn));
        }

        [Fact]
        public async Task ConnectAsync_PortalFails_ReturnsFalse()
        {
            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(),
                    It.Is<string>(a => a.StartsWith("QAddTargetPortal")), default))
                .ReturnsAsync(new ProcessResult { ExitCode = 1, StandardOutput = "Error connecting." });

            var mgr = CreateManager(mock);
            Assert.False(await mgr.ConnectAsync(SampleIp, SampleIqn));
        }

        // ── DisconnectAsync ───────────────────────────────────────────────────

        [Fact]
        public async Task DisconnectAsync_CallsLogoutWithSessionId()
        {
            const string sessionId = "ffff808012345678-400000000001";
            var sessionOutput = BuildSessionListOutput(SampleIqn, SampleIp, sessionId);

            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(), "SessionList", default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = sessionOutput });

            mock.Setup(r => r.RunAsync(It.IsAny<string>(),
                    It.Is<string>(a => a.StartsWith("LogoutTarget")), default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = "Logout successful." });

            var mgr = CreateManager(mock);
            await mgr.DisconnectAsync(SampleIqn);

            mock.Verify(r => r.RunAsync(It.IsAny<string>(),
                It.Is<string>(a => a.Contains(sessionId)), default), Times.Once);
        }

        [Fact]
        public async Task DisconnectAsync_SessionNotFound_DoesNotCallLogout()
        {
            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(), "SessionList", default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = "No sessions." });

            var mgr = CreateManager(mock);
            await mgr.DisconnectAsync("iqn.unknown");

            mock.Verify(r => r.RunAsync(It.IsAny<string>(),
                It.Is<string>(a => a.StartsWith("LogoutTarget")), default), Times.Never);
        }

        // ── GetConnectedTargetsAsync ───────────────────────────────────────────

        [Fact]
        public async Task GetConnectedTargetsAsync_ParsesSessionList()
        {
            var sessionOutput = BuildSessionListOutput(SampleIqn, SampleIp, "sess-001");

            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(), "SessionList", default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = sessionOutput });

            var mgr = CreateManager(mock);
            var targets = (await mgr.GetConnectedTargetsAsync()).ToList();

            Assert.Single(targets);
            Assert.Equal(SampleIqn, targets[0].Iqn);
            Assert.Equal(SampleIp,  targets[0].TargetIp);
        }

        [Fact]
        public async Task GetConnectedTargetsAsync_EmptyOutput_ReturnsEmpty()
        {
            var mock = new Mock<IProcessRunner>();
            mock.Setup(r => r.RunAsync(It.IsAny<string>(), "SessionList", default))
                .ReturnsAsync(new ProcessResult { ExitCode = 0, StandardOutput = "No sessions available." });

            var mgr = CreateManager(mock);
            var targets = await mgr.GetConnectedTargetsAsync();
            Assert.Empty(targets);
        }

        // ── ParseSessionId (internal) ──────────────────────────────────────────

        [Fact]
        public void ParseSessionId_ValidOutput_ReturnsId()
        {
            const string id = "ffff808099887766-400000000001";
            var output = BuildSessionListOutput(SampleIqn, SampleIp, id);
            var parsed = iScsiInitiatorManager.ParseSessionId(output, SampleIqn);
            Assert.Equal(id, parsed);
        }

        [Fact]
        public void ParseSessionId_WrongIqn_ReturnsNull()
        {
            var output = BuildSessionListOutput(SampleIqn, SampleIp, "sess-001");
            var parsed = iScsiInitiatorManager.ParseSessionId(output, "iqn.different");
            Assert.Null(parsed);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static string BuildSessionListOutput(string iqn, string ip, string sessionId)
        {
            return $@"Microsoft iSCSI Initiator Version 6.1
Sessions:
Session Id                : {sessionId}
Initiator Name            : iqn.1991-05.com.microsoft:testhost
Target Name               : {iqn}
Target Address            : {ip}, 3260
Device Path               : \Device\Harddisk2\DR2
Number of Sessions : 1
The operation completed successfully.
";
        }
    }
}
