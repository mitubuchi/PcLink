using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace PCLink.Core.Protocol
{
    public class HandshakeMessage
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string AppVersion { get; set; }
        public DeviceRole Role { get; set; }
        public string[] SupportedFeatures { get; set; }
        public string PairingToken { get; set; }

        public static HandshakeMessage Create(DeviceRole role, string deviceId, string sharedSecret)
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
            return new HandshakeMessage
            {
                DeviceId = deviceId,
                DeviceName = Environment.MachineName,
                AppVersion = version,
                Role = role,
                SupportedFeatures = new[]
                {
                    "Display", "HidKeyboard", "HidPen", "HidTouch", "Storage"
                },
                PairingToken = ComputePairingToken(deviceId, sharedSecret)
            };
        }

        public static string ComputePairingToken(string deviceId, string sharedSecret)
        {
            var input = deviceId + sharedSecret;
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
