using System.IO;
using System.Text.Json;

namespace PCLink.Core.Config
{
    public class ConnectionProfile
    {
        public string ProfileName { get; set; } = "Default";
        public string HostIpAddress { get; set; } = "192.168.137.1";
        public string DeviceIpAddress { get; set; } = "192.168.137.2";
        public int ControlPort { get; set; } = 7100;
        public int DisplayPort { get; set; } = 7101;
        public int HidPort { get; set; } = 7102;
        public int StoragePort { get; set; } = 3260;
        public int HeartbeatPort { get; set; } = 7199;
        public int HeartbeatIntervalMs { get; set; } = 2000;
        public int ConnectionTimeoutMs { get; set; } = 5000;
        public bool UseEncryption { get; set; } = true;

        public static ConnectionProfile CreateDefault() => new ConnectionProfile();

        public void SaveToFile(string path)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(path, json);
        }

        public static ConnectionProfile LoadFromFile(string path)
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<ConnectionProfile>(json)
                ?? throw new InvalidDataException("Failed to deserialize ConnectionProfile.");
        }
    }
}
