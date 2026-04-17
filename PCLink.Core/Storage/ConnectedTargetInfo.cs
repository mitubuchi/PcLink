namespace PCLink.Core.Storage
{
    public class ConnectedTargetInfo
    {
        public string Iqn { get; set; }
        public string TargetIp { get; set; }
        public string DriveLetter { get; set; }
        public long TotalBytes { get; set; }
        public long FreeBytes { get; set; }
    }
}
