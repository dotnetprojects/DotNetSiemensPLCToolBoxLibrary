using System;
using System.IO;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed partial class S7Connection
    {
        private static string BlockName(int type, int number)
        {
            if ((uint)number > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(number));
            return FormattableString.Invariant($"0{(char)type}{number:D5}");
        }

        public int deleteProgramBlock(int type, int number) =>
            Control("_DELE", Join(new byte[] { 1, 0 }, Text(BlockName(type, number) + "B")));

        public int getProgramBlock(int type, int number, byte[] buffer, ref int length) =>
            daveGetNCProgram("_" + BlockName(type, number) + "A", buffer, ref length);

        public int initUploadNC(string file, ref byte[] uploadID)
        {
            byte[] id = null;
            int status = Run(() =>
            {
                var response = Job(Join(new byte[] { 0x1d, 0, 0, 0, 0, 0, 0, 0 }, SizedText(file)));
                if (response.Parameters.Length < 8) return -1024;
                id = Slice(response.Parameters, 4, 4);
                return 0;
            });
            if (status == 0) uploadID = id;
            return status;
        }

        public int doUploadNC(out int more, byte[] buffer, out int len, byte[] id)
        {
            int next = 0, size = 0;
            int status = Run(() =>
            {
                if (id.Length != 4) return -133;
                var response = Job(Join(new byte[] { 0x1e, 0, 0, 0 }, id));
                if (response.Parameters.Length < 2 || response.Data.Length < 4) return -1024;
                size = Word(response.Data, 0);
                if (size > response.Data.Length - 4 || size > buffer.Length) return -132;
                next = response.Parameters[1];
                if (size == 0 && next != 0) return -124;
                Buffer.BlockCopy(response.Data, 4, buffer, 0, size);
                return 0;
            });
            more = status == 0 ? next : 0;
            len = status == 0 ? size : 0;
            return status;
        }

        public int endUploadNC(byte[] id) => Run(() =>
        {
            if (id.Length != 4) return -133;
            Job(Join(new byte[] { 0x1f, 0, 0, 0 }, id));
            return 0;
        });

        public int daveGetNCProgram(string name, byte[] buffer, ref int length)
        {
            lock (gate)
            {
                length = 0;
                byte[] id = null;
                int status = initUploadNC(name, ref id);
                if (status != 0) return status;
                var bytes = new byte[limit];
                int more;
                do
                {
                    status = doUploadNC(out more, bytes, out int size, id);
                    if (status != 0) break;
                    if (size > buffer.Length - length)
                    {
                        status = -132;
                        break;
                    }
                    Buffer.BlockCopy(bytes, 0, buffer, length, size);
                    length += size;
                } while (more != 0);
                int end = endUploadNC(id);
                return status != 0 ? status : end;
            }
        }

        // During download the CPU becomes the job initiator. Echo its reference in each ACK_DATA.
        private int DownloadRequest(byte function)
        {
            var request = Receive();
            if (request.Error != 0) throw new StatusException(request.Error);
            if (request.Type != 1 || request.Parameters.Length == 0 || request.Parameters[0] != function)
                throw new InvalidDataException("Unexpected download request");
            return request.Reference;
        }

        public int putProgramBlock(int type, int number, byte[] buffer, int length) => Run(() =>
        {
            if (length < 36 || length > buffer.Length) return -132;
            string name = BlockName(type, number) + "P";
            var sizes = FormattableString.Invariant($"1{Word(buffer, 10):D6}{Word(buffer, 34):D6}");
            Job(Join(new byte[] { 0x1a, 0, 1, 0, 0, 0, 0, 0 }, SizedText("_" + name), SizedText(sizes)));
            for (int pos = 0; pos < length;)
            {
                int reference = DownloadRequest(0x1b);
                int count = Math.Min(Math.Min(limit - 18, 222), length - pos);
                var chunk = Slice(buffer, pos, count);
                if (pos == 0)
                {
                    chunk[5] = (byte)(type == '8' ? 8 : type - 'A' + 10);
                    Bytes(number).CopyTo(chunk, 6);
                }
                pos += count;
                var parameters = new byte[] { 0x1b, (byte)(pos < length ? 1 : 0) };
                var payload = Join(Bytes(count), new byte[] { 0, 0xfb }, chunk);
                Send(new S7Frame(3, reference, parameters, payload).Encode());
            }
            Send(new S7Frame(3, DownloadRequest(0x1c), new byte[] { 0x1c }).Encode());
            return Control("_INSE", Join(new byte[] { 1, 0 }, Text(name)));
        });
    }
}
