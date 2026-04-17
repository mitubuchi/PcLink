using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PCLink.Core.Config
{
    public static class NetworkInterfaceDetector
    {
        public static IEnumerable<NetworkInterfaceInfo> DetectRndisInterfaces()
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet)
                    continue;

                var desc = nic.Description ?? string.Empty;
                if (!desc.Contains("RNDIS") && !desc.Contains("USB"))
                    continue;

                var ipProps = nic.GetIPProperties();
                string ipAddress = string.Empty;
                foreach (var addr in ipProps.UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        ipAddress = addr.Address.ToString();
                        break;
                    }
                }

                var physBytes = nic.GetPhysicalAddress().GetAddressBytes();
                var mac = string.Join(":", System.Array.ConvertAll(physBytes, b => b.ToString("X2")));

                yield return new NetworkInterfaceInfo
                {
                    Name = nic.Name,
                    Description = nic.Description,
                    IpAddress = ipAddress,
                    MacAddress = mac,
                    IsConnected = nic.OperationalStatus == OperationalStatus.Up
                };
            }
        }

        public static bool IsConnected()
        {
            foreach (var _ in DetectRndisInterfaces())
                return true;
            return false;
        }
    }
}
