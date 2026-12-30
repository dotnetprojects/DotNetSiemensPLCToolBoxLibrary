using System;
using System.IO;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    // Adapter variant 3 has its own sequence and frame checksum, independent of S7 references.
    internal sealed class MpiStep7Transport : SerialTransport
    {
        private byte sequence, message;
        private byte[] prefix;

        private static ushort Checksum(byte[] frame)
        {
            int seed = 0xcf87, crc = 0x7e;
            for (int n = 1; n < frame.Length; n++)
            {
                for (int bit = 0; bit < 8; bit++)
                    seed = ((seed << 1) ^ ((seed & 0x8000) == 0 ? 0 : 0x10811)) & 0xffff;
                crc ^= seed;
            }
            foreach (byte value in frame)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0 : 0x8408);
            }
            return (ushort)crc;
        }

        internal static byte[] EncodeBlock(byte sequence, byte[] body)
        {
            byte length = checked((byte)body.Length);
            var frame = Join(new byte[] { 0x7e, sequence, length, (byte)~length }, body);
            ushort crc = Checksum(frame);
            return Join(frame, new byte[] { (byte)crc, (byte)(crc >> 8), 0x7e });
        }

        private void SendBlock(byte[] body)
        {
            sequence = (byte)(sequence + 0x11 >= 0x88 ? 0 : sequence + 0x11);
            Write(EncodeBlock(sequence, body));
        }

        private byte[] ReadBlock(out byte number)
        {
            for (int i = 0; i < 5; i++)
            {
                var header = ReadExactly(4);
                if (header[0] != 0x7e) throw new InvalidDataException("Invalid MPI3 header");
                if (header[2] + header[3] != 255)
                {
                    if (ReadByte() == 0x7e) continue; // Short adapter status frame.
                    throw new InvalidDataException("Invalid MPI3 length");
                }
                var body = ReadExactly(header[2]);
                int crc = ReadByte() | (ReadByte() << 8);
                if (ReadByte() != 0x7e || crc != Checksum(Join(header, body)))
                    throw new InvalidDataException("Invalid MPI3 checksum");
                number = header[1];
                return body;
            }
            throw new InvalidDataException("Missing MPI3 data");
        }

        private byte[] Command(byte[] body)
        {
            SendBlock(body);
            return ReadBlock(out _);
        }

        protected override void Handshake(PLCConnectionConfiguration config)
        {
            for (int attempt = 0; ; attempt++)
            {
                if (attempt == 20) throw new TimeoutException("MPI3 adapter not ready");
                Write(new byte[] { 0x7e, 0xfc, 0x9b, 0xcd, 0x7e });
                var response = ReadExactly(5);
                if (response[1] == 0xca) continue;
                if (response[1] == 0xf8)
                {
                    Write(new byte[] { 0x7e, 0xca, 0x2e, 0x99, 0x7e });
                    ReadExactly(5);
                    continue;
                }
                sequence = response[1] switch { 0x8a => 0, 0x8b => 0x22, 0x8c => 0x33, 0x8d => 0x44, _ => 0x77 };
                break;
            }
            var adapter = Command(AdapterSettings(config, false, false));
            Command(new byte[] { 1, (byte)(IsTsAdapter(adapter) ? 12 : 8), 2 });
            var confirm = Command(new byte[] { 4, (byte)(0x80 | Station), 0, 13, 0, 20, 0xe0, 4, 0,
                0x80, 0, 2, 0, 2, 1, 0, 1, 0 });
            if (confirm.Length < 7 || confirm[6] != 0xd0)
                throw new InvalidDataException("Invalid MPI3 connection confirmation");
            prefix = new byte[] { 4, (byte)(0x80 | Station), 0x80, 12, confirm[5], 20 };
            Command(Join(prefix, new byte[] { 5, 1 }));
        }

        internal override void Send(byte[] packet)
        {
            SendBlock(Join(prefix, new byte[] { 0xf1, message }, packet));
            if (++message == 0) message = 1;
        }

        internal override S7Frame Receive(int limit)
        {
            for (int i = 0; i < 5; i++)
            {
                var body = ReadBlock(out byte number);
                if (body.Length < 8 || body[6] != 0xf1) continue;
                if (body.Length > limit + 8) throw new InvalidDataException("Oversized MPI3 response");
                sequence = number;
                Write(EncodeBlock((byte)(number + 1), Join(prefix, new byte[] { 0xb0, 1, body[7] })));
                return Decode(Slice(body, 8, body.Length - 8));
            }
            throw new InvalidDataException("Missing MPI3 response");
        }

        internal override void Disconnect()
        {
            if (prefix == null) return;
            Command(new byte[] { 4, prefix[1], 0, 12, prefix[4], 20, 0x80 });
            Command(new byte[] { 1, 4, 2 });
        }
    }
}
