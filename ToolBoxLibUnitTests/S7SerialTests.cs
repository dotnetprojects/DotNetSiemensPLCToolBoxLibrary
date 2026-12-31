using System;
using System.IO;
using DotNetSiemensPLCToolBoxLibrary.Communication;
using DotNetSiemensPLCToolBoxLibrary.Communication.Managed;
using NUnit.Framework;

namespace ToolBoxLibUnitTests
{
    public class S7SerialTests
    {
        private sealed class Adapter : MemoryStream
        {
            public readonly MemoryStream Sent = new MemoryStream();
            public Adapter(string input) : base(Convert.FromHexString(input)) { }
            public override void Write(byte[] buffer, int offset, int count) => Sent.Write(buffer, offset, count);
            public override void WriteByte(byte value) => Sent.WriteByte(value);
        }

        private static void Check(LibNodaveConnectionTypes type, string input, string output)
        {
            using var adapter = new Adapter(input);
            using var transport = (SerialTransport)S7Connection.CreateTransport(type);
            transport.Initialize(new PLCConnectionConfiguration { ConnectionType = type }, adapter);
            transport.Send(Convert.FromHexString("32010000FFFF00080000F0000001000100F0"));
            var reply = transport.Receive(240);
            Assert.That(reply.Reference, Is.EqualTo(65535));
            Assert.That(Convert.ToHexString(reply.Parameters), Is.EqualTo("F0000001000100F0"));
            Assert.That(adapter.Position, Is.EqualTo(adapter.Length));
            Assert.That(Convert.ToHexString(adapter.Sent.ToArray()), Is.EqualTo(output));
        }

        [Test]
        public void Mpi() => Check(LibNodaveConnectionTypes.MPI_über_Serial_Adapter,
            "101002010D205630302E383310034C101002010D205630302E383310034C" +
            "1010020482800C1403D0040080000200020100010010035A1010020482800C1403050110030A" +
            "1010020482800C1403B001001003BF020482800C1403F10032030000FFFF000800000000F0000001000100F01003C61010",
            "02010D0210031D10100201030227009F013C0090011400000502001F020101038010038A1010" +
            "020482800D0014E004008000020002010001001003681010020482800C0314050110030A1010" +
            "020482800C0314F10032010000FFFF00080000F0000001000100F01003C410101010020482800C0314B001001003BF");

        [TestCase(LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Andrews_Version_without_STX, "")]
        [TestCase(LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Adrews_Version_with_STX, "02")]
        public void Andrew(LibNodaveConnectionTypes type, string extra) => Check(type,
            "101002010D205630302E383310034C101002000C0303D004008001060002000102020100010010034F" +
            "101002000C0303050110031B101002000C0303B001001003AE" +
            "02000C0303F10032030000FFFF000800000000F0000001000100F01003D71010",
            "0201030217009F013C0090011400000502000F05010103801003AD1010" +
            "02000D0003E004008000020106010000010202010010037D101002000C0303050110031B1010" + extra +
            "02000C0303F10032010000FFFF00080000F0000001000100F01003D51010101002000C0303B001001003AE");

        // Checksums generated with ccrc() from the C fork.
        [Test]
        public void Step7() => Check(LibNodaveConnectionTypes.MPI_über_Serial_Adapter_Step_7_Version,
            "7ECE00007E7E0009F60103205630302E383311E07E7E1103FC010800DBD87E" +
            "7E2212ED0482800C1403D0040080000200020100010066C87E7E3308F70482800C14030501882C7E" +
            "7E441CE30482800C1403F10032030000FFFF000800000000F0000001000100F0E54E7E",
            "7EFC9BCD7E7E0017E801030217009F013C0090011400000502001F050101038034787E7E1103FC010802C9FB7E" +
            "7E2212ED0482000D0014E00400800002000201000100CCFD7E7E3308F70482800C0314050198B17E" +
            "7E441AE50482800C0314F10032010000FFFF00080000F0000001000100F085267E7E4509F60482800C0314B00100844C7E");

        [Test]
        public void Ppi() => Check(LibNodaveConnectionTypes.PPI_über_Serial_Adapter,
            "E5E56817176800020832030000FFFF000800000000F0000001000100F02716",
            "6815156802006C32010000FFFF00080000F0000001000100F089161002005C5E161002007C7E16");

        [Test]
        public void MpiEscapesDle() =>
            Assert.That(Convert.ToHexString(MpiTransport.EncodeBlock(new byte[] { 1, 16, 3 })),
                Is.EqualTo("01101003100311"));
    }
}
