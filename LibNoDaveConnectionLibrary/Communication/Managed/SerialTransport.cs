using System;
using System.Globalization;
using System.IO;
using System.IO.Ports;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal abstract class SerialTransport : S7Transport
    {
        private SerialPort port;
        protected byte Station, Local;
        internal override int MaxRequest => 240;
        internal override int ProposedSize => 240;
        internal override int Timeout { get => port.ReadTimeout; set => port.ReadTimeout = value; }

        internal override void Open(PLCConnectionConfiguration config)
        {
            port = OpenPort(config);
            Initialize(config, port.BaseStream);
        }

        internal static SerialPort OpenPort(PLCConnectionConfiguration config)
        {
            var parity = config.ComPortParity switch
            {
                LibNodaveConnectionBusParity.even => Parity.Even,
                LibNodaveConnectionBusParity.odd => Parity.Odd,
                _ => Parity.None
            };
            var port = new SerialPort(config.ComPort, int.Parse(config.ComPortSpeed, CultureInfo.InvariantCulture),
                parity, 8, StopBits.One);
            try
            {
                port.DtrEnable = port.RtsEnable = true;
                port.ReadTimeout = port.WriteTimeout = checked((int)config.Timeout.TotalMilliseconds);
                port.Open();
                return port;
            }
            catch
            {
                port.Dispose();
                throw;
            }
        }

        internal void Initialize(PLCConnectionConfiguration config, Stream connection)
        {
            stream = connection;
            Station = checked((byte)config.CpuMpi);
            Local = checked((byte)config.LokalMpi);
            Handshake(config);
        }

        protected byte ReadByte()
        {
            int value = stream.ReadByte();
            if (value < 0) throw new EndOfStreamException();
            return (byte)value;
        }

        protected byte[] AdapterSettings(PLCConnectionConfiguration config, bool standard, bool andrew)
        {
            byte speed = (byte)config.BusSpeed;
            byte timing = speed == 3 ? (byte)100 : speed == 4 ? (byte)150 : (byte)60;
            return new byte[] { 1, 3, 2, (byte)(standard ? 0x27 : 0x17), 0, 0x9f, 1, timing,
                0, 0x90, 1, 20, 0, 0, 5, speed, Local, (byte)(andrew ? 15 : 31),
                (byte)(standard ? 2 : 5), 1, 1, 3, 0x80 };
        }

        protected static bool IsTsAdapter(byte[] response) => response.Length >= 9 &&
            response[0] == 1 && response[1] == 3 &&
            System.Text.Encoding.ASCII.GetString(response, 2, 7) == " E=0330";

        public override void Dispose() => port?.Dispose();
    }

    internal sealed class PpiTransport : SerialTransport
    {
        internal override int ProposedSize => 960;
        internal override int MaxRequest => 252;
        protected override void Handshake(PLCConnectionConfiguration config) { }

        private static byte Sum(byte[] bytes)
        {
            int sum = 0;
            foreach (byte value in bytes) sum += value;
            return (byte)sum;
        }

        private void Poll(byte command)
        {
            var body = new[] { Station, Local, command };
            Write(new byte[] { 0x10, Station, Local, command, Sum(body), 0x16 });
        }

        internal override void Send(byte[] packet)
        {
            var body = S7Frame.Join(new byte[] { Station, Local, 0x6c }, packet);
            byte size = checked((byte)body.Length);
            Write(S7Frame.Join(new byte[] { 0x68, size, size, 0x68 }, body, new byte[] { Sum(body), 0x16 }));
            if (ReadByte() != 0xe5) throw new InvalidDataException("Missing PPI acknowledgement");
            Poll(0x5c);
        }

        internal override S7Frame Receive(int limit)
        {
            for (int attempt = 0; attempt < 16; attempt++)
            {
                byte first = ReadByte();
                if (first == 0xe5)
                {
                    Poll((byte)(attempt % 2 == 0 ? 0x7c : 0x5c));
                    continue;
                }
                int length = ReadByte();
                if (first != 0x68 || length < 3 || length > limit + 3 || ReadByte() != length || ReadByte() != 0x68)
                    throw new InvalidDataException("Invalid PPI header");
                var body = ReadExactly(length);
                if (ReadByte() != Sum(body) || ReadByte() != 0x16)
                    throw new InvalidDataException("Invalid PPI checksum or trailer");
                return S7Frame.Decode(S7Frame.Slice(body, 3, length - 3));
            }
            throw new TimeoutException("PPI peer did not return data");
        }
    }
}
