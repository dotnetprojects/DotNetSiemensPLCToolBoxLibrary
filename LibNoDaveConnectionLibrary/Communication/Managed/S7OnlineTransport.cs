using System;
using System.IO;
using System.Net;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed class S7OnlineTransport : S7Transport
    {
        private const int Header = 80;
        private readonly IS7OnlineDriver driver;
        private bool ip, connected;
        private byte id, subsystem;
        private byte[] indication;
        internal override int Timeout { get; set; }

        internal S7OnlineTransport(IS7OnlineDriver driver) => this.driver = driver;

        // SCP has a packed little-endian header. The embedded S7 fields are big-endian.
        private static int Little(byte[] block, int offset) => block[offset] | block[offset + 1] << 8;

        private static void Put(byte[] block, int offset, int value)
        {
            block[offset] = (byte)value;
            block[offset + 1] = (byte)(value >> 8);
        }

        private byte[] Request(byte opcode, int size = 0, int fill = 0, int response = 255)
        {
            var block = new byte[Header + size];
            block[12] = 0x40;
            block[13] = opcode;
            Put(block, 14, response);
            Put(block, 16, fill);
            Put(block, 19, size);
            block[34] = id;
            block[35] = subsystem;
            return block;
        }

        private byte[] Execute(byte[] block)
        {
            block[4] = Header;
            block[7] = 2;
            Put(block, 21, Header);
            var response = driver.Exchange(block, Timeout);
            if (response.Length < Header) throw new InvalidDataException("Truncated SCP header");
            return response;
        }

        internal override void Open(PLCConnectionConfiguration config)
        {
            Timeout = checked((int)config.Timeout.TotalMilliseconds);
            ip = driver.Open(config);
            Handshake(config);
        }

        private void InitializeMpi(int size, byte service)
        {
            var request = Request(0, size);
            request[5] = 255;
            request[8] = 1;
            request[12] = 0x22;
            request[38] = service;
            Execute(request);
        }

        protected override void Handshake(PLCConnectionConfiguration config)
        {
            if (!ip)
            {
                InitializeMpi(128, 0x1a);
                InitializeMpi(242, 0x0b);
            }
            var info = Execute(Request(0));
            id = info[34];
            subsystem = info[35];
            var connect = Request(1, 126, 126);
            connect[5] = 111;
            connect[42] = 2;
            connect[44] = 114;
            var target = new byte[] { 0, 2, 1, 0, 12, 1, 0, 0, 0, 6, 0, 0, 0, 0, 0, 1, 0, 2, 1, 0 };
            if (ip)
            {
                var address = IPAddress.Parse(config.CpuIP).GetAddressBytes();
                if (address.Length != 4) throw new ArgumentException("Expected an IPv4 address");
                address.CopyTo(target, 9);
            }
            else target[9] = checked((byte)config.CpuMpi);
            target[19] = checked((byte)(config.CpuRack * 32 + config.CpuSlot));
            target.CopyTo(connect, Header);
            if (config.Routing)
            {
                var dest = TcpTransport.Destination(config);
                connect[Header] = 1;
                connect[Header + 19] = checked((byte)(config.RoutingDestinationRack * 32 + config.RoutingDestinationSlot));
                connect[Header + 21] = (byte)(8 + dest.Length);
                connect[Header + 22] = 6;
                Bytes(config.RoutingSubnet1).CopyTo(connect, Header + 23);
                Bytes(config.RoutingSubnet2).CopyTo(connect, Header + 27);
                connect[Header + 29] = (byte)dest.Length;
                dest.CopyTo(connect, Header + 30);
            }
            int status = Little(Execute(connect), 14);
            if (status != 1) throw new PLCException($"S7ONLINE connection failed ({status})", status);
            connected = true;
        }

        internal override void Send(byte[] packet)
        {
            var request = Request(6, packet.Length, packet.Length);
            packet.CopyTo(request, Header);
            Execute(request); // send confirmation, separate from the data indication
        }

        internal override S7Frame Receive(int limit)
        {
            // After the first receive, return the previous indication to the driver.
            var response = Execute(indication ?? Request(7, 480, 0, 0x4102));
            int segment = Little(response, 19);
            int fill = Little(response, 16);
            if (segment > 2048 - Header || fill > segment || fill > response.Length - Header ||
                response.Length < Header + 10) throw new InvalidDataException("Invalid SCP segment");
            int type = response[Header + 1];
            int length = (type == 2 || type == 3 ? 12 : 10) + Word(response, Header + 6) + Word(response, Header + 8);
            if (length > limit || length > segment || length > response.Length - Header || fill != 0 && length != fill)
                throw new InvalidDataException("Invalid SCP payload");
            var frame = Decode(Slice(response, Header, length));
            Array.Resize(ref response, Header + segment);
            indication = response;
            return frame;
        }

        internal override void Disconnect()
        {
            if (!connected) return;
            connected = false;
            if (ip)
            {
                var release = Request(8);
                release[5] = 102;
                release[35] = 0;
                Execute(release);
            }
            var close = Request(12);
            close[35] = ip ? (byte)0 : (byte)1;
            Put(close, 38, 0x8000);
            Execute(close);
        }

        public override void Dispose() => driver.Dispose();
    }
}
