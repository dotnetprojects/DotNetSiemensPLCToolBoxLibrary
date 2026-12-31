using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal abstract class TcpTransport : S7Transport
    {
        private readonly TcpClient client = new TcpClient { NoDelay = true };
        internal override int Timeout { get => client.ReceiveTimeout; set => client.ReceiveTimeout = value; }

        internal override void Open(PLCConnectionConfiguration config)
        {
            ConnectSocket(config);
            Handshake(config);
        }

        internal void ConnectSocket(PLCConnectionConfiguration config)
        {
            using var timeout = new CancellationTokenSource();
            var connect = client.ConnectAsync(config.CpuIP, config.Port);
            var delay = Task.Delay(config.TimeoutIPConnect, timeout.Token);
            if (Task.WhenAny(connect, delay).GetAwaiter().GetResult() != connect)
                throw new TimeoutException("TCP connection timed out");
            timeout.Cancel();
            connect.GetAwaiter().GetResult();
            client.SendTimeout = client.ReceiveTimeout = checked((int)config.Timeout.TotalMilliseconds);
            stream = client.GetStream();
        }

        internal static byte[] Destination(PLCConnectionConfiguration config)
        {
            var destination = byte.TryParse(config.RoutingDestination, out byte mpi)
                ? new[] { mpi } : IPAddress.Parse(config.RoutingDestination).GetAddressBytes();
            if (destination.Length != 1 && destination.Length != 4)
                throw new ArgumentException("Expected an MPI address or IPv4 routing destination");
            return destination;
        }

        // Common MPI connection parameters used by both gateway types.
        protected static byte[] MpiParameters(PLCConnectionConfiguration config, bool includeRack)
        {
            byte type = (byte)config.PLCConnectionType;
            byte rackSlot = checked((byte)(config.CpuRack * 32 + config.CpuSlot));
            byte[] prefix = { 0xe0, 4, 0, 0x80, 0, 2 };
            if (!config.Routing) return Join(prefix, new byte[] { 0, 2, type, rackSlot, type, 0 });
            var dest = Destination(config);
            return Join(prefix, new byte[] { 1, (byte)(11 + dest.Length), type, includeRack ? rackSlot : (byte)0,
                    6, (byte)dest.Length, 2 }, Bytes(config.RoutingSubnet1), new byte[2], Bytes(config.RoutingSubnet2),
                dest, new[] { (byte)config.RoutingPLCConnectionType,
                    checked((byte)(config.RoutingDestinationRack * 32 + config.RoutingDestinationSlot)) });
        }

        public override void Dispose() => client.Close();
    }
}
