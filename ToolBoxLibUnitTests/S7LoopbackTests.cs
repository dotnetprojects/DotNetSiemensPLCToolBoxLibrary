using System;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using DotNetSiemensPLCToolBoxLibrary.Communication;
using DotNetSiemensPLCToolBoxLibrary.Communication.Managed;
using DotNetSiemensPLCToolBoxLibrary.DataTypes;
using NUnit.Framework;

namespace ToolBoxLibUnitTests
{
    // Independent wire peer. No production codecs, PLC, installed Siemens software or native DLLs.
    public class S7LoopbackTests
    {
        private static byte[] Packet(NetworkStream stream)
        {
            var header = new byte[4];
            stream.ReadExactly(header);
            Assert.That(header[0], Is.EqualTo(3));
            Assert.That(header[1], Is.Zero);
            var body = new byte[BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(2)) - 4];
            stream.ReadExactly(body);
            return body;
        }

        private static void Expect(NetworkStream stream, string s7) =>
            Assert.That(Convert.ToHexString(Packet(stream)), Is.EqualTo("02F080" + s7));

        private static void Reply(NetworkStream stream, string s7, bool last = true)
        {
            var body = Convert.FromHexString((last ? "02F080" : "02F000") + s7);
            stream.Write(Convert.FromHexString($"0300{body.Length + 4:X4}"));
            stream.Write(body);
        }

        private static async Task Session(Action<NetworkStream> server, Action<PLCConnection> client,
            LibNodaveConnectionTypes type = LibNodaveConnectionTypes.ISO_over_TCP)
        {
            await WithPeer(stream =>
            {
                string tsaps = type == LibNodaveConnectionTypes.ISO_over_TCP_CP_243
                    ? "C1024D57C2024D57" : "C1020100C2020102";
                Assert.That(Convert.ToHexString(Packet(stream)), Is.EqualTo("11E00000000100" + tsaps + "C0010A"));
                stream.Write(Convert.FromHexString("0300001611D00001000200" + tsaps + "C0010A"));
                Expect(stream, "32010000FFFF00080000F0000001000103C0");
                Reply(stream, "32030000FFFF000800000000F0000001000100F0");
                server(stream);
            }, client, type);
        }

        private static async Task WithPeer(Action<NetworkStream> server, Action<PLCConnection> client,
            LibNodaveConnectionTypes type)
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var config = new PLCConnectionConfiguration
            {
                CpuIP = "127.0.0.1", Port = ((IPEndPoint)listener.LocalEndpoint).Port,
                ConnectionType = type, Timeout = TimeSpan.FromSeconds(3)
            };
            var peer = Task.Run(() =>
            {
                using var socket = listener.AcceptTcpClient();
                socket.ReceiveTimeout = 3000;
                using var stream = socket.GetStream();
                server(stream);
            });
            try
            {
                using var plc = new PLCConnection(config);
                plc.Connect();
                Assert.That(plc._dc.getMaxPDULen(), Is.EqualTo(240));
                client(plc);
            }
            finally
            {
                await peer.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }

        [TestCase(LibNodaveConnectionTypes.ISO_over_TCP)]
        [TestCase(LibNodaveConnectionTypes.ISO_over_TCP_Managed)]
        [TestCase(LibNodaveConnectionTypes.ISO_over_TCP_CP_243)]
        public Task PublicReadAndWrite(LibNodaveConnectionTypes type) => Session(s =>
        {
            Expect(s, "320100000000000E00000401120A10020002000184000010");
            Reply(s, "");
            Reply(s, "3203000000000002", false);
            Reply(s, "000600000401FF0400101234");
            Expect(s, "320100000001000E00060501120A10020002000184000010000400105678");
            Reply(s, "3203000000010002000100000501FF");
        }, plc =>
        {
            var tag = new PLCTag("DB1.DBW2");
            plc.ReadValue(tag);
            Assert.That(tag.Value, Is.EqualTo(0x1234));
            tag.Controlvalue = (ushort)0x5678;
            plc.WriteValue(tag);
        }, type);

