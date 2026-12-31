using System;
using System.IO;
using System.Net.Sockets;
using DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed partial class S7Connection : IDaveConnection
    {
        private readonly PLCConnectionConfiguration config;
        private readonly object gate = new object();
        private S7Transport transport;
        private int limit;
        private ushort sequence;
        internal bool IsOpen => transport != null;
        private byte[] answer = Array.Empty<byte>();
        private int cursor;
        internal Action<string> Trace;

        internal S7Connection(PLCConnectionConfiguration config) => this.config = config;

        private sealed class StatusException : Exception
        {
            internal readonly int Code;
            internal StatusException(int code) => Code = code;
        }

        // Hold the session for the entire transaction, including all continuation jobs.
        private int Run(Func<int> operation)
        {
            lock (gate)
            {
                try { return operation(); }
                catch (StatusException e) { return e.Code; }
                catch (Exception e) when (e is IOException || e is SocketException ||
                    e is TimeoutException || e is InvalidDataException)
                {
                    // After a timeout a late response must never satisfy the next request.
                    CloseTransport();
                    Trace?.Invoke(e.Message);
                    return e is InvalidDataException ? -128 : -1025;
                }
            }
        }

        internal static S7Transport CreateTransport(LibNodaveConnectionTypes type) => type switch
        {
            LibNodaveConnectionTypes.Use_Step7_DLL or
            LibNodaveConnectionTypes.Use_Step7_DLL_Without_TCP or
            LibNodaveConnectionTypes.Use_Step7_DLL_Automatic_TCP_Detection => new S7OnlineTransport(new S7OnlineDriver()),
            LibNodaveConnectionTypes.Netlink_Pro => new NetLinkProTransport(),
            LibNodaveConnectionTypes.Netlink_lite => new NetLinkLiteTransport(false),
            LibNodaveConnectionTypes.Netlink_lite_PPI => new NetLinkLiteTransport(true),
            LibNodaveConnectionTypes.PPI_über_Serial_Adapter => new PpiTransport(),
            LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Step_7_Version => new MpiStep7Transport(),
            LibNodaveConnectionTypes.MPI_über_Serial_Adapter or
            LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Andrews_Version_without_STX or
            LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Adrews_Version_with_STX => new MpiTransport(),
            LibNodaveConnectionTypes.ISO_over_TCP or
            LibNodaveConnectionTypes.ISO_over_TCP_Managed or
            LibNodaveConnectionTypes.ISO_over_TCP_CP_243 => new IsoTransport(),
            _ => throw new NotSupportedException(type.ToString())
        };

        public int connectPLC() => Connect(CreateTransport(config.ConnectionType));

        internal int Connect(S7Transport connection)
        {
            lock (gate)
            {
                disconnectPLC();
                transport = connection;
                int status = -1025;
                try
                {
                    status = Run(Setup);
                    return status;
                }
                finally
                {
                    if (status != 0) disconnectPLC();
                }
            }
        }

        private int Setup()
        {
            sequence = 0xfffe;
            transport.Open(config);
            limit = transport.ProposedSize;
            // S7ONLINE sends setup outside the normal job sequence.
            var parameters = Join(new byte[] { 0xf0, 0, 0, 1, 0, 1 }, Bytes(limit));
            var setup = (transport is S7OnlineTransport
                ? Exchange(new S7Frame(1, 0, parameters).Encode())
                : Job(parameters)).Parameters;
            if (setup.Length != 8 || Word(setup, 6) < 64) return -123;
            limit = Math.Min(transport.MaxRequest, Word(setup, 6));
            return 0;
        }

        private void CloseTransport()
        {
            transport?.Dispose();
            transport = null;
        }

        public int disconnectPLC()
        {
            lock (gate)
            {
                try { transport?.Disconnect(); }
                catch (Exception e) when (e is IOException || e is SocketException || e is InvalidDataException || e is TimeoutException)
                {
                    Trace?.Invoke(e.Message);
                }
                finally { CloseTransport(); }
                return 0;
            }
        }

        private int NextReference() => unchecked(++sequence);

        private void Send(byte[] packet)
        {
            if (transport == null) throw new StatusException(-1025);
            if (packet.Length > limit) throw new StatusException(-132);
            var trace = Trace;
            if (trace != null)
            {
                bool security = packet[1] == 7 && packet.Length >= 16 && packet[15] == 0x45;
                trace(security ? "S7 TX security service" : "S7 TX " + BitConverter.ToString(packet));
            }
            transport.Send(packet);
        }

        private S7Frame Receive()
        {
            if (transport == null) throw new StatusException(-1025);
            var frame = transport.Receive(limit);
            Trace?.Invoke("S7 RX " + BitConverter.ToString(frame.Encode()));
            return frame;
        }

        private S7Frame Exchange(byte[] packet)
        {
            Send(packet);
            var response = Receive();
            if (response.Reference != Word(packet, 4))
                throw new InvalidDataException("Mismatched S7 reference");
            if (response.Error != 0) throw new StatusException(response.Error);
            if (packet[1] == 1)
            {
                if (response.Type != 3 || response.Parameters.Length == 0 || response.Parameters[0] != packet[10])
                    throw new InvalidDataException("Unexpected S7 job response");
            }
            else if (response.Type != 7 || response.Parameters.Length < 8 || response.Parameters[0] != 0)
                throw new InvalidDataException("Unexpected S7 user data response");
            return response;
        }

        private S7Frame Job(byte[] parameters, byte[] data = null) =>
            Exchange(new S7Frame(1, NextReference(), parameters, data).Encode());

        private void SetAnswer(byte[] value)
        {
            answer = value;
            cursor = 0;
        }

        public int getMaxPDULen() => limit;
        public int getAnswLen() => answer.Length;
        public int getU8() => cursor < answer.Length ? answer[cursor++] : 0;
        public IPDU createPDU() => new S7Request(0);
        public IPDU prepareReadRequest() => new S7Request(4);
        public IPDU prepareWriteRequest() => new S7Request(5);
        public IresultSet getResultSet() => new Results();
        public int getMessage(IPDU p) => Run(() => { Send(((S7Request)p).Encode(0)); return 0; });
        public int getGetResponse() => Run(() => Receive().Error);

        public int resetIBH() => Run(() =>
        {
            if (transport is NetLinkLiteTransport active) active.Reset();
            else
            {
                if (config.ConnectionType != LibNodaveConnectionTypes.Netlink_lite &&
                    config.ConnectionType != LibNodaveConnectionTypes.Netlink_lite_PPI) return -134;
                using var gateway = new NetLinkLiteTransport(false);
                gateway.ConnectSocket(config);
                gateway.Reset();
            }
            return 0;
        });

        public int forceDisconnectIBH(int src, int dest, int mpi) => Run(() =>
        {
            if (!(transport is NetLinkLiteTransport gateway)) return -134;
            gateway.Release(checked((byte)src), checked((byte)dest), checked((byte)mpi));
            return 0;
        });
    }
}
