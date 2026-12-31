using System;
using System.IO;
using DotNetSiemensPLCToolBoxLibrary.Communication.Managed;
using NUnit.Framework;
using DotNetSiemensPLCToolBoxLibrary.Communication;
using DotNetSiemensPLCToolBoxLibrary.DataTypes;

namespace ToolBoxLibUnitTests
{
    // Serial dialogues derived from nodave.c at 04060d6, not hardware captures.
    public class As511Tests
    {
        private const string Accepted = "1006021610031006";
        private const string Done = "02121003";
        private const string WriteReply = Accepted + Done;
        private const string Connect = "02181006100610041006100610061006";
        private static string Reply(string data) => Accepted + "02" + data + "1003" + Done;
        private static readonly string Info = Reply("0000000000110022003300440055006600" + new string('0', 56));

        private sealed class Adapter : MemoryStream
        {
            private readonly MemoryStream sent = new MemoryStream();
            internal Adapter(string input) : base(Convert.FromHexString(input)) { }
            public override void Write(byte[] buffer, int offset, int count) => sent.Write(buffer, offset, count);
            public override void WriteByte(byte value) => sent.WriteByte(value);
            internal string Sent => Convert.ToHexString(sent.ToArray());
        }

        [Test]
        public void DleEscapingAndCpuCommands()
        {
            using var peer = new Adapter(Info + Reply("0000000000101003") + WriteReply + WriteReply + WriteReply);
            var plc = new As511Connection(null, peer);
            Assert.That(plc.connectPLC(), Is.Zero);
            byte[] data = new byte[2];
            Assert.That(plc.readManyBytes(0x83, 0, 16, 2, ref data), Is.Zero);
            Assert.That(data, Is.EqualTo(new byte[] { 16, 3 }));
            Assert.That(plc.writeBytes(0x82, 0, 2, 2, data), Is.Zero);
            Assert.That(plc.start(), Is.Zero);
            Assert.That(plc.stop(), Is.Zero);
            Assert.That(peer.Position, Is.EqualTo(peer.Length));
            Assert.That(peer.Sent, Is.EqualTo(Connect +
                "020410061006331010331110041006100610061006" +
                "0203100610062202101003100410061006" +
                "020310061006660C6800100410061006" +
                "020310061006660C8804100410061006"));
        }

        [Test]
        public void ChecksDbExtentAndResolvesMovedBlock()
        {
            using var peer = new Adapter(Info + Reply("00120070704107000000000006") +
                Reply("00340070704107000000000006") + WriteReply);
            var plc = new As511Connection(null, peer);
            Assert.That(plc.connectPLC(), Is.Zero);
            Assert.That(plc.writeBytes(0x84, 7, 1, 2, new byte[2]), Is.EqualTo(5));
            Assert.That(plc.writeBytes(0x84, 7, 0, 2, new byte[] { 1, 2 }), Is.Zero);
            Assert.That(plc.writeBytes(0x81, 0, 65535, 1, new byte[1]), Is.EqualTo(5));
            Assert.That(plc.writeBits(0x82, 0, 0, 1, new byte[1]), Is.EqualTo(-131));
            const string lookup = "021A10061006010710041006100610061006";
            Assert.That(peer.Sent, Is.EqualTo(Connect + lookup + lookup + "02031006100634000102100410061006"));
        }

        [Test]
        public void TagListsKeepDxNumberAndWordOrder()
        {
            string dx = Reply("00420070704C07000000000007");
            using var peer = new Adapter(Info + dx + Reply("00000000001234") + dx + WriteReply);
            var config = new PLCConnectionConfiguration { ConnectionType = LibNodaveConnectionTypes.AS_511 };
            var session = new As511Connection(config, peer);
            Assert.That(session.connectPLC(), Is.Zero);
            using var plc = new PLCConnection(config, session);
            var tag = new PLCTag("DB7.DBW2") { TagDataSource = MemoryArea.S5_DX };
            plc.ReadValues(new[] { tag });
            Assert.That(tag.Value, Is.EqualTo(0x1234));
            tag.Controlvalue = (ushort)0x5678;
            plc.WriteValues(new[] { tag });
            const string lookup = "021A100610060C0710041006100610061006";
            Assert.That(peer.Sent, Is.EqualTo(Connect + lookup + "0204100610064202420310041006100610061006" +
                lookup + "02031006100642025678100410061006"));
        }

        [Test]
        public void LargeReadUsesInclusiveEndAddresses()
        {
            using var peer = new Adapter(Info + Reply(new string('0', 454)) + Reply("0000000000AA"));
            var plc = new As511Connection(null, peer);
            Assert.That(plc.connectPLC(), Is.Zero);
            var data = new byte[223];
            Assert.That(plc.readManyBytes(0x81, 0, 0, data.Length, ref data), Is.Zero);
            Assert.That(data[222], Is.EqualTo(0xaa));
            Assert.That(peer.Sent, Is.EqualTo(Connect + "020410061006110011DD10041006100610061006" +
                "02041006100611DE11DE10041006100610061006"));
        }

        [TestCase("1006", -1025)]
        [TestCase("1011", -128)]
        [TestCase(Accepted + "021004", -128)]
        public void ErrorClosesSession(string reply, int status)
        {
            using var peer = new Adapter(Info + reply);
            var plc = new As511Connection(null, peer);
            Assert.That(plc.connectPLC(), Is.Zero);
            Assert.That(plc.readBytes(0x81, 0, 0, 1, new byte[1]), Is.EqualTo(status));
            Assert.That(plc.IsOpen, Is.False);
            Assert.That(plc.stop(), Is.EqualTo(-1025));
        }
    }
}