        [Test]
        public Task MixedResultsAreIndependent() => Session(s =>
        {
            Expect(s, "320100000000001A00000402120A10020001000184000000120A10020001000284000000");
            Reply(s, "3203000000000002000A00000402FF040008AB000A000000");
        }, plc =>
        {
            var dc = plc._dc;
            var p = dc.prepareReadRequest();
            p.addVarToReadRequest(132, 1, 0, 1);
            p.addVarToReadRequest(132, 2, 0, 1);
            var results = dc.getResultSet();
            Assert.That(dc.execReadRequest(p, results), Is.Zero);
            var bytes = new byte[1];
            Assert.That(dc.useResultBuffer(results, 0, bytes), Is.Zero);
            Assert.That(bytes[0], Is.EqualTo(0xab));
            Assert.That(results.getErrorOfResult(1), Is.EqualTo(10));
            Assert.That(dc.useResultBuffer(results, 1, bytes), Is.EqualTo(10));
        });

        [Test]
        public Task SzlContinuationAndBlockList() => Session(s =>
        {
            Expect(s, "320700000000000800080001120411440100FF09000401110001");
            Reply(s, "320700000000000C0006000112081284014200010000FF090002ABCD");
            Expect(s, "320700000001000C00040001120812440142000000000A000000");
            Reply(s, "320700000001000C0006000112081284014200000000FF0900021234");
            Expect(s, "320700000002000800060001120411430200FF0900023041");
            Reply(s, "320700000002000C0008000112081283020000000000FF09000401020005");
        }, plc =>
        {
            var bytes = new byte[4];
            Assert.That(plc._dc.readSZL(0x111, 1, bytes), Is.Zero);
            Assert.That(Convert.ToHexString(bytes), Is.EqualTo("ABCD1234"));
            Assert.That(plc.PLCListBlocks(PLCBlockType.DB), Is.EqualTo(new[] { "DB258" }));
        });

        [Test]
        public Task BlockUploadUsesEntireId() => Session(s =>
        {
            Expect(s, "320100000000001200001D00000000000000095F3041303030303141");
            Reply(s, "3203000000000008000000001D00000012345678");
            Expect(s, "320100000001000800001E00000012345678");
            Reply(s, "3203000000010002000600001E01000200FBABCD");
            Expect(s, "320100000002000800001E00000012345678");
            Reply(s, "3203000000020002000500001E00000100FB12");
            Expect(s, "320100000003000800001F00000012345678");
            Reply(s, "3203000000030001000000001F");
        }, plc => Assert.That(plc.PLCGetBlockInMC7("DB1"), Is.EqualTo(Convert.FromHexString("ABCD12"))));

        [TestCase("3203000011220002000600000401FF0400101234", -128)]
        [TestCase("3203000000000002000600000401FF04001012", -128)]
        [TestCase("3203000000000002000500000401FF04001012", -1024)]
        [TestCase("3203000000000002000500000401FF04000812", -1024)]
        [TestCase("32030000000000000000D241", 0xd241)]
        public Task BadResponseNeverReturnsData(string packet, int expected) => Session(s =>
        {
            Packet(s);
            Reply(s, packet);
        }, plc =>
        {
            byte[] buffer = { 7, 8 };
            Assert.That(plc._dc.readBytes(132, 1, 0, 2, buffer), Is.EqualTo(expected));
            Assert.That(buffer, Is.EqualTo(new byte[] { 7, 8 }));
            Assert.That(new PLCException(expected).Message, Is.Not.Empty);
        });

        [Test]
        public void RoutedConnectionEncodesSubnetsAndDestination()
        {
            var config = new PLCConnectionConfiguration
            {
                Routing = true, RoutingDestination = "192.168.10.2", RoutingSubnet1 = 0x1234,
                RoutingSubnet2 = 0x5678, RoutingDestinationSlot = 3, RoutingDestinationRack = 1,
                RoutingPLCConnectionType = LibNodaveConnectionResource.PG
            };
            Assert.That(Convert.ToHexString(IsoTransport.ConnectionRequest(config)), Is.EqualTo(
                "45E00000000100C11C01000002" + new string('0', 44) + "0102" +
                "C21C01060402123400005678C0A80A02" + new string('0', 24) + "0123C0010A"));
        }
        [Test]
        public Task BlockDownloadEchoesCpuReferencesAndInsertsAfterEnd() => Session(s =>
        {
            // DB10, load size 224, MC7 size 188
            Expect(s, "320100000000002000001A00010000000000095F30413030303130500D" +
                "31303030323234303030313838");
            Reply(s, "3203000000000001000000001A");
            Reply(s, "32010000ABCD000100001B");
            var first = Packet(s);
            Assert.That(first.Length, Is.EqualTo(243));
            Assert.That(Convert.ToHexString(first.AsSpan(0, 29)),
                Is.EqualTo("02F08032030000ABCD000200E200001B0100DE00FB00000000000A000A"));
            Reply(s, "320100001234000100001B");
            Expect(s, "3203000012340002000600001B00000200FBCAFE");
            Reply(s, "320100002345000100001C");
            Expect(s, "3203000023450001000000001C");
            Expect(s, "320100000001001A000028000000000000FD000A01003041303030313050055F494E5345");
            Reply(s, "32030000000100010000000028");
        }, plc =>
        {
            var block = new byte[224];
            block[11] = 224;
            block[35] = 188;
            block[222] = 0xca;
            block[223] = 0xfe;
            Assert.That(plc._dc.putProgramBlock('A', 10, block, block.Length), Is.Zero);
            Assert.That(block[5], Is.Zero, "Caller buffer must not change");
        });

