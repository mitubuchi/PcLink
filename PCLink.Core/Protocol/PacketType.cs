namespace PCLink.Core.Protocol
{
    public enum PacketType : byte
    {
        Handshake     = 0x01,
        HandshakeAck  = 0x02,
        Heartbeat     = 0x10,
        HeartbeatAck  = 0x11,
        DisplayFrame  = 0x20,
        HidReport     = 0x30,
        StorageCommand = 0x40,
        Error         = 0xFF
    }
}
