using System;
using System.Collections.Generic;
using DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave;
using DotNetSiemensPLCToolBoxLibrary.General;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed class S7Request : IPDU
    {
        // Compatibility with IPDU. Managed requests own their buffers.
        public IntPtr pointer { get; set; }
        private readonly List<byte> parameters;
        private readonly List<byte> data = new List<byte>();
        private readonly List<(int Size, bool ShortDb)> expectedSizes = new List<(int, bool)>();
        internal (int Size, bool ShortDb) ExpectedSize(int index) => expectedSizes[index];
        internal S7Frame Response;
        internal int Status;
        internal int Count => parameters[1];
        internal byte Function => parameters[0];

        internal S7Request(byte function) => parameters = new List<byte> { function, 0 };

        internal byte[] Encode(int reference) =>
            new S7Frame(1, reference, parameters.ToArray(), data.ToArray()).Encode();

        private void Add(byte[] spec, int expectedSize = 0, bool shortDb = false)
        {
            checked { parameters[1]++; }
            parameters.AddRange(spec);
            if (Function == 4) expectedSizes.Add((expectedSize, shortDb));
        }

        private void Variable(int area, int db, int start, int count, bool bit, bool write)
        {
            bool timer = area >= 28 && area <= 31;
            bool analog = area == 6 || area == 7;
            int format = timer ? area : analog ? 4 : bit ? 1 : 2;
            if (write && (timer || analog)) count = (count + 1) / 2;
            // Timer/counter reads are element-addressed. Ordinary S7ANY byte addresses are in bits.
            bool byteAddress = write ? !bit : !timer && (!bit || analog);
            if (byteAddress) start = checked(start * 8);
            if ((uint)start > 0xffffff) throw new ArgumentOutOfRangeException(nameof(start));
            Add(Join(new byte[] { 0x12, 10, 0x10, (byte)format }, Bytes(count), Bytes(db),
                new[] { checked((byte)area), (byte)(start >> 16), (byte)(start >> 8), (byte)start }), format == 2 ? count : 0);
        }

        private void Value(byte format, int count, byte[] buffer)
        {
            if ((data.Count & 1) != 0) data.Add(0);
            data.Add(0);
            data.Add(format);
            data.AddRange(Bytes(format == 4 ? checked(count * 8) : count));
            data.AddRange(new ArraySegment<byte>(buffer, 0, count));
        }

        public void addVarToReadRequest(int area, int db, int start, int bytes) =>
            Variable(area, db, start, bytes, false, false);

        public void addBitVarToReadRequest(int area, int db, int start, int bytes) =>
            Variable(area, db, start, bytes, true, false);

        public void addVarToWriteRequest(int area, int db, int start, int bytes, byte[] buffer)
        {
            Variable(area, db, start, bytes, false, true);
            Value(4, bytes, buffer);
        }

        public void addBitVarToWriteRequest(int area, int db, int start, int bytes, byte[] buffer)
        {
            Variable(area, db, start, bytes, true, true);
            Value(3, bytes, buffer);
        }

        public void addDbRead400ToReadRequest(int db, int offset, int count) =>
            Add(Join(new byte[] { 0x12, 7, 0xb0, 1, checked((byte)count) }, Bytes(db), Bytes(offset)),
                count + 1, shortDb: true);

        public void daveAddFillByteToReadRequest() => parameters.Add(0);

        public void addSymbolVarToReadRequest(string completeSymbol)
        {
            var symbol = completeSymbol.ToByteArray();
            Add(Join(new byte[] { 0x12, checked((byte)(symbol.Length + 4)), 0xb2, 0xff }, symbol));
        }

        public void addNCKToReadRequest(int area, int unit, int column, int line, int module, int linecount) =>
            Add(Join(new byte[] { 0x12, 8, 0x82, (byte)((area << 5) | (unit & 31)) },
                Bytes(column), Bytes(line), new[] { (byte)module, (byte)linecount }));

        public void addNCKToWriteRequest(int area, int unit, int column, int line, int module, int linecount,
            int bytes, byte[] buffer)
        {
            addNCKToReadRequest(area, unit, column, line, module, linecount);
            Value(9, bytes, buffer);
        }
    }
}