        [Test]
        public Task SplitAtNegotiatedReadAndWriteLimits() => Session(s =>
        {
            Expect(s, "320100000000000E00000401120A100200DE000184000000");
            Reply(s, "320300000000000200E200000401FF0406F0" + new string('0', 444));
            Expect(s, "320100000001000E00000401120A100200010001840006F0");
            Reply(s, "3203000000010002000500000401FF040008AB");
            Expect(s, "320100000002000E00D80501120A100200D4000184000000000406A0" + new string('0', 424));
            Reply(s, "3203000000020002000100000501FF");
            Expect(s, "320100000003000E000F0501120A1002000B0001840006A000040058" + new string('0', 20) + "AB");
            Reply(s, "3203000000030002000100000501FF");
        }, plc =>
        {
            var bytes = new byte[223];
            Assert.That(plc._dc.readManyBytes(132, 1, 0, bytes.Length, ref bytes), Is.Zero);
            Assert.That(bytes[222], Is.EqualTo(0xab));
            Assert.That(plc._dc.writeManyBytes(132, 1, 0, bytes.Length, bytes), Is.Zero);
        });

        [Test]
        public Task ClockAndCpuServices() => Session(s =>
        {
            Expect(s, "3207000000000008000400011204114701000A000000");
            Reply(s, "320700000000000C000E000112081287010000000000FF09000A00192612302112139874");
            Expect(s, "3207000000010008000E0001120411470200FF09000A00192612302112139874");
            Reply(s, "320700000001000C0004000112081287020000000000FF090000");
            Expect(s, "3201000000020010000029000000000009505F50524F4752414D");
            Reply(s, "32030000000200010000000029");
            Expect(s, "3201000000030014000028000000000000FD000009505F50524F4752414D");
            Reply(s, "32030000000300010000000028");
        }, plc =>
        {
            var value = new DateTime(2026, 12, 30, 21, 12, 13, 987);
            Assert.That(plc.PLCReadTime(), Is.EqualTo(value));
            plc.PLCSetTime(value);
            plc.PLCStop();
            plc.PLCStart();
        });

        [TestCase(true)]
        [TestCase(false)]
        public Task FailedSplitReadPreservesNextTag(bool failFirst) => Session(s =>
        {
            // A 240-byte PDU leaves 204 bytes for the first chunk of this 206-byte tag.
            Expect(s, "320100000000000E00000401120A100200CC000184000000");
            Reply(s, failFirst
                ? "320300000000000200040000040105000000"
                : "320300000000000200D000000401FF040660" + new string('A', 408));
            Expect(s, "320100000001001A00000402120A10020002000184000660120A10020002000284000000");
            Reply(s, failFirst
                ? "3203000000010002000C00000402FF040010BBBBFF0400101234"
                : "3203000000010002000A0000040205000000FF0400101234");
        }, plc =>
        {
            var split = new PLCTag("DB1.DBB0") { TagDataType = TagDataType.ByteArray, ArraySize = 206 };
            var next = new PLCTag("DB2.DBW0");
            plc.ReadValues(new[] { split, next }, false);
            Assert.That(split.ItemDoesNotExist, Is.True);
            Assert.That(split.Value, Is.Null);
            Assert.That(next.Value, Is.EqualTo(0x1234));
        });

        [Test]
        public Task ShortDbRejectsTruncatedWord() => Session(s =>
        {
            Expect(s, "320100000000000B000004011207B0010200010000");
            Reply(s, "3203000000000002000600000401FF090002FF12");
        }, plc =>
        {
            plc.Configuration.UseShortDataBlockRequest = true;
            var tag = new PLCTag("DB1.DBW0");
            var error = Assert.Throws<PLCException>(() => plc.ReadValues(new[] { tag }, false));
            Assert.That(error.ErrorCode, Is.EqualTo(-1024));
        });

