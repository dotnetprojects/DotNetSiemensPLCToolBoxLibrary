using System;
using System.IO;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    // RFC 1006 TPKT and COTP class 0. A TCP read can end anywhere in a TPDU.
    internal sealed class IsoTransport : TcpTransport
    {
        private int segmentSize = 1024;

        internal static byte[] ConnectionRequest(PLCConnectionConfiguration config)
        {
            byte[] local = { 1, 0 };
            byte[] remote = { (byte)config.PLCConnectionType, checked((byte)(config.CpuRack * 32 + config.CpuSlot)) };
            if (config.ConnectionType == LibNodaveConnectionTypes.ISO_over_TCP_CP_243)
                local = remote = Text("MW");
            else if (config.Routing)
            {
                var destination = Destination(config);
                local = Join(new byte[] { 1, 0, 0, 2 }, new byte[22], remote);
                remote = Join(new byte[] { 1, 6, (byte)destination.Length, 2 }, Bytes(config.RoutingSubnet1),
                    new byte[2], Bytes(config.RoutingSubnet2), destination, new byte[16 - destination.Length],
                    new[] { (byte)config.RoutingPLCConnectionType,
                        checked((byte)(32 * config.RoutingDestinationRack + config.RoutingDestinationSlot)) });
            }
            return Join(new byte[] { (byte)(13 + local.Length + remote.Length), 0xe0, 0, 0, 0, 1, 0, 0xc1,
                (byte)local.Length }, local, new byte[] { 0xc2, (byte)remote.Length }, remote, new byte[] { 0xc0, 1, 10 });
        }

        protected override void Handshake(PLCConnectionConfiguration config)
        {
            SendPacket(ConnectionRequest(config));
            var confirm = ReadPacket();
            if (confirm.Length < 7 || confirm[0] != confirm.Length - 1 || confirm[1] != 0xd0)
                throw new InvalidDataException("Expected COTP connection confirmation");
            for (int i = 7; i < confirm.Length;)
            {
                if (i + 2 > confirm.Length || i + 2 + confirm[i + 1] > confirm.Length)
                    throw new InvalidDataException("Truncated COTP option");
                if (confirm[i] == 0xc0)
                {
                    if (confirm[i + 1] != 1 || confirm[i + 2] < 7 || confirm[i + 2] > 16)
                        throw new InvalidDataException("Invalid TPDU size");
                    segmentSize = Math.Min(segmentSize, 1 << confirm[i + 2]);
                }
                i += 2 + confirm[i + 1];
            }
        }

        private void SendPacket(byte[] body)
        {
            var packet = Join(new byte[] { 3, 0 }, Bytes(body.Length + 4), body);
            Write(packet);
        }

        private byte[] ReadPacket()
        {
            var header = ReadExactly(4);
            int length = Word(header, 2);
            if (header[0] != 3 || header[1] != 0 || length < 7 || length > 1031)
                throw new InvalidDataException("Invalid TPKT header");
            return ReadExactly(length - 4);
        }

        internal override void Send(byte[] packet)
        {
            for (int pos = 0; pos < packet.Length; pos += segmentSize)
            {
                int count = Math.Min(segmentSize, packet.Length - pos);
                byte last = (byte)(pos + count == packet.Length ? 0x80 : 0);
                SendPacket(Join(new byte[] { 2, 0xf0, last }, Slice(packet, pos, count)));
            }
        }

        internal override S7Frame Receive(int limit)
        {
            using var message = new MemoryStream();
            bool skippedEmpty = false;
            while (true)
            {
                var part = ReadPacket();
                if (part[0] != 2 || part[1] != 0xf0 || message.Length + part.Length - 3 > limit)
                    throw new InvalidDataException("Invalid COTP data segment");
                if (part.Length == 3)
                {
                    if (skippedEmpty) throw new InvalidDataException("Repeated empty COTP segment");
                    skippedEmpty = true;
                    continue;
                }
                message.Write(part, 3, part.Length - 3);
                if ((part[2] & 0x80) != 0) return Decode(message.ToArray());
            }
        }

    }
}
