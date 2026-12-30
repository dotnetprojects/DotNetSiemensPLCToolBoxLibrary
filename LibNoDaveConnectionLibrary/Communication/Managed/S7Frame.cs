using System;
using System.IO;
using System.Text;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed class S7Frame
    {
        internal readonly byte Type;
        internal readonly int Reference;
        internal readonly byte[] Parameters;
        internal readonly byte[] Data;
        internal readonly int Error;

        internal S7Frame(byte type, int reference, byte[] parameters, byte[] data = null, int error = 0)
        {
            Type = type;
            Reference = reference;
            Parameters = parameters;
            Data = data ?? Array.Empty<byte>();
            Error = error;
        }

        internal static int Word(byte[] b, int offset) => (b[offset] << 8) | b[offset + 1];

        internal static byte[] Bytes(int value)
        {
            if ((uint)value > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(value));
            return new[] { (byte)(value >> 8), (byte)value };
        }

        internal static byte[] Join(params byte[][] parts)
        {
            int length = 0;
            foreach (var part in parts) length = checked(length + part.Length);
            var result = new byte[length];
            int pos = 0;
            foreach (var part in parts)
            {
                part.CopyTo(result, pos);
                pos += part.Length;
            }
            return result;
        }

        internal static byte[] Slice(byte[] b, int offset, int count)
        {
            var result = new byte[count];
            Buffer.BlockCopy(b, offset, result, 0, count);
            return result;
        }

        internal static byte[] Text(string text) => Encoding.ASCII.GetBytes(text);

        internal byte[] Encode() => Join(new byte[] { 0x32, Type, 0, 0 }, Bytes(Reference),
            Bytes(Parameters.Length), Bytes(Data.Length), Type == 2 || Type == 3 ? Bytes(Error) : Array.Empty<byte>(),
            Parameters, Data);

        internal static S7Frame Decode(byte[] packet)
        {
            if (packet.Length < 10 || packet[0] != 0x32) throw new InvalidDataException("Invalid S7 header");
            byte type = packet[1];
            int header = type == 2 || type == 3 ? 12 : 10;
            int parameters = Word(packet, 6), data = Word(packet, 8);
            if (packet.Length != header + parameters + data)
                throw new InvalidDataException("Inconsistent S7 lengths");
            return new S7Frame(type, Word(packet, 4), Slice(packet, header, parameters),
                Slice(packet, header + parameters, data), header == 12 ? Word(packet, 10) : 0);
        }
    }
}
