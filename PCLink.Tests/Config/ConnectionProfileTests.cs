using System.IO;
using PCLink.Core.Config;
using Xunit;

namespace PCLink.Tests.Config
{
    public class ConnectionProfileTests
    {
        [Fact]
        public void CreateDefault_ReturnsProfileWithExpectedDefaults()
        {
            var profile = ConnectionProfile.CreateDefault();

            Assert.Equal("Default", profile.ProfileName);
            Assert.Equal("192.168.137.1", profile.HostIpAddress);
            Assert.Equal("192.168.137.2", profile.DeviceIpAddress);
            Assert.Equal(7100, profile.ControlPort);
            Assert.Equal(7101, profile.DisplayPort);
            Assert.Equal(7102, profile.HidPort);
            Assert.Equal(3260, profile.StoragePort);
            Assert.Equal(7199, profile.HeartbeatPort);
            Assert.Equal(2000, profile.HeartbeatIntervalMs);
            Assert.Equal(5000, profile.ConnectionTimeoutMs);
            Assert.True(profile.UseEncryption);
        }

        [Fact]
        public void SaveToFile_LoadFromFile_RoundTrip()
        {
            var path = Path.GetTempFileName();
            try
            {
                var original = new ConnectionProfile
                {
                    ProfileName = "TestProfile",
                    HostIpAddress = "10.0.0.1",
                    DeviceIpAddress = "10.0.0.2",
                    ControlPort = 8100,
                    DisplayPort = 8101,
                    HidPort = 8102,
                    StoragePort = 3260,
                    HeartbeatPort = 8199,
                    HeartbeatIntervalMs = 3000,
                    ConnectionTimeoutMs = 10000,
                    UseEncryption = false
                };

                original.SaveToFile(path);
                var loaded = ConnectionProfile.LoadFromFile(path);

                Assert.Equal(original.ProfileName, loaded.ProfileName);
                Assert.Equal(original.HostIpAddress, loaded.HostIpAddress);
                Assert.Equal(original.DeviceIpAddress, loaded.DeviceIpAddress);
                Assert.Equal(original.ControlPort, loaded.ControlPort);
                Assert.Equal(original.DisplayPort, loaded.DisplayPort);
                Assert.Equal(original.HidPort, loaded.HidPort);
                Assert.Equal(original.StoragePort, loaded.StoragePort);
                Assert.Equal(original.HeartbeatPort, loaded.HeartbeatPort);
                Assert.Equal(original.HeartbeatIntervalMs, loaded.HeartbeatIntervalMs);
                Assert.Equal(original.ConnectionTimeoutMs, loaded.ConnectionTimeoutMs);
                Assert.Equal(original.UseEncryption, loaded.UseEncryption);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void SaveToFile_ProducesValidJson()
        {
            var path = Path.GetTempFileName();
            try
            {
                ConnectionProfile.CreateDefault().SaveToFile(path);
                var json = File.ReadAllText(path);

                Assert.Contains("\"ProfileName\"", json);
                Assert.Contains("\"HostIpAddress\"", json);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