        [Test]
        public Task ShortDbAcceptsStatusOnlyForMissingWord() => Session(s =>
        {
            Expect(s, "320100000000000B000004011207B0010200010000");
            Reply(s, "3203000000000002000500000401FF0900010A");
        }, plc =>
        {
            plc.Configuration.UseShortDataBlockRequest = true;
            var tag = new PLCTag("DB1.DBW0");
            plc.ReadValues(new[] { tag }, false);
            Assert.That(tag.ItemDoesNotExist, Is.True);
        });

        [Test]
        public Task BlockCountPropagatesDataError() => Session(s =>
        {
            Expect(s, "320700000000000800000001120411430100");
            Reply(s, "320700000000000C00040001120812830100000000000A000000");
        }, plc =>
        {
            var error = Assert.Throws<PLCException>(() => plc.PLCGetBlockCount());
            Assert.That(error.ErrorCode, Is.EqualTo(10));
        });

        [Test]
        public Task ShortDbReadsIncludeStatusAndPadding() => Session(s =>
        {
            Expect(s, "3201000000000015000004021207B0010200010000001207B0010200020002");
            Reply(s, "3203000000000002000F00000402FF090003FF123400FF090003FF5678");
        }, plc =>
        {
            plc.Configuration.UseShortDataBlockRequest = true;
            var tags = new[] { new PLCTag("DB1.DBW0"), new PLCTag("DB2.DBW2") };
            plc.ReadValues(tags, false);
            Assert.That(tags[0].Value, Is.EqualTo(0x1234));
            Assert.That(tags[1].Value, Is.EqualTo(0x5678));
        });

        [Test]
        public Task MultiWriteReportsSecondItemError() => Session(s =>
        {
            Expect(s, "320100000000001A000C0502120A10020002000184000000120A10020002000284000010000400101234000400105678");
            Reply(s, "3203000000000002000200000502FF05");
        }, plc =>
        {
            var tags = new[] { new PLCTag("DB1.DBW0") { Controlvalue = (ushort)0x1234 },
                new PLCTag("DB2.DBW2") { Controlvalue = (ushort)0x5678 } };
            var error = Assert.Throws<PLCException>(() => plc.WriteValues(tags, false));
            Assert.That(error.ErrorCode, Is.EqualTo(5));
        });

        [Test]
        public Task PeerCloseDisconnectsWithoutNativeErrorLookup() => Session(s =>
        {
            Packet(s);
        }, plc =>
        {
            plc.Logger = _ => { };
            plc.ReadValue(new PLCTag("DB1.DBW0"));
            Assert.That(plc.Connected, Is.False);
        });

        private static void Exchange(NetworkStream stream, string request, string response)
        {
            var bytes = new byte[request.Length / 2];
            stream.ReadExactly(bytes);
            Assert.That(Convert.ToHexString(bytes), Is.EqualTo(request));
            if (response.Length > 0) stream.Write(Convert.FromHexString(response));
        }

        private const string Setup = "32010000FFFF00080000F0000001000103C0";
        private const string SetupAck = "32030000FFFF000800000000F0000001000100F0";
        private const string Read = "320100000000000E00000401120A10020002000184000010";
        private const string ReadAck = "3203000000000002000600000401FF0400101234";

        [Test]
        public Task NetLinkPro() => WithPeer(s =>
        {
            Exchange(s, "001701030227009F01140090010C00000502000F0501010381", "000101");
            Exchange(s, "00120482800D0014E00400800002000201020100", "00120482800C1415D00400800002000201020100");
            Exchange(s, "00080482800C15140507", "00080482800C14150501");
            Exchange(s, "00181482800C1514" + Setup, "001A1482800C1415" + SetupAck);
            Exchange(s, "001E1482800C1514" + Read, "001A1482800C1415" + ReadAck);
            Exchange(s, "000D0482800C15140482800C141480", "000101");
            Exchange(s, "0003010402", "000101");
        }, plc => Assert.That(plc.ReadValue("DB1.DBW2"), Is.EqualTo(0x1234)), LibNodaveConnectionTypes.Netlink_Pro);

