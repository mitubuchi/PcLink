using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace PCLink.Core.Protocol
{
    public class PairingManager
    {
        private readonly string _storageFilePath;

        public PairingManager()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PCLink",
                "paired_devices.json"))
        { }

        // For testing: allow custom path
        public PairingManager(string storageFilePath)
        {
            _storageFilePath = storageFilePath;
        }

        public string GenerateSharedSecret()
        {
            var rng = new Random(Guid.NewGuid().GetHashCode());
            return rng.Next(0, 1_000_000).ToString("D6");
        }

        public bool ValidatePairingToken(string token, string deviceId, string secret)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(deviceId) || string.IsNullOrEmpty(secret))
                return false;
            var expected = HandshakeMessage.ComputePairingToken(deviceId, secret);
            return string.Equals(token, expected, StringComparison.OrdinalIgnoreCase);
        }

        public void SavePairedDevice(string deviceId, string deviceName)
        {
            var devices = LoadDevices();
            // Upsert
            var existing = devices.FirstOrDefault(d => d.DeviceId == deviceId);
            if (existing != null)
                existing.DeviceName = deviceName;
            else
                devices.Add(new PairedDeviceInfo { DeviceId = deviceId, DeviceName = deviceName });

            PersistDevices(devices);
        }

        public bool IsPaired(string deviceId)
        {
            return LoadDevices().Any(d => d.DeviceId == deviceId);
        }

        public IEnumerable<PairedDeviceInfo> GetPairedDevices()
        {
            return LoadDevices();
        }

        public void RemovePairedDevice(string deviceId)
        {
            var devices = LoadDevices();
            devices.RemoveAll(d => d.DeviceId == deviceId);
            PersistDevices(devices);
        }

        private List<PairedDeviceInfo> LoadDevices()
        {
            if (!File.Exists(_storageFilePath))
                return new List<PairedDeviceInfo>();

            var json = File.ReadAllText(_storageFilePath);
            return JsonSerializer.Deserialize<List<PairedDeviceInfo>>(json)
                ?? new List<PairedDeviceInfo>();
        }

        private void PersistDevices(List<PairedDeviceInfo> devices)
        {
            var dir = Path.GetDirectoryName(_storageFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_storageFilePath, json);
        }
    }
}
