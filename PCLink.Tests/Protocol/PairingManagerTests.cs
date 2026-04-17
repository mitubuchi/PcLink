using System;
using System.IO;
using System.Linq;
using PCLink.Core.Protocol;
using Xunit;

namespace PCLink.Tests.Protocol
{
    public class PairingManagerTests : IDisposable
    {
        private readonly string _tempFile;
        private readonly PairingManager _manager;

        public PairingManagerTests()
        {
            _tempFile = Path.Combine(Path.GetTempPath(), $"pclink_test_{Guid.NewGuid():N}.json");
            _manager = new PairingManager(_tempFile);
        }

        public void Dispose()
        {
            if (File.Exists(_tempFile))
                File.Delete(_tempFile);
        }

        [Fact]
        public void GenerateSharedSecret_Returns6DigitString()
        {
            var secret = _manager.GenerateSharedSecret();

            Assert.Equal(6, secret.Length);
            Assert.True(int.TryParse(secret, out _));
        }

        [Fact]
        public void ValidatePairingToken_ValidToken_ReturnsTrue()
        {
            var deviceId = Guid.NewGuid().ToString();
            var secret = "123456";
            var token = HandshakeMessage.ComputePairingToken(deviceId, secret);

            Assert.True(_manager.ValidatePairingToken(token, deviceId, secret));
        }

        [Fact]
        public void ValidatePairingToken_WrongSecret_ReturnsFalse()
        {
            var deviceId = Guid.NewGuid().ToString();
            var token = HandshakeMessage.ComputePairingToken(deviceId, "123456");

            Assert.False(_manager.ValidatePairingToken(token, deviceId, "654321"));
        }

        [Fact]
        public void ValidatePairingToken_EmptyValues_ReturnsFalse()
        {
            Assert.False(_manager.ValidatePairingToken(null, "id", "secret"));
            Assert.False(_manager.ValidatePairingToken("token", null, "secret"));
            Assert.False(_manager.ValidatePairingToken("token", "id", null));
        }

        [Fact]
        public void SavePairedDevice_IsPaired_ReturnsTrue()
        {
            var id = Guid.NewGuid().ToString();
            _manager.SavePairedDevice(id, "TestDevice");

            Assert.True(_manager.IsPaired(id));
        }

        [Fact]
        public void IsPaired_UnknownDevice_ReturnsFalse()
        {
            Assert.False(_manager.IsPaired(Guid.NewGuid().ToString()));
        }

        [Fact]
        public void GetPairedDevices_ReturnsAllSaved()
        {
            var id1 = Guid.NewGuid().ToString();
            var id2 = Guid.NewGuid().ToString();
            _manager.SavePairedDevice(id1, "Device1");
            _manager.SavePairedDevice(id2, "Device2");

            var devices = _manager.GetPairedDevices().ToList();
            Assert.Equal(2, devices.Count);
            Assert.Contains(devices, d => d.DeviceId == id1 && d.DeviceName == "Device1");
            Assert.Contains(devices, d => d.DeviceId == id2 && d.DeviceName == "Device2");
        }

        [Fact]
        public void RemovePairedDevice_RemovesFromList()
        {
            var id = Guid.NewGuid().ToString();
            _manager.SavePairedDevice(id, "ToRemove");
            Assert.True(_manager.IsPaired(id));

            _manager.RemovePairedDevice(id);
            Assert.False(_manager.IsPaired(id));
        }

        [Fact]
        public void SavePairedDevice_Upsert_UpdatesName()
        {
            var id = Guid.NewGuid().ToString();
            _manager.SavePairedDevice(id, "OldName");
            _manager.SavePairedDevice(id, "NewName");

            var devices = _manager.GetPairedDevices().ToList();
            Assert.Single(devices);
            Assert.Equal("NewName", devices[0].DeviceName);
        }

        [Fact]
        public void HandshakeMessage_ComputePairingToken_IsDeterministic()
        {
            var deviceId = "test-device-id";
            var secret = "999999";

            var t1 = HandshakeMessage.ComputePairingToken(deviceId, secret);
            var t2 = HandshakeMessage.ComputePairingToken(deviceId, secret);

            Assert.Equal(t1, t2);
            Assert.Equal(64, t1.Length); // SHA256 hex = 64 chars
        }
    }
}
