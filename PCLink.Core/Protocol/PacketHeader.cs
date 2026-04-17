using System;
using System.IO;
using System.Runtime.InteropServices;

namespace PCLink.Core.Protocol
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct PacketHeader
    {
        public const uint MagicValue = 0x50434C4B; // "PCLK"
        public const int Size = 22; // 4+1+1+4+4+8

        public uint Magic;
        public byte Version;
        public PacketType Type;
        public uint PayloadLength;
        public uint SequenceNumber;
        public long TimestampUtcTicks;

        public static PacketHeader Create(PacketType type, uint payloadLength, uint sequenceNumber)
        {
            return new PacketHeader
            {
                Magic = MagicValue,
                Version = 1,
                Type = type,
                PayloadLength = payloadLength,
                SequenceNumber = sequenceNumber,
                TimestampUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(Magic);
            writer.Write(Version);
            writer.Write((byte)Type);
            writer.Write(PayloadLength);
            writer.Write(SequenceNumber);
            writer.Write(TimestampUtcTicks);
        }

        public static PacketHeader ReadFrom(BinaryReader reader)
        {
            var header = new PacketHeader
            {
                Magic = reader.ReadUInt32(),
                Version = reader.ReadByte(),
                Type = (PacketType)reader.ReadByte(),
                PayloadLength = reader.ReadUInt32(),
                SequenceNumber = reader.ReadUInt32(),
                TimestampUtcTicks = reader.ReadInt64()
            };

            if (header.Magic != MagicValue)
                throw new InvalidDataException(
                    $"Invalid packet magic: 0x{header.Magic:X8}. Expected 0x{MagicValue:X8}.");

            return header;
        }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream(Size))
            using (var writer = new BinaryWriter(ms))
            {
                WriteTo(writer);
                return ms.ToArray();
            }
        }

        public static PacketHeader FromBytes(byte[] bytes)
        {
            using (var ms = new MemoryStream(bytes))
            using (var reader = new BinaryReader(ms))
            {
                return ReadFrom(reader);
            }
        }
    }
}
