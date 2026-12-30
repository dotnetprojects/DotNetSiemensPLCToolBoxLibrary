using System;
using System.IO;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal abstract class S7Transport : IDisposable
    {
        protected Stream stream;
        internal abstract void Open(PLCConnectionConfiguration config);
        internal abstract int Timeout { get; set; }
        internal virtual int ProposedSize => 960;
        public abstract void Dispose();

        protected abstract void Handshake(PLCConnectionConfiguration config);
        internal abstract void Send(byte[] packet);
        internal abstract S7Frame Receive(int limit);
        internal virtual void Disconnect() { }
        internal virtual int MaxRequest => 960;

        protected void Write(byte[] packet) => stream.Write(packet, 0, packet.Length);

        protected byte[] ReadExactly(int length)
        {
            var bytes = new byte[length];
            for (int pos = 0; pos < length;)
            {
                int read = stream.Read(bytes, pos, length - pos);
                if (read == 0) throw new EndOfStreamException();
                pos += read;
            }
            return bytes;
        }
    }
}
