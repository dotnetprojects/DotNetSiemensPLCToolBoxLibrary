using System;
using System.IO;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed class NetLinkLiteTransport : TcpTransport
    {
        private readonly bool ppi;
        private byte station, local, remote, message;
        private byte packet = 4;
        private bool sent;

        internal NetLinkLiteTransport(bool ppi) => this.ppi = ppi;

        // The gateway's one-byte length includes the MPI/PPI header.
        internal override int MaxRequest => ppi ? 250 : 248;

        private byte[] ReadPacket()
        {
            var header = ReadExactly(8);
            return Join(header, ReadExactly(header[2]));
        }

        private void SendPacket(byte number, byte[] body, byte flags = 0x82) =>
            Write(Join(new byte[] { 7, 255, checked((byte)body.Length), number, 0, 0, flags, 0 }, body));

        private byte NextMessage()
        {
            byte current = message++;
            if (message == 0) message = 1;
            return current;
        }

        internal void Reset()
        {
            Write(new byte[] { 0, 255, 1, 0, 0, 0, 1, 0, 1 });
            ReadPacket();
        }

        internal void Release(byte src, byte dst, byte mpi)
        {
            SendPacket(8, new byte[] { src, dst, mpi, 0, 1, 0x80 });
            ReadPacket();
        }

        internal override void Disconnect()
        {
            if (!ppi) Release(local, remote, station);
        }

        private byte Confirm(byte command)
        {
            // Network and MPI acknowledgements can precede the confirmation.
            for (int i = 0; i < 5; i++)
            {
                var response = ReadPacket();
                if (response.Length >= 17 && response[6] == 0xc2 && response[7] == 2 &&
                    response[8] == local && response[15] == command) return response[9];
            }
            throw new InvalidDataException("Missing NetLink Lite confirmation");
        }

        protected override void Handshake(PLCConnectionConfiguration config)
        {
            station = checked((byte)config.CpuMpi);
            if (ppi) return;
            for (local = 20; local < 30; local++)
            {
                SendPacket(1, new byte[] { local, 255, 0xf0, 0xf0, 0xf0, 0xf0 }, 0x97);
                var reply = ReadPacket();
                if (reply.Length != 10 || reply[4] != 0x97) throw new InvalidDataException("Invalid IBH session reply");
                if (reply[9] == 0) break;
            }
            if (local == 30) throw new IOException("No free IBH session");
            var mpi = MpiParameters(config, false);
            SendPacket((byte)(mpi.Length == 25 ? 6 : 2), Join(new byte[] { local, 0, station, 1, (byte)mpi.Length }, mpi));
            remote = Confirm(0xd0);
            SendPacket(3, new byte[] { local, remote, station, 0, 2, 5, 1 });
            remote = Confirm(5);
        }

        internal override void Send(byte[] s7)
        {
            if (ppi)
                SendPacket(2, Join(new byte[] { 255, 255, station, 0, (byte)s7.Length }, s7));
            else
                SendPacket(packet++, Join(new byte[] { local, remote, station, 0, (byte)(s7.Length + 2), 0xf1, NextMessage() }, s7));
            sent = true;
        }

        private void PollPpi() => SendPacket(NextMessage(), new byte[] { 255, 255, station, 0, 0 });

        internal override S7Frame Receive(int limit)
        {
            using var parts = new MemoryStream();
            if (ppi && !sent) PollPpi();
            sent = false;
            for (int skipped = 0; skipped < 7; skipped++)
            {
                var b = ReadPacket();
                if (ppi)
                {
                    if (b[4] != 0x82) continue;
                    if (b.Length <= 13) PollPpi();
                    else if (b.Length >= 15 && b[14] == 0x32 && b.Length <= limit + 14)
                        return Decode(Slice(b, 14, b.Length - 14));
                    continue;
                }

                if (b.Length >= 17 && b[6] == 0xc2 && b[7] == 2 && b[8] == local && b[9] == remote &&
                    (b[15] == 0xf0 || b[15] == 0xf1))
                {
                    if (b.Length == 17 || parts.Length + b.Length - 17 > limit)
                        throw new InvalidDataException("Invalid MPI fragment");
                    parts.Write(b, 17, b.Length - 17);
                    if (b[15] == 0xf1)
                    {
                        SendPacket(5, new byte[] { local, remote, station, 0, 3, 0xb0, 1, b[16] });
                        return Decode(parts.ToArray());
                    }
                    SendPacket(11, new byte[] { local, remote, station, b[11], 2, 5, 1 });
                    skipped = -1;
                }
                else if (b[4] == 0x82 && b[3] != 0 && b.Length >= 13)
                {
                    var ack = Slice(b, 0, 13);
                    ack[2] = 5;
                    ack[11] = 1;
                    ack[12] = 9;
                    Write(ack);
                }
            }
            throw new InvalidDataException("Missing NetLink Lite response");
        }
    }
}
