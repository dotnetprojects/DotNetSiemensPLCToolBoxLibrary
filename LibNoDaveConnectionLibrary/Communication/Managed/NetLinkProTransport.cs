using System.IO;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    // NetLink Pro uses a two-byte length followed by a six-byte MPI prefix.
    internal sealed class NetLinkProTransport : TcpTransport
    {
        private const byte Local = 0x14;
        private byte station, remote;

        private void SendPacket(byte[] body) => Write(Join(Bytes(body.Length), body));

        private byte[] ReadPacket()
        {
            int length = Word(ReadExactly(2), 0);
            if (length == 0 || length > 1024) throw new InvalidDataException("Invalid NetLink Pro length");
            return ReadExactly(length);
        }

        private byte[] Prefix(byte command) => new byte[] { command, station, 0x80, 0x0c, remote, Local };

        protected override void Handshake(PLCConnectionConfiguration config)
        {
            byte speed = (byte)config.BusSpeed;
            byte timing = speed == 3 ? (byte)0x64 : speed == 4 ? (byte)0x96 : (byte)0x14;
            SendPacket(new byte[] { 1, 3, 2, 0x27, 0, 0x9f, 1, timing, 0, 0x90, 1, 12, 0, 0, 5,
                speed, (byte)config.LokalMpi, 15, 5, 1, 1, 3, 0x81 });
            ReadPacket();
            station = checked((byte)(0x80 | config.CpuMpi));
            var request = Join(new byte[] { 4, station, 0x80, 0x0d, 0, Local }, MpiParameters(config, true));
            SendPacket(request);
            var reply = ReadPacket();
            if (reply.Length != request.Length) throw new InvalidDataException("Invalid NetLink Pro confirmation");
            remote = reply[5];
            SendPacket(Join(Prefix(4), new byte[] { 5, 7 }));
            ReadPacket();
        }

        internal override void Send(byte[] packet) => SendPacket(Join(Prefix(0x14), packet));

        internal override S7Frame Receive(int limit)
        {
            var packet = ReadPacket();
            if (packet.Length < 6 || packet.Length > limit + 6)
                throw new InvalidDataException("Invalid NetLink Pro packet");
            return Decode(Slice(packet, 6, packet.Length - 6));
        }

        internal override void Disconnect()
        {
            SendPacket(Join(Prefix(4), new byte[] { 4, 0x82, 0x80, 12, 0x14, 0x14, 0x80 }));
            ReadPacket();
            SendPacket(new byte[] { 1, 4, 2 });
            ReadPacket();
        }
    }
}
