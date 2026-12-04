using System.Collections.Generic;
using System.IO;
using DotNetSiemensPLCToolBoxLibrary.DataTypes;
using DotNetSiemensPLCToolBoxLibrary.DataTypes.Blocks.Step7V5;
using DotNetSiemensPLCToolBoxLibrary.DataTypes.Projectfolders.Step7V5;
using DotNetSiemensPLCToolBoxLibrary.DataTypes.AWL.Step7V5;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace ToolBoxLibUnitTests
{
	[TestFixture]
	public class TestDataBlockReading
	{
		[Test]
		public void TestDB1()
		{
			var txt =
				"\r\n  STRUCT \t\r\n   DB_VAR : INT  := 1;\t//vorläufige Platzhaltervariable\r\n   aa : ARRAY  [1 .. 8 ] OF BYTE ;\t\r\n   bb : INT ;\t\r\n   aa1 : INT ;\t\r\n  END_STRUCT ;\t";
			var par1 = new List<string>();
			var fld = new BlocksOfflineFolder();
			var blk = new S7Block();
			var test =
				DotNetSiemensPLCToolBoxLibrary.PLCs.S7_xxx.MC7.Parameter.GetInterfaceOrDBFromStep7ProjectString(txt,
																												ref par1,
																											   PLCBlockType
																													.DB,
																												false,
																												fld, blk, new S7ConvertingOptions());
			ClassicAssert.AreEqual(test.Children[0].Name, "DB_VAR");
			ClassicAssert.AreEqual(test.Children[1].Name, "aa");
			ClassicAssert.AreEqual(test.Children[2].Name, "bb");
			ClassicAssert.AreEqual(test.Children[3].Name, "aa1");
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).BlockAddress.ByteAddress, 0);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[1]).BlockAddress.ByteAddress, 2);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[2]).BlockAddress.ByteAddress, 10);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[3]).BlockAddress.ByteAddress, 12);
		}

		[Test]
		public void TestDB2()
		{
			var txt = "\r\n  STRUCT \t\r\n   Fachkoordinate : ARRAY  [0 .. 67, 1 .. 2 ] OF //X, Z (1 = links, 2 = rechts)\r\n   STRUCT \t\r\n    X : DINT ;\t\r\n   END_STRUCT ;\t\r\n  END_STRUCT ;\t";
			var par1 = new List<string>();
			var fld = new BlocksOfflineFolder();
			var blk = new S7Block();
			var test =
				DotNetSiemensPLCToolBoxLibrary.PLCs.S7_xxx.MC7.Parameter.GetInterfaceOrDBFromStep7ProjectString(txt,
																												ref par1,
																											   PLCBlockType
																													.DB,
																												false,
																												fld, blk, new S7ConvertingOptions());
			ClassicAssert.AreEqual(test.Children[0].Name, "Fachkoordinate");
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStart[0], 0);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStart[1], 1);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStop[0], 67);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStop[1], 2);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ByteLength, 544);
		}

		[Test]
		public void TestDB3()
		{
			var txt = "\r\n  STRUCT \t\r\n   X_KOORDINATE : ARRAY  [0 .. 67, 0 .. 16, 1 .. 2 ] OF //X, Y, Z (Z1 = links, Z2 = rechts)\r\n   INT ;\t\r\n  END_STRUCT ;\t";
			var par1 = new List<string>();
			var fld = new BlocksOfflineFolder();
			var blk = new S7Block();
			var test =
				DotNetSiemensPLCToolBoxLibrary.PLCs.S7_xxx.MC7.Parameter.GetInterfaceOrDBFromStep7ProjectString(txt,
																												ref par1,
																											   PLCBlockType
																													.DB,
																												false,
																												fld, blk, new S7ConvertingOptions());
			ClassicAssert.AreEqual(test.Children[0].Name, "X_KOORDINATE");
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStart[0], 0);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStart[1], 0);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStart[2], 1);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStop[0], 67);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStop[1], 16);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ArrayStop[2], 2);
			ClassicAssert.AreEqual(((S7DataRow)test.Children[0]).ByteLength, 4624);
		}

		[Test]
		public void TestDB4()
		{
			var txt = "\r\n  STRUCT \t\r\n   X_KOORDINATE : ARRAY  [0 .. 67, 0 .. 16, 1 .. 2 ] OF //X, Y, Z (Z1 = links, Z2 = rechts)\r\n   INT ;\t\r\n  END_STRUCT ;\t";
			var par1 = new List<string>();
			var fld = new BlocksOfflineFolder();
			var blk = new S7Block();
			var test =
				DotNetSiemensPLCToolBoxLibrary.PLCs.S7_xxx.MC7.Parameter.GetInterfaceOrDBFromStep7ProjectString(txt,
																												ref par1,
																											   PLCBlockType
																													.DB,
																												false,
																												fld, blk, new S7ConvertingOptions());
			var rw = test.Children[0] as S7DataRow;
			var callStr = rw.GetCallingString();
		}

		[Test]
		public void TestDBShortTypeNames()
		{
			var txt = "\r\n  STRUCT \t\r\n   a : TOD ;\t\r\n   b : DT ;\t\r\n  END_STRUCT ;\t";
			var par1 = new List<string>();
			var test =
				DotNetSiemensPLCToolBoxLibrary.PLCs.S7_xxx.MC7.Parameter.GetInterfaceOrDBFromStep7ProjectString(txt,
																												ref par1,
																											   PLCBlockType
																													.DB,
																												false,
																												new BlocksOfflineFolder(), new S7Block(), new S7ConvertingOptions());
			ClassicAssert.AreEqual(S7DataRowType.TIME_OF_DAY, ((S7DataRow)test.Children[0]).DataType);
			ClassicAssert.AreEqual(S7DataRowType.DATE_AND_TIME, ((S7DataRow)test.Children[1]).DataType);
		}

		[Test]
		public void TestExpandedArrayOfStructAddresses()
		{
			var txt = "\r\n  STRUCT \t\r\n   A : ARRAY  [1 .. 3 ] OF \r\n   STRUCT \t\r\n    X : INT ;\t\r\n    Y : BYTE ;\t\r\n   END_STRUCT ;\t\r\n   B : INT ;\t\r\n  END_STRUCT ;\t";
			var test = ParseDataBlock(txt, new S7ConvertingOptions { ExpandArrays = true });

			var array = (S7DataRow)test.Children[0];
			ClassicAssert.AreEqual(3, array.Children.Count);
			for (int i = 0; i < 3; i++)
			{
				var element = (S7DataRow)array.Children[i];
				ClassicAssert.AreEqual("A[" + (i + 1) + "]", element.Name);
				ClassicAssert.AreEqual(i * 4, ((S7DataRow)element.Children[0]).BlockAddress.ByteAddress);
				ClassicAssert.AreEqual(i * 4 + 2, ((S7DataRow)element.Children[1]).BlockAddress.ByteAddress);
			}
			ClassicAssert.AreEqual(12, array.ByteLength);
			ClassicAssert.AreEqual(12, ((S7DataRow)test.Children[1]).BlockAddress.ByteAddress);
		}

		[Test]
		public void TestExpandedArrayOfStructWithInnerArrayAddresses()
		{
			var txt = "\r\n  STRUCT \t\r\n   A : ARRAY  [1 .. 2 ] OF \r\n   STRUCT \t\r\n    X : ARRAY  [1 .. 3 ] OF INT ;\t\r\n    T : DATE_AND_TIME ;\t\r\n   END_STRUCT ;\t\r\n   B : BYTE ;\t\r\n  END_STRUCT ;\t";
			var test = ParseDataBlock(txt, new S7ConvertingOptions { ExpandArrays = true });

			var secondElement = (S7DataRow)test.Children[0].Children[1];
			var innerArray = (S7DataRow)secondElement.Children[0];
			ClassicAssert.AreEqual(3, innerArray.Children.Count);
			ClassicAssert.AreEqual(18, ((S7DataRow)innerArray.Children[2]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(20, ((S7DataRow)secondElement.Children[1]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(28, ((S7DataRow)test.Children[1]).BlockAddress.ByteAddress);
		}

		[Test]
		public void TestActualValuesOfExpandedArrayOfStruct()
		{
			var txt = "\r\n  STRUCT \t\r\n   A : ARRAY  [1 .. 2 ] OF \r\n   STRUCT \t\r\n    X : INT ;\t\r\n    Y : BYTE ;\t\r\n   END_STRUCT ;\t\r\n  END_STRUCT ;\t";
			var actualValues = new byte[] { 0x00, 0x0B, 0x0C, 0x00, 0x00, 0x15, 0x16, 0x00 };
			var options = new S7ConvertingOptions { ExpandArrays = true, UseDBActualValues = true };
			var test = ParseDataBlock(txt, options, actualValues);

			var firstElement = (S7DataRow)test.Children[0].Children[0];
			var secondElement = (S7DataRow)test.Children[0].Children[1];
			ClassicAssert.AreEqual((short)11, ((S7DataRow)firstElement.Children[0]).Value);
			ClassicAssert.AreEqual((byte)12, ((S7DataRow)firstElement.Children[1]).Value);
			ClassicAssert.AreEqual((short)21, ((S7DataRow)secondElement.Children[0]).Value);
			ClassicAssert.AreEqual((byte)22, ((S7DataRow)secondElement.Children[1]).Value);
		}

		[Test]
		public void TestDeclarationLongerThanActualValuesThrows()
		{
			var txt = "\r\n  STRUCT \t\r\n   COUNT : INT ;\t\r\n   STAMP : DATE_AND_TIME ;\t\r\n  END_STRUCT ;\t";
			var actualValues = new byte[] { 0x00, 0x05, 0x24, 0x01, 0x15, 0x10 };
			var options = new S7ConvertingOptions { UseDBActualValues = true };

			Assert.Throws<InvalidDataException>(() => ParseDataBlock(txt, options, actualValues));
		}

		private const string InstanceDbWithComplexInOut =
			"\r\nVAR_INPUT\r\n  REQ : BOOL ;\t\r\nEND_VAR\r\nVAR_IN_OUT\r\n  VENDOR : STRING  [254 ];\t\r\n  STAMP : DATE_AND_TIME ;\t\r\n  TABLE : ARRAY  [1 .. 10 ] OF INT ;\t\r\n  COUNT : INT ;\t\r\nEND_VAR\r\nVAR\r\n  AFTER : WORD ;\t\r\nEND_VAR\r\n";

		[Test]
		public void TestComplexInOutParametersArePointersInInstanceDB()
		{
			var test = ParseDataBlock(InstanceDbWithComplexInOut, new S7ConvertingOptions { ExpandArrays = true });

			var inOut = (S7DataRow)test.Children[1];
			ClassicAssert.AreEqual(2, ((S7DataRow)inOut.Children[0]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(8, ((S7DataRow)inOut.Children[1]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(14, ((S7DataRow)inOut.Children[2]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(0, inOut.Children[2].Children.Count);
			ClassicAssert.AreEqual(20, ((S7DataRow)inOut.Children[3]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(22, ((S7DataRow)test.Children[2].Children[0]).BlockAddress.ByteAddress);
			ClassicAssert.AreEqual(24, test.ByteLength);
		}

		[Test]
		public void TestComplexInOutParametersHaveNoActualValue()
		{
			var actualValues = new byte[24];
			for (int i = 0; i < actualValues.Length; i++)
			{
				actualValues[i] = (byte)(i + 1);
			}
			var options = new S7ConvertingOptions { ExpandArrays = true, UseDBActualValues = true };
			var test = ParseDataBlock(InstanceDbWithComplexInOut, options, actualValues);

			var inOut = (S7DataRow)test.Children[1];
			ClassicAssert.IsNull(((S7DataRow)inOut.Children[0]).Value);
			ClassicAssert.IsNull(((S7DataRow)inOut.Children[1]).Value);
			ClassicAssert.IsNull(((S7DataRow)inOut.Children[2]).Value);
			ClassicAssert.AreEqual((short)0x1516, ((S7DataRow)inOut.Children[3]).Value);
			ClassicAssert.AreEqual((ushort)0x1718, ((S7DataRow)test.Children[2].Children[0]).Value);
		}

		private static S7DataRow ParseDataBlock(string txt, S7ConvertingOptions options, byte[] actualValues = null)
		{
			var par1 = new List<string>();
			return DotNetSiemensPLCToolBoxLibrary.PLCs.S7_xxx.MC7.Parameter.GetInterfaceOrDBFromStep7ProjectString(
				txt, ref par1, PLCBlockType.DB, false, new BlocksOfflineFolder(), new S7Block(), options, actualValues);
		}
	}
}
