namespace PCLink.Core.Config
{
    public class NetworkInterfaceInfo
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string IpAddress { get; set; }
        public string MacAddress { get; set; }
        public bool IsConnected { get; set; }
    }
}
