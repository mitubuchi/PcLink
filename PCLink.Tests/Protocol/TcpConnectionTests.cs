using System;
using System.IO;
using System.Threading.Tasks;
using PCLink.Core.Protocol;
using Xunit;

namespace PCLink.Tests.Protocol
{
    public class TcpConnectionTests
    {
        // Helper: create a paired MemoryStream that acts as a loopback
        // Writer writes to 'writeStream'; reader reads from 'readStream'.
        private static (Stream writerSide, Stream readerSide) CreateLoopbackPair()
        {
            // We use a single MemoryStream: write then rewind to read.
            // For a true loopback we simulate via a pipe-style byte array.
            var pipe = new MemoryStream();
            return (pipe, pipe);
        }

        [Fact]
        public async Task SendAndReceivePacket_RoundTrip_NoPayload()
        {
            // Arrange: write into a MemoryStream, then rewind and read back
            using var ms = new MemoryStream();

            // Use internal ctor to inject the stream
            var conn = CreateTestConnection(ms);

            var header = PacketHeader.Create(PacketType.Heartbeat, 0, 1);
            await conn.SendPacketAsync(header, null);

            // Rewind for reading
            ms.Position = 0;

            var (received, payload) = await conn.ReceivePacketAsync();

            Assert.Equal(PacketHeader.MagicValue, received.Magic);
            Assert.Equal(PacketType.Heartbeat, received.Type);
            Assert.Equal(1u, received.Version);
            Assert.Equal(1u, received.SequenceNumber);
            Assert.Equal(0u, received.PayloadLength);
            Assert.Empty(payload);
        }

        [Fact]
        public async Task SendAndReceivePacket_RoundTrip_WithPayload()
        {
            using var ms = new MemoryStream();
            var conn = CreateTestConnection(ms);

            var payload = new byte[] { 0x01, 0x02, 0x03, 0x04 };
            var header = PacketHeader.Create(PacketType.HidReport, (uint)payload.Length, 42);

            await conn.SendPacketAsync(header, payload);
            ms.Position = 0;

            var (received, receivedPayload) = await conn.ReceivePacketAsync();

            Assert.Equal(PacketType.HidReport, received.Type);
            Assert.Equal(42u, received.SequenceNumber);
            Assert.Equal((uint)payload.Length, received.PayloadLength);
            Assert.Equal(payload, receivedPayload);
        }

        [Fact]
        public async Task ReceivePacket_InvalidMagic_ThrowsInvalidDataException()
        {
            using var ms = new MemoryStream();

            // Write garbage header (wrong magic)
            var writer = new BinaryWriter(ms);
            writer.Write(0xDEADBEEFu); // wrong magic
            writer.Write((byte)1);     // version
            writer.Write((byte)0x10);  // type
            writer.Write(0u);          // payload length
            writer.Write(0u);          // seq
            writer.Write(0L);          // ticks
            ms.Position = 0;

            var conn = CreateTestConnection(ms);
            await Assert.ThrowsAsync<InvalidDataException>(() => conn.ReceivePacketAsync());
        }

        [Fact]
        public void IsConnected_WithStream_ReturnsTrue()
        {
            using var ms = new MemoryStream();
            var conn = CreateTestConnection(ms);
            // Stream was injected so it's considered connected
            Assert.True(conn.IsConnected);
        }

        [Fact]
        public async Task DisconnectAsync_SetsIsConnectedFalse()
        {
            using var ms = new MemoryStream();
            var conn = CreateTestConnection(ms);
            await conn.DisconnectAsync();
            Assert.False(conn.IsConnected);
        }

        // Reflection-based factory to call the internal constructor
        private static TcpConnection CreateTestConnection(Stream stream)
        {
            var ctor = typeof(TcpConnection)
                .GetConstructor(
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Stream) },
                    null)
                ?? throw new InvalidOperationException("Internal ctor not found.");

            return (TcpConnection)ctor.Invoke(new object[] { stream });
        }
    }

}
