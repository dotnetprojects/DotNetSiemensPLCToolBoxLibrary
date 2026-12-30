using System;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed partial class S7Connection
    {
        public int daveGetNcFileSize(string filename, ref int length) => daveGetNcFile(filename, null, ref length);

        public int daveGetNcFile(string filename, byte[] buffer, ref int length)
        {
            const byte window = 20;
            int pos = 0;
            int result = Run(() =>
            {
                if (filename.Length > 32) return -1;
                var response = UserJob(Service(0x7f, 6), Join(new byte[] { window, 0 }, Text(filename)));
                var ack = Service(0x3f, 8);
                ack[7] = response.Parameters[7];
                int received = 0;
                while (true)
                {
                    var bytes = Payload(response);
                    int count = bytes.Length - 2;
                    if (count <= 0) return -124;
                    if (buffer != null)
                    {
                        if (count > buffer.Length - pos)
                        {
                            disconnectPLC();
                            return -132;
                        }
                        Buffer.BlockCopy(bytes, 2, buffer, pos, count);
                    }
                    pos = checked(pos + count);
                    if (response.Parameters[9] == 0) return 0;
                    if (received == window)
                    {
                        Send(new S7Frame(7, 0, ack, UserData(new byte[] { window, 0 })).Encode());
                        received = 0;
                    }
                    response = Receive();
                    received++;
                }
            });
            length = pos;
            return result;
        }

        public int davePutNCProgram(string filename, string path, string ts, byte[] buffer, int length) => Run(() =>
        {
            if (filename.Length > 32) return -1;
            if (length < 0 || length > buffer.Length) return -132;
            var prefix = Text(FormattableString.Invariant($"{length + path.Length + 8:D8}{ts}    ;$PATH={path}\n"));
            var file = Join(prefix, Slice(buffer, 0, length));
            var response = UserJob(Service(0x7f, 1), Text(filename));
            var info = Payload(response);
            if (info.Length < 1 || info[0] == 0) return -128;
            int window = info[0];
            byte id = response.Parameters[7];
            byte[] parameters = { 0, 1, 18, 8, 18, 0x3f, 2, id, 0, 1, 0, 0 };
            for (int pos = 0; pos < file.Length;)
            {
                int count = Math.Min(limit - 28, file.Length - pos);
                var part = Join(new byte[] { 0, 0xfb }, Slice(file, pos, count));
                pos += count;
                parameters[8]++;
                if (pos == file.Length) parameters[9] = 0;
                if (--window > 0 || pos == file.Length)
                    Send(new S7Frame(7, 0, parameters, UserData(part)).Encode());
                else
                {
                    var ack = UserJob(parameters, part);
                    if (ack.Parameters[5] != 0x3f || ack.Parameters[6] != 3 || ack.Data.Length != 6) return -128;
                    window = 8; // Continuation window used by the fork.
                }
            }
            var end = Service(0x7f, 4);
            end[7] = id;
            var reply = UserJob(end, new byte[2]).Parameters;
            return reply.Length == 12 && reply[5] == 0xbf && reply[6] == 4 ? Word(reply, 10) : -128;
        });
    }
}
