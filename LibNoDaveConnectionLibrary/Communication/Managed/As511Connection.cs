using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave;
using DotNetSiemensPLCToolBoxLibrary.DataTypes;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed partial class As511Connection : IDaveConnection
    {
        private readonly object gate = new object();
        private readonly PLCConnectionConfiguration config;
        private readonly Stream suppliedStream;
        private SerialPort port;
        private Stream stream;
        private byte[] image, answer = Array.Empty<byte>();
        private int cursor;
        internal bool IsOpen => image != null;

        internal As511Connection(PLCConnectionConfiguration config, Stream connection = null)
        {
            this.config = config;
            suppliedStream = connection;
        }

        private int Run(Func<int> operation)
        {
            lock (gate)
            {
                try { return operation(); }
                catch (Exception e) when (e is IOException || e is TimeoutException || e is InvalidDataException)
                {
                    disconnectPLC();
                    return e is InvalidDataException ? -128 : -1025;
                }
            }
        }

        public int connectPLC() => Run(() =>
        {
            disconnectPLC();
            stream = suppliedStream ?? (port = SerialTransport.OpenPort(config)).BaseStream;
            var info = Exchange(0x18, Array.Empty<byte>());
            if (info.Length < 45) throw new InvalidDataException("Short AS511 system information");
            image = info;
            return 0;
        });

        public int disconnectPLC()
        {
            lock (gate)
            {
                image = null;
                stream = null;
                port?.Dispose();
                port = null;
                return 0;
            }
        }

        private const byte Stx = 2, Dle = 16, Etx = 3, Eot = 4;
        private static readonly byte[] Ack = { Dle, 6 };
        private void Acknowledge() => stream.Write(Ack, 0, Ack.Length);

        private byte Read()
        {
            int value = stream.ReadByte();
            if (value < 0) throw new EndOfStreamException();
            return (byte)value;
        }

        private void Expect(params byte[] expected)
        {
            foreach (byte value in expected)
                if (Read() != value) throw new InvalidDataException("Invalid AS511 handshake");
        }

        private void Control(byte code)
        {
            Expect(Stx);
            Acknowledge();
            Expect(code, Dle, Etx);
            Acknowledge();
        }

        private byte[] Exchange(byte command, byte[] request)
        {
            stream.WriteByte(Stx);
            Expect(Ack);
            stream.WriteByte(command);
            Control(0x16);

            var encoded = new byte[request.Length * 2 + 2];
            int pos = 0;
            foreach (byte value in request)
            {
                encoded[pos++] = value;
                if (value == Dle) encoded[pos++] = Dle;
            }
            encoded[pos++] = Dle;
            encoded[pos++] = Eot;
            stream.Write(encoded, 0, pos);
            Expect(Ack);

            var response = new List<byte>();
            if (command != 3) // Memory writes have only a completion handshake.
            {
                Expect(Stx);
                Acknowledge();
                while (true)
                {
                    byte value = Read();
                    if (value == Dle)
                    {
                        byte escape = Read();
                        if (escape == Etx) break;
                        if (escape != Dle) throw new InvalidDataException("Invalid AS511 escape");
                    }
                    if (response.Count >= 1024) throw new InvalidDataException("Oversized AS511 response");
                    response.Add(value);
                }
                Acknowledge();
            }
            Control(0x12);
            return response.ToArray();
        }

        // DBs can be recreated by the PLC. Resolve their physical location for each access.
        private int Resolve(int area, int db, int offset, int count, out int address)
        {
            address = 0;
            if (!IsOpen) return -1025;
            if (offset < 0 || count <= 0 || offset > 65536 - count) return 5;
            if (area == 0x84 || area == (int)MemoryArea.S5_DX)
            {
                if ((uint)db > 255) return 10;
                byte type = area == 0x84 ? (byte)1 : (byte)12;
                byte[] block = Exchange(0x1a, new[] { type, (byte)db });
                if (block.Length < 13 || block[0] != 0 || Word(block, 3) != 0x7070 ||
                    block[5] != 0x40 + type || block[6] != db) return 10;
                if (offset + count > (Word(block, 11) - 5) * 2) return 5;
                address = Word(block, 1);
            }
            else
            {
                address = area switch
                {
                    0 => 0, 0x81 => Word(image, 5), 0x82 => Word(image, 7),
                    0x83 => Word(image, 9), 29 => Word(image, 11), 28 => Word(image, 13),
                    0x86 => Word(image, 15), _ => -1
                };
                if (address < 0) return 5;
            }
            address += offset;
            return address > 65536 - count ? 5 : 0;
        }

        private int Transfer(bool write, int area, int db, int start, int count, byte[] buffer)
        {
            if (buffer == null || buffer.Length < count) return -132;
            int status = Resolve(area, db, start, count, out int address);
            if (status != 0) return status;
            for (int pos = 0; pos < count;)
            {
                int chunk = Math.Min(write ? 212 : 222, count - pos);
                if (write)
                    Exchange(3, Join(Bytes(address), Slice(buffer, pos, chunk)));
                else
                {
                    var data = Exchange(4, Join(Bytes(address), Bytes(address + chunk - 1)));
                    if (data.Length != chunk + 5 || Word(data, 0) != 0 || Word(data, 2) != 0 || data[4] != 0)
                        throw new InvalidDataException("Invalid AS511 memory response");
                    Buffer.BlockCopy(data, 5, buffer, pos, chunk);
                }
                address += chunk;
                pos += chunk;
            }
            if (!write)
            {
                answer = Slice(buffer, 0, count);
                cursor = 0;
            }
            return 0;
        }

        public int readBytes(int area, int db, int start, int len, byte[] buffer) =>
            Run(() => Transfer(false, area, db, start, len, buffer));
        public int writeBytes(int area, int db, int start, int len, byte[] buffer) =>
            Run(() => Transfer(true, area, db, start, len, buffer));
        public int readManyBytes(int area, int db, int start, int len, ref byte[] buffer) =>
            readBytes(area, db, start, len, buffer);
        public int writeManyBytes(int area, int db, int start, int len, byte[] buffer) =>
            writeBytes(area, db, start, len, buffer);
        public int getMaxPDULen() => 240;
        public int getAnswLen() => answer.Length;
        public int getU8() => cursor < answer.Length ? answer[cursor++] : 0;
        public int start() => writeBytes(0x86, 0, 12, 2, new byte[] { 0x68, 0 });
        public int stop() => writeBytes(0x86, 0, 12, 2, new byte[] { 0x88, 4 });
    }
}
