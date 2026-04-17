using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using PCLink.Core.Storage;
using Xunit;

namespace PCLink.Tests.Storage
{
    public class iScsiTargetManagerTests : IDisposable
    {
        private readonly string _tempFile;
        private readonly Mock<IWmiService> _wmiMock;
        private readonly iScsiTargetManager _manager;

        public iScsiTargetManagerTests()
        {
            _tempFile = Path.Combine(Path.GetTempPath(), $"iscsi_test_{Guid.NewGuid():N}.json");
            _wmiMock  = new Mock<IWmiService>();
            _manager  = new iScsiTargetManager(_wmiMock.Object, _tempFile);
        }

        public void Dispose()
        {
            if (File.Exists(_tempFile)) File.Delete(_tempFile);
        }

        // ── IsTargetServiceAvailableAsync ──────────────────────────────────────

        [Fact]
        public async Task IsTargetServiceAvailableAsync_WinTargetRunning_ReturnsTrue()
        {
            _wmiMock.Setup(w => w.CheckServiceExistsAsync("WinTarget")).ReturnsAsync(true);
            _wmiMock.Setup(w => w.CheckServiceExistsAsync("MSiSCSITarget")).ReturnsAsync(false);

            Assert.True(await _manager.IsTargetServiceAvailableAsync());
        }

        [Fact]
        public async Task IsTargetServiceAvailableAsync_MsTargetRunning_ReturnsTrue()
        {
            _wmiMock.Setup(w => w.CheckServiceExistsAsync("WinTarget")).ReturnsAsync(false);
            _wmiMock.Setup(w => w.CheckServiceExistsAsync("MSiSCSITarget")).ReturnsAsync(true);

            Assert.True(await _manager.IsTargetServiceAvailableAsync());
        }

        [Fact]
        public async Task IsTargetServiceAvailableAsync_NoService_ReturnsFalse()
        {
            _wmiMock.Setup(w => w.CheckServiceExistsAsync(It.IsAny<string>())).ReturnsAsync(false);

            Assert.False(await _manager.IsTargetServiceAvailableAsync());
        }

        // ── CreateTargetAsync ──────────────────────────────────────────────────

        [Fact]
        public async Task CreateTargetAsync_ReturnsCorrectIqn()
        {
            _wmiMock.Setup(w => w.InvokeMethodAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns(Task.CompletedTask);

            var iqn = await _manager.CreateTargetAsync("testshare", @"D:\Share");

            Assert.Equal("iqn.2026-04.com.pclink:testshare", iqn);
        }

        [Fact]
        public async Task CreateTargetAsync_PersistsToRegistry()
        {
            _wmiMock.Setup(w => w.InvokeMethodAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns(Task.CompletedTask);

            await _manager.CreateTargetAsync("myshare", @"E:\Data");
            var targets = (await _manager.GetActiveTargetsAsync()).ToList();

            Assert.Single(targets);
            Assert.Equal("iqn.2026-04.com.pclink:myshare", targets[0].Iqn);
            Assert.Equal(@"E:\Data", targets[0].DrivePath);
        }

        [Fact]
        public async Task CreateTargetAsync_WmiUnavailable_StillSavesToRegistry()
        {
            _wmiMock.Setup(w => w.InvokeMethodAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .ThrowsAsync(new InvalidOperationException("WMI not available"));

            _wmiMock.Setup(w => w.QueryAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(Enumerable.Empty<IReadOnlyDictionary<string, object>>());

            var iqn = await _manager.CreateTargetAsync("fallback", @"F:\");
            Assert.Equal("iqn.2026-04.com.pclink:fallback", iqn);

            var targets = (await _manager.GetActiveTargetsAsync()).ToList();
            Assert.Single(targets);
        }

        [Fact]
        public async Task CreateTargetAsync_EmptyName_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _manager.CreateTargetAsync("", @"D:\"));
        }

        // ── RemoveTargetAsync ──────────────────────────────────────────────────

        [Fact]
        public async Task RemoveTargetAsync_RemovesFromRegistry()
        {
            _wmiMock.Setup(w => w.InvokeMethodAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns(Task.CompletedTask);
            _wmiMock.Setup(w => w.QueryAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(Enumerable.Empty<IReadOnlyDictionary<string, object>>());

            var iqn = await _manager.CreateTargetAsync("todelete", @"G:\");
            await _manager.RemoveTargetAsync(iqn);

            var targets = await _manager.GetActiveTargetsAsync();
            Assert.Empty(targets);
        }

        // ── SetAllowedInitiatorAsync ───────────────────────────────────────────

        [Fact]
        public async Task SetAllowedInitiatorAsync_UpdatesRegistry()
        {
            _wmiMock.Setup(w => w.InvokeMethodAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns(Task.CompletedTask);
            _wmiMock.Setup(w => w.QueryAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(Enumerable.Empty<IReadOnlyDictionary<string, object>>());

            var iqn = await _manager.CreateTargetAsync("secured", @"H:\");
            var initiatorIqn = "iqn.1991-05.com.microsoft:hostname";

            await _manager.SetAllowedInitiatorAsync(iqn, initiatorIqn);

            var targets = (await _manager.GetActiveTargetsAsync()).ToList();
            Assert.Equal(initiatorIqn, targets[0].InitiatorIqn);
        }

        [Fact]
        public async Task SetAllowedInitiatorAsync_EmptyIqn_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _manager.SetAllowedInitiatorAsync("", "iqn.initiator"));
        }
    }
}