        [Test]
        public Task NetLinkLiteMpiWithAcknowledgments() => WithPeer(s =>
        {
            Exchange(s, "07FF06010000970014FFF0F0F0F0", "FF070201970000001400");
            Exchange(s, "07FF110200008200140002010CE00400800002000201020100",
                "FF0713000000C2021415020000220CD00400800002000201000100");
            Exchange(s, "07FF07030000820014150200020501", "FF0709000000C202141502000022020501");
            Exchange(s, "07FF1904000082001415020014F100" + Setup, "FF071D000000C20214150200002216F100" + SetupAck);
            Exchange(s, "07FF0805000082001415020003B00100", "");
            Exchange(s, "07FF1F0500008200141502001AF101" + Read, "FF071D000000C20214150200002216F101" + ReadAck);
            Exchange(s, "07FF0805000082001415020003B00101", "");
            Exchange(s, "07FF060800008200141502000180", "FF0700000000C202");
        }, plc => Assert.That(plc.ReadValue("DB1.DBW2"), Is.EqualTo(0x1234)), LibNodaveConnectionTypes.Netlink_lite);

        [Test]
        public Task NetLinkLitePpi() => WithPeer(s =>
        {
            Exchange(s, "07FF170200008200FFFF020012" + Setup, "FF071A0082000000FFFF02000014" + SetupAck);
            Exchange(s, "07FF1D0200008200FFFF020018" + Read, "FF07050282000000FFFF020000");
            Exchange(s, "07FF050000008200FFFF020000", "FF071A0082000000FFFF02000014" + ReadAck);
        }, plc => Assert.That(plc.ReadValue("DB1.DBW2"), Is.EqualTo(0x1234)), LibNodaveConnectionTypes.Netlink_lite_PPI);

        [Test]
        public Task NcPiAndFileTransfer() => Session(s =>
        {
            Expect(s, "3201000000000018000028000000000000FD00080350303102414200055F54455354");
            Reply(s, "32030000000000010000000028");

            Expect(s, "3207000000010008000700011204117F0600FF090003140041");
            Reply(s, "320700000001000C00080001120812BF060401010000FF09000400FB0102");
            Reply(s, "320700000000000C00070001120812BF060402000000FF09000300FB03");

            Expect(s, "3207000000020008000500011204117F0100FF09000141");
            Reply(s, "320700000002000C00060001120812BF010500000000FF0900020800");
            var payload = System.Text.Encoding.ASCII.GetBytes("00000012261230210000    ;$PATH=/X\nAB");
            Expect(s, "320700000000000C002A00011208123F020501000000FF09002600FB" + Convert.ToHexString(payload));
            Expect(s, "3207000000030008000600011204117F0405FF0900020000");
            Reply(s, "320700000003000C00040001120812BF040500000000FF090000");
        }, plc =>
        {
            plc.PI_Service("_TEST", new[] { "P01", "AB" });
            Assert.That(plc.BinaryUploadNcFile("/X/A", 3), Is.EqualTo(new byte[] { 1, 2, 3 }));
            plc.DownloadToNC("/X/A", "261230210000", "AB");
        });

        [Test]
        public Task RawUserDataAndSubsequentIndicationAreSeparate() => Session(s =>
        {
            Expect(s, "320700000000000C00060001120812410E0000000000FF090002ABCD");
            Reply(s, "320700000000000C00040001120812810E1200000000FF090000");
            Reply(s, "320700000000000C00060001120812810E1200000000FF0900021234");
        }, plc =>
        {
            var dc = plc._dc;
            var pdu = dc.createPDU();
            Assert.That(dc.daveBuildAndSendPDU(pdu, Convert.FromHexString("0001120812410E0000000000"),
                new byte[] { 0xab, 0xcd }), Is.Zero);
            Assert.That(dc.daveGetPDUData(pdu, out var initial, out _), Is.Zero);
            Assert.That(Convert.ToHexString(initial), Is.EqualTo("FF090000"));
            Assert.That(dc.daveRecieveData(out var indication, out _), Is.Zero);
            Assert.That(Convert.ToHexString(indication), Is.EqualTo("FF0900021234"));
        });

        [Test]
        public Task BlockCountAndMemoryServices() => Session(s =>
        {
            Expect(s, "320700000000000800000001120411430100");
            Reply(s, "320700000000000C0008000112081283010000000000FF09000430410002");
            Expect(s, "3201000000010010000028000000000000FD0000055F47415242");
            Reply(s, "32030000000100010000000028");
            Expect(s, "3201000000020012000028000000000000FD00024550055F4D4F4455");
            Reply(s, "32030000000200010000000028");
        }, plc =>
        {
            Assert.That(plc.PLCGetBlockCount()[PLCBlockType.DB], Is.EqualTo(2));
            plc.PLCCompressMemory();
            plc.PLCCopyRamToRom();
        });
    }
}
