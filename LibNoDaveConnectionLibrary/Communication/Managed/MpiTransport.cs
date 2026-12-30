using System.Collections.Generic;
using System.IO;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    // Serial MPI variants 1, 2 and 4 use DLE stuffing and an XOR block check.
    internal sealed class MpiTransport : SerialTransport
    {
        private const byte Stx = 2, Etx = 3, Dle = 16;
        private byte[] prefix;
        private byte message;

        private void Expect(byte value)
        {
            if (ReadByte() != value) throw new InvalidDataException("Unexpected MPI control byte");
        }

        internal static byte[] EncodeBlock(byte[] body)
        {
            var bytes = new List<byte>();
            byte check = Dle ^ Etx;
            foreach (byte value in body)
            {
                bytes.Add(value);
                if (value == Dle) bytes.Add(Dle);
                else check ^= value;
            }
            bytes.Add(Dle);
            bytes.Add(Etx);
            bytes.Add(check);
            return bytes.ToArray();
        }

        private byte[] ReadBlock()
        {
            var bytes = new List<byte>();
            byte check = Dle ^ Etx;
            while (bytes.Count <= 1024)
            {
                byte value = ReadByte();
                if (value == Dle)
                {
                    byte escaped = ReadByte();
                    if (escaped == Etx)
                    {
                        Expect(check);
                        return bytes.ToArray();
                    }
                    if (escaped != Dle) throw new InvalidDataException("Invalid MPI escape");
                }
                else check ^= value;
                bytes.Add(value);
            }
            throw new InvalidDataException("Oversized MPI block");
        }

        private void Begin()
        {
            stream.WriteByte(Stx);
            Expect(Dle);
        }

        private void SendBlock(byte[] body)
        {
            Write(EncodeBlock(body));
            Expect(Dle);
        }

        private byte[] Reply()
        {
            Expect(Stx);
            stream.WriteByte(Dle);
            var reply = ReadBlock();
            stream.WriteByte(Dle);
            return reply;
        }

        private byte[] Command(byte[] body)
        {
            Begin();
            SendBlock(body);
            return Reply();
        }

        protected override void Handshake(PLCConnectionConfiguration config)
        {
            bool standard = config.ConnectionType == LibNodaveConnectionTypes.MPI_über_Serial_Adapter;
            if (standard) Command(new byte[] { 1, 13, 2 });
            var adapter = Command(AdapterSettings(config, standard, !standard));
            if (standard && IsTsAdapter(adapter)) Command(new byte[] { 1, 12, 2 });

            byte address = (byte)(0x80 | Station);
            byte[] connect = standard
                ? new byte[] { 4, address, 0x80, 13, 0, 20, 0xe0, 4, 0, 0x80, 0, 2, 0, 2, 1, 0, 1, 0 }
                : new byte[] { 0, 13, 0, 3, 0xe0, 4, 0, 0x80, 0, 2, 1, 6, 1, 0, 0, 1, 2, Station, 1, 0 };
            var confirm = Command(connect);
            int header = standard ? 6 : 4;
            if (confirm.Length <= header || confirm[header] != 0xd0)
                throw new InvalidDataException("Invalid MPI connection confirmation");
            prefix = standard ? new byte[] { 4, address, 0x80, 12, confirm[5], 20 }
                : new byte[] { 0, 12, confirm[3], 3 };
            var ready = Command(Join(prefix, new byte[] { 5, 1 }));
            if (ready.Length < header + 2 || ready[header] != 5)
                throw new InvalidDataException("MPI adapter not ready");
            if (config.ConnectionType == LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Adrews_Version_with_STX)
                stream.WriteByte(Stx);
        }

        internal override void Send(byte[] packet)
        {
            var ack = Command(Join(prefix, new byte[] { 0xf1, message }, packet));
            if (ack.Length != prefix.Length + 3 || ack[prefix.Length] != 0xb0 || ack[prefix.Length + 2] != message)
                throw new InvalidDataException("Invalid MPI acknowledgement");
            if (++message == 0) message = 1;
        }

        internal override S7Frame Receive(int limit)
        {
            var result = new List<byte>();
            int pos = prefix.Length;
            while (true)
            {
                var response = Reply();
                if (response.Length <= pos + 2 || result.Count + response.Length - pos - 2 > limit)
                    throw new InvalidDataException("Invalid MPI response size");
                result.AddRange(Slice(response, pos + 2, response.Length - pos - 2));
                Begin();
                byte number = response[pos + 1];
                if (response[pos] == 0xf1)
                {
                    SendBlock(Join(prefix, new byte[] { 0xb0, 1, number }));
                    return Decode(result.ToArray());
                }
                if (response[pos] != 0xf0) throw new InvalidDataException("Unexpected MPI response");
                SendBlock(Join(prefix, new byte[] { 5, 1, number }));
            }
        }

        internal override void Disconnect()
        {
            if (prefix == null) return;
            Begin();
            SendBlock(Join(prefix, new byte[] { 0x80 }));
            stream.WriteByte(Dle);
            Expect(Stx);
            ReadBlock();
            stream.WriteByte(Dle);
            Command(new byte[] { 1, 4, 2 });
        }
    }
}
