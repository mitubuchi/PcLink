namespace PCLink.Core.Storage
{
    public class iScsiTargetInfo
    {
        public string Iqn { get; set; }
        public string DrivePath { get; set; }
        public bool IsActive { get; set; }
        public string InitiatorIqn { get; set; }
    }
}
