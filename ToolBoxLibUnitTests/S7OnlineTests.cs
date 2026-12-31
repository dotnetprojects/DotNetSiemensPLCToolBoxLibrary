using System;
using System.IO;
using System.Collections.Generic;
using DotNetSiemensPLCToolBoxLibrary.Communication;
using DotNetSiemensPLCToolBoxLibrary.Communication.Managed;
using NUnit.Framework;

namespace ToolBoxLibUnitTests
{
    public class S7OnlineTests
    {
        private sealed class Driver : IS7OnlineDriver
        {
            internal readonly List<byte[]> Requests = new List<byte[]>();
            internal readonly Queue<byte[]> Replies = new Queue<byte[]>();
            internal bool Closed;
            public bool Open(PLCConnectionConfiguration config) =>
                config.ConnectionType == LibNodaveConnectionTypes.Use_Step7_DLL;
            public byte[] Exchange(byte[] request, int timeout)
            {
                Assert.That(request[4], Is.EqualTo(80));
                Assert.That(request[7], Is.EqualTo(2));
                Assert.That(request[21], Is.EqualTo(80));
                Assert.That(request.Length, Is.EqualTo(80 + request[19] + 256 * request[20]));
                Requests.Add(request);
                return Replies.Dequeue();
            }
            public void Dispose() => Closed = true;
        }

        private static byte[] Reply(string payload = "")
        {
            var bytes = Convert.FromHexString(payload);
            var response = new byte[80 + bytes.Length];
            response[14] = 1;
            response[34] = 9;
            response[35] = 0xe4;
            response[16] = response[19] = (byte)bytes.Length;
            bytes.CopyTo(response, 80);
            return response;
        }

        [Test]
        public void TcpSetupSendAndReturnIndication()
        {
            var driver = new Driver();
            var requests = driver.Requests;
            var indication = Reply("320300000000000800000000F0000001000100F0");
            indication[13] = 7;
            foreach (var response in new[] { Reply(), Reply(), Reply(), indication, Reply(),
                Reply("32030000FFFF0002000600000401FF0400101234"), Reply(), Reply() }) driver.Replies.Enqueue(response);
            var session = new S7Connection(new PLCConnectionConfiguration
            {
                ConnectionType = LibNodaveConnectionTypes.Use_Step7_DLL, CpuIP = "192.168.1.8", CpuRack = 1, CpuSlot = 2
            });
            Assert.That(session.Connect(new S7OnlineTransport(driver)), Is.Zero);
            Assert.That(session.getMaxPDULen(), Is.EqualTo(240));
            Assert.That(requests[0].Length, Is.EqualTo(80));
            Assert.That(Convert.ToHexString(requests[1], 12, 11), Is.EqualTo("4001FF007E00007E005000"));
            Assert.That(Convert.ToHexString(requests[1], 34, 11), Is.EqualTo("09E4000000000000020072"));
            Assert.That(Convert.ToHexString(requests[1], 80, 20), Is.EqualTo("000201000C01000000C0A8010800000100020122"));
            Assert.That(Convert.ToHexString(requests[2], 80, 18), Is.EqualTo("32010000000000080000F0000001000103C0"));
            Assert.That(Convert.ToHexString(requests[2], 12, 11), Is.EqualTo("4006FF0012000012005000"));
            Assert.That(Convert.ToHexString(requests[3], 12, 11), Is.EqualTo("40070241000000E0015000"));
            var data = new byte[2];
            Assert.That(session.readBytes(0x84, 1, 2, 2, data), Is.Zero);
            Assert.That(data, Is.EqualTo(new byte[] { 0x12, 0x34 }));
            Assert.That(Convert.ToHexString(requests[4], 80, 24), Is.EqualTo("32010000FFFF000E00000401120A10020002000184000010"));
            Assert.That(Convert.ToHexString(requests[5], 80, 20), Is.EqualTo("320300000000000800000000F0000001000100F0"));
            session.disconnectPLC();
            Assert.That(requests[6][13], Is.EqualTo(8));
            Assert.That(requests[7][13], Is.EqualTo(12));
            Assert.That(requests[7][39], Is.EqualTo(0x80));
            Assert.That(driver.Closed, Is.True);
        }

        [Test]
        public void MpiRoutingAndMalformedIndication()
        {
            var driver = new Driver();
            for (int i = 0; i < 4; i++) driver.Replies.Enqueue(Reply());
            driver.Replies.Enqueue(new byte[79]);
            using var transport = new S7OnlineTransport(driver);
            transport.Open(new PLCConnectionConfiguration
            {
                ConnectionType = LibNodaveConnectionTypes.Use_Step7_DLL_Without_TCP, CpuMpi = 3,
                Routing = true, RoutingSubnet1 = 0x1234, RoutingSubnet2 = 0x5678,
                RoutingDestination = "10.1.2.3", RoutingDestinationRack = 1, RoutingDestinationSlot = 3
            });
            Assert.That(driver.Requests[0][38], Is.EqualTo(0x1a));
            Assert.That(driver.Requests[1][38], Is.EqualTo(0x0b));
            Assert.That(driver.Requests[3][89], Is.EqualTo(3));
            Assert.That(Convert.ToHexString(driver.Requests[3], 99, 15), Is.EqualTo("23000C06123400005678040A010203"));
            Assert.Throws<InvalidDataException>(() => transport.Receive(960));
        }

        [Test]
        public void FailedConnectionReleasesChannel()
        {
            var driver = new Driver();
            driver.Replies.Enqueue(Reply());
            driver.Replies.Enqueue(new byte[80]);
            var session = new S7Connection(new PLCConnectionConfiguration
            {
                ConnectionType = LibNodaveConnectionTypes.Use_Step7_DLL, CpuIP = "192.168.1.8"
            });
            Assert.Throws<PLCException>(() => session.Connect(new S7OnlineTransport(driver)));
            Assert.That(driver.Closed, Is.True);
            Assert.That(session.IsOpen, Is.False);
        }

        [TestCase(LibNodaveConnectionTypes.Use_Step7_DLL)]
        [TestCase(LibNodaveConnectionTypes.Use_Step7_DLL_Without_TCP)]
        [TestCase(LibNodaveConnectionTypes.Use_Step7_DLL_Automatic_TCP_Detection)]
        public void WindowsOnly(LibNodaveConnectionTypes type)
        {
            using var transport = S7Connection.CreateTransport(type);
            Assert.That(transport, Is.TypeOf<S7OnlineTransport>());
            if (!OperatingSystem.IsWindows())
                Assert.Throws<PlatformNotSupportedException>(() => transport.Open(new PLCConnectionConfiguration { ConnectionType = type }));
        }
    }
}
