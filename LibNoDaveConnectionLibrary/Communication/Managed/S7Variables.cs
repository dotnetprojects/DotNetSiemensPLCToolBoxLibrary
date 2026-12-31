using System;
using System.Collections.Generic;
using DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed partial class S7Connection
    {
        private sealed class Results : IresultSet
        {
            public IntPtr pointer { get; set; }
            internal readonly List<(int Error, byte[] Value)> Items = new List<(int, byte[])>();
            public int getErrorOfResult(int number) =>
                (uint)number < Items.Count ? Items[number].Error : -127;
        }

        private static int ParseResults(S7Request request, S7Frame response, Results results)
        {
            var p = response.Parameters;
            var data = response.Data;
            if (p.Length != 2 || p[1] != request.Count) return -123;
            int pos = 0;
            int writeError = 0;
            for (int i = 0; i < request.Count; i++)
            {
                if (pos >= data.Length) return -1024;
                int error = data[pos] == 0xff ? 0 : data[pos] == 0 ? -125 : data[pos];
                if (request.Function == 5)
                {
                    if (writeError == 0) writeError = error;
                    results.Items.Add((error, Array.Empty<byte>()));
                    pos++;
                    continue;
                }

                if (data.Length - pos < 4) return -1024;
                int length = error == 0 ? Word(data, pos + 2) : 0;
                if (error == 0)
                {
                    switch (data[pos + 1])
                    {
                        case 4: case 5: length = (length + 7) / 8; break;
                        case 3: case 6: case 7: case 9: break;
                        default: return -129;
                    }
                }
                pos += 4;
                if (length > data.Length - pos) return -1024;
                var expected = request.ExpectedSize(i);
                // A short DB result has its own status byte, even when the outer item succeeded.
                if (error == 0 && expected.ShortDb && length > 0 && data[pos] != 0xff)
                    error = data[pos] == 0 ? -125 : data[pos];
                if (error == 0 && expected.Size > 0 && length != expected.Size) return -1024;
                results.Items.Add((error, Slice(data, pos, length)));
                pos += length + (length & 1);
            }
            return writeError;
        }

        private int Execute(IPDU p, IresultSet rs, int function) => Run(() =>
        {
            if (!(p is S7Request request) || request.Function != function || request.Count == 0) return -133;
            var results = (Results)rs ?? new Results();
            results.Items.Clear();
            return ParseResults(request, Exchange(request.Encode(NextReference())), results);
        });

        public int execReadRequest(IPDU p, IresultSet rl) => Execute(p, rl, 4);
        public int execWriteRequest(IPDU p, IresultSet rl) => Execute(p, rl, 5);

        public int useResultBuffer(IresultSet rs, int number, byte[] buffer)
        {
            if (!(rs is Results results)) return -127;
            int error = results.getErrorOfResult(number);
            if (error != 0) return error;
            var value = results.Items[number].Value;
            if (value.Length == 0) return -126;
            if (buffer != null && buffer.Length < value.Length) return -132;
            if (buffer != null) value.CopyTo(buffer, 0);
            return 0;
        }

        public int useResult(IresultSet rs, int number, byte[] buffer)
        {
            int error = useResultBuffer(rs, number, buffer);
            if (error == 0) SetAnswer(((Results)rs).Items[number].Value);
            return error;
        }

        private int Read(int area, int db, int start, int len, byte[] buffer, bool bit)
        {
            var request = prepareReadRequest();
            if (bit) request.addBitVarToReadRequest(area, db, start, len);
            else request.addVarToReadRequest(area, db, start, len);
            var results = getResultSet();
            int error = execReadRequest(request, results);
            return error == 0 ? useResult(results, 0, buffer) : error;
        }

        public int readBytes(int area, int db, int start, int len, byte[] buffer) =>
            Read(area, db, start, len, buffer, false);

        public int readBits(int area, int db, int start, int len, byte[] buffer) =>
            Read(area, db, start, len, buffer, true);

        public int writeBytes(int area, int db, int start, int len, byte[] buffer)
        {
            var request = prepareWriteRequest();
            request.addVarToWriteRequest(area, db, start, len, buffer);
            return execWriteRequest(request, null);
        }

        public int writeBits(int area, int db, int start, int len, byte[] buffer)
        {
            var request = prepareWriteRequest();
            request.addBitVarToWriteRequest(area, db, start, len, buffer);
            return execWriteRequest(request, null);
        }

        public int readManyBytes(int area, int db, int start, int len, ref byte[] buffer) =>
            Transfer(area, db, start, len, buffer, false);

        public int writeManyBytes(int area, int db, int start, int len, byte[] buffer) =>
            Transfer(area, db, start, len, buffer, true);

        private int Transfer(int area, int db, int start, int len, byte[] buffer, bool write)
        {
            if (buffer == null || len <= 0 || buffer.Length < len) return -132;
            lock (gate)
            {
                for (int pos = 0; pos < len;)
                {
                    int count = Math.Min(len - pos, limit - (write ? 28 : 18));
                    if (count <= 0) return -132;
                    var part = write ? Slice(buffer, pos, count) : new byte[count];
                    int status = write ? writeBytes(area, db, start + pos, count, part)
                        : readBytes(area, db, start + pos, count, part);
                    if (status != 0) return status;
                    if (!write)
                    {
                        if (answer.Length != count) return -1024;
                        part.CopyTo(buffer, pos);
                    }
                    pos += count;
                }
                return 0;
            }
        }
    }
}
