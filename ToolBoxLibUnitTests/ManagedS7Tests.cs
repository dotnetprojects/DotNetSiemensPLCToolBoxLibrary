using DotNetSiemensPLCToolBoxLibrary.Communication.Managed;
using NUnit.Framework;

namespace ToolBoxLibUnitTests
{
    public class ManagedS7Tests
    {
        // Captured from nodave.c at 04060d6 after davePrepare*Request and daveAdd*,
        // before _daveExchange assigns the sequence number.
        [Test]
        public void MixedReadMatchesFork()
        {
            var p = new S7Request(4);
            p.addVarToReadRequest(132, 258, 123, 3);
            p.addBitVarToReadRequest(131, 0, 17, 1);
            p.addDbRead400ToReadRequest(10, 234, 4);
            p.daveAddFillByteToReadRequest();
            p.addNCKToReadRequest(2, 3, 300, 400, 5, 6);
            p.addSymbolVarToReadRequest("ABCD");
            Assert.That(System.Convert.ToHexString(p.Encode(0)), Is.EqualTo(
                "320100000000003400000405120A100200030102840003D8120A100100010000830000111207B00104000A00EA0012088243012C019005061206B2FFABCD"));
        }

        [Test]
        public void MixedWriteMatchesForkIncludingPadding()
        {
            var p = new S7Request(5);
            byte[] b = { 0xab, 0xcd };
            p.addVarToWriteRequest(132, 1, 7, 1, b);
            p.addBitVarToWriteRequest(131, 0, 17, 1, b);
            p.addNCKToWriteRequest(2, 3, 300, 400, 5, 6, 2, b);
            Assert.That(System.Convert.ToHexString(p.Encode(0)), Is.EqualTo(
                "320100000000002400120503120A10020001000184000038120A1001000100008300001112088243012C0190050600040008AB0000030001AB0000090002ABCD"));
        }
    }
}
