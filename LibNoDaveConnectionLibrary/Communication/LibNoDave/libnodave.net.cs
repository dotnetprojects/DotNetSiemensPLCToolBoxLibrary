/*
 Managed PLC conversions, constants and error descriptions retained for compatibility.

 Part of Libnodave, a free communication libray for Siemens S7 200/300/400 via
 the MPI adapter 6ES7 972-0CA22-0XAC
 or  MPI adapter 6ES7 972-0CA23-0XAC
 or  TS adapter 6ES7 972-0CA33-0XAC
 or  MPI adapter 6ES7 972-0CA11-0XAC,
 IBH/MHJ-NetLink or CPs 243, 343 and 443
 or VIPA Speed7 with builtin ethernet support.
  
 (C) Thomas Hergenhahn (thomas.hergenhahn@web.de) 2002..2005

 Libnodave is free software; you can redistribute it and/or modify
 it under the terms of the GNU Library General Public License as published by
 the Free Software Foundation; either version 2, or (at your option)
 any later version.

 Libnodave is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU General Public License for more details.

 You should have received a copy of the GNU Library General Public License
 along with Libnodave; see the file COPYING.  If not, write to
 the Free Software Foundation, 675 Mass Ave, Cambridge, MA 02139, USA.  
*/

using System;
using System.Text;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave
{

    public class libnodave
    {
        public static readonly int daveProtoMPI = 0;	/* MPI for S7 300/400 */
        public static readonly int daveProtoMPI2 = 1;	/* MPI for S7 300/400, "Andrew's version" */
        public static readonly int daveProtoMPI3 = 2;	/* MPI for S7 300/400, Step 7 Version, experimental */
        public static readonly int daveProtoMPI4 = 3;	/* MPI for S7 300/400, "Andrew's version" with STX */
        public static readonly int daveProtoPPI = 10;	/* PPI for S7 200 */

        public static readonly int daveProtoAS511 = 20;	/* S5 via programming interface */
        public static readonly int daveProtoS7online = 50;	/* use s7onlinx.dll for transport */

        public static readonly int daveProtoISOTCP = 122;	/* ISO over TCP */
        public static readonly int daveProtoISOTCP243 = 123;	/* ISO over TCP with CP243 */

        public static readonly int daveProtoMPI_IBH = 223;	/* MPI with IBH NetLink MPI to ethernet gateway */
        public static readonly int daveProtoPPI_IBH = 224;	/* PPI with IBH NetLink PPI to ethernet gateway */

        public static readonly int daveProtoUserTransport = 255;	/* Libnodave will pass the PDUs of */
        /* S7 Communication to user defined */
        /* call back functions. */
        /*
         *    ProfiBus speed constants. This is the baudrate on MPI network, NOT between adapter and PC:
        */
        public static readonly int daveSpeed9k = 0;
        public static readonly int daveSpeed19k = 1;
        public static readonly int daveSpeed187k = 2;
        public static readonly int daveSpeed500k = 3;
        public static readonly int daveSpeed1500k = 4;
        public static readonly int daveSpeed45k = 5;
        public static readonly int daveSpeed93k = 6;

        /*
            Some function codes (yet unused ones may be incorrect).
        */
        public static readonly int daveFuncOpenS7Connection = 0xF0;
        public static readonly int daveFuncRead = 0x04;
        public static readonly int daveFuncWrite = 0x05;
        public static readonly int daveFuncRequestDownload = 0x1A;
        public static readonly int daveFuncDownloadBlock = 0x1B;
        public static readonly int daveFuncDownloadEnded = 0x1C;
        public static readonly int daveFuncStartUpload = 0x1D;
        public static readonly int daveFuncUpload = 0x1E;
        public static readonly int daveFuncEndUpload = 0x1F;
        public static readonly int daveFuncInsertBlock = 0x28;
        /*
            S7 specific constants:
        */
        public static readonly int daveBlockType_OB = '8';
        public static readonly int daveBlockType_DB = 'A';
        public static readonly int daveBlockType_SDB = 'B';
        public static readonly int daveBlockType_FC = 'C';
        public static readonly int daveBlockType_SFC = 'D';
        public static readonly int daveBlockType_FB = 'E';
        public static readonly int daveBlockType_SFB = 'F';
        /*
            Use these constants for parameter "area" in daveReadBytes and daveWriteBytes
        */
        public static readonly int daveSysInfo = 0x3;	/* System info of 200 family */
        public static readonly int daveSysFlags = 0x5;	/* System flags of 200 family */
        public static readonly int daveAnaIn = 0x6;	/* analog inputs of 200 family */
        public static readonly int daveAnaOut = 0x7;	/* analog outputs of 200 family */
        public static readonly int daveP = 0x80;    	/* direct peripheral access */
        public static readonly int daveInputs = 0x81;
        public static readonly int daveOutputs = 0x82;
        public static readonly int daveFlags = 0x83;
        public static readonly int daveDB = 0x84;		/* data blocks */
        public static readonly int daveDI = 0x85;	/* instance data blocks */
        public static readonly int daveLocal = 0x86; 	/* not tested */
        public static readonly int daveV = 0x87;	/* don't know what it is */
        public static readonly int daveCounter = 28;	/* S7 counters */
        public static readonly int daveTimer = 29;	/* S7 timers */
        public static readonly int daveCounter200 = 30;	/* IEC counters (200 family) */
        public static readonly int daveTimer200 = 31;	/* IEC timers (200 family) */
        /**
            Library specific:
        **/
        /*
            Result codes. Genarally, 0 means ok, 
            >0 are results (also errors) reported by the PLC
            <0 means error reported by library code.
        */
        public static readonly int daveResOK = 0;			/* means all ok */
        public static readonly int daveResNoPeripheralAtAddress = 1;	/* CPU tells there is no peripheral at address */
        public static readonly int daveResMultipleBitsNotSupported = 6; /* CPU tells it does not support to read a bit block with a */
        /* length other than 1 bit. */
        public static readonly int daveResItemNotAvailable200 = 3;	/* means a a piece of data is not available in the CPU, e.g. */
        /* when trying to read a non existing DB or bit bloc of length<>1 */
        /* This code seems to be specific to 200 family. */

        public static readonly int daveResItemNotAvailable = 10;	/* means a a piece of data is not available in the CPU, e.g. */
        /* when trying to read a non existing DB */

        public static readonly int daveAddressOutOfRange = 5;		/* means the data address is beyond the CPUs address range */
        public static readonly int daveWriteDataSizeMismatch = 7;	/* means the write data size doesn't fit item size */
        public static readonly int daveResCannotEvaluatePDU = -123;     /* PDU is not understood by libnodave */
        public static readonly int daveResCPUNoData = -124;
        public static readonly int daveUnknownError = -125;
        public static readonly int daveEmptyResultError = -126;
        public static readonly int daveEmptyResultSetError = -127;
        public static readonly int daveResUnexpectedFunc = -128;
        public static readonly int daveResUnknownDataUnitSize = -129;

        public static readonly int daveResShortPacket = -1024;
        public static readonly int daveResTimeout = -1025;
        /*
            Error code to message string conversion:
            Call this function to get an explanation for error codes returned by other functions.
        */
        public static string daveStrerror(int res)
        {
            switch (res)
            {
                case 0: return "ok";
                case 6: return "the CPU does not support reading a bit block of length<>1";
                case 10: return "the desired item is not available in the PLC";
                case 3: return "the desired item is not available in the PLC (200 family)";
                case 5: return "the desired address is beyond limit for this PLC";
                case -124: return "the PLC returned a packet with no result data";
                case -125: return "the PLC returned an error code not understood by this library";
                case -126: return "this result contains no data";
                case -127: return "cannot work with an undefined result set";
                case -123: return "cannot evaluate the received PDU";
                case 7: return "Write data size error";
                case 1: return "No data from I/O module";
                case -128: return "Unexpected function code in answer";
                case -129: return "PLC responds with an unknown data type";

                case -1024: return "Short packet from PLC";
                case -1025: return "Timeout when waiting for PLC response";
                case -130: return "No buffer provided";
                case -131: return "Function not supported for S5";

                case 0x8000: return "function already occupied.";
                case 0x8001: return "not allowed in current operating status.";
                case 0x8101: return "hardware fault.";
                case 0x8103: return "object access not allowed.";
                case 0x8104: return "context is not supported. Step7 says:Function not implemented or error in telgram.";
                case 0x8105: return "invalid address.";
                case 0x8106: return "data type not supported.";
                case 0x8107: return "data type not consistent.";
                case 0x810A: return "object does not exist.";
                case 0x8301: return "insufficient CPU memory ?";
                case 0x8402: return "CPU already in RUN or already in STOP ?";
                case 0x8404: return "severe error ?";
                case 0x8500: return "incorrect PDU size.";
                case 0x8702: return "address invalid.";
                case 0xd002: return "Step7:variant of command is illegal.";
                case 0xd004: return "Step7:status for this command is illegal.";
                case 0xd0A1: return "Step7:function is not allowed in the current protection level.";
                case 0xd201: return "block name syntax error.";
                case 0xd202: return "syntax error function parameter.";
                case 0xd203: return "syntax error block type.";
                case 0xd204: return "no linked block in storage medium.";
                case 0xd205: return "object already exists.";
                case 0xd206: return "object already exists.";
                case 0xd207: return "block exists in EPROM.";
                case 0xd209: return "block does not exist/could not be found.";
                case 0xd20e: return "no block present.";
                case 0xd210: return "block number too big.";
                case 0xd240: return "Coordination rules were violated.";
                case 0xd241: return "Operation not permitted in current protection level.";
                case 0xd242: return "protection violation while processing F-blocks. F-blocks can only be processed after password input.";
                case 0xd401: return "invalid SZL ID.";
                case 0xd402: return "invalid SZL index.";
                case 0xd406: return "diagnosis: info not available.";
                case 0xd409: return "diagnosis: DP error.";
                case 0xdc01: return "invalid BCD code or Invalid time format?";

                case -132: return "Invalid data length or buffer too small";
                case -133: return "Invalid parameter";
                case -134: return "Unsupported operation for this transport";
                default: return "PLC error " + res;
            }
        }


        public static readonly int daveMaxRawLen = 2048;

        /*
            Some definitions for debugging:
        */
        public static readonly int daveDebugRawRead = 0x01;	/* Show the single bytes received */
        public static readonly int daveDebugSpecialChars = 0x02;	/* Show when special chars are read */
        public static readonly int daveDebugRawWrite = 0x04;	/* Show the single bytes written */
        public static readonly int daveDebugListReachables = 0x08;	/* Show the steps when determine devices in MPI net */
        public static readonly int daveDebugInitAdapter = 0x10;	/* Show the steps when Initilizing the MPI adapter */
        public static readonly int daveDebugConnect = 0x20;	/* Show the steps when connecting a PLC */
        public static readonly int daveDebugPacket = 0x40;
        public static readonly int daveDebugByte = 0x80;
        public static readonly int daveDebugCompare = 0x100;
        public static readonly int daveDebugExchange = 0x200;
        public static readonly int daveDebugPDU = 0x400;	/* debug PDU handling */
        public static readonly int daveDebugUpload = 0x800;	/* debug PDU loading program blocks from PLC */
        public static readonly int daveDebugMPI = 0x1000;
        public static readonly int daveDebugPrintErrors = 0x2000;	/* Print error messages */
        public static readonly int daveDebugPassive = 0x4000;

        public static readonly int daveDebugErrorReporting = 0x8000;
        public static readonly int daveDebugOpen = 0x10000;

        public static readonly int daveDebugAll = 0x1ffff;
        public static int daveMPIReachable = 0x30;
        public static int daveMPIunused = 0x10;
        public static int davePartnerListSize = 126;

        public static byte getU8from(byte[] b, int pos)
        {
            return Convert.ToByte(b[pos]);
        }

        public static sbyte getS8from(byte[] b, int pos)
        {

            if (b[pos] > 127)
                return Convert.ToSByte((256 - b[pos]) * -1);
            else
                return Convert.ToSByte(b[pos]);
        }

        public static short getS16from(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[2];
                b1[1] = b[pos + 0];
                b1[0] = b[pos + 1];
                return BitConverter.ToInt16(b1, 0);
            }
            else
                return BitConverter.ToInt16(b, pos);
        }

        public static void putS16at(byte[] b, int pos, short value)
        {
            byte[] bytes = BitConverter.GetBytes((value));
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 1] = bytes[0];
                b[pos] = bytes[1];
            }
            else
                Array.Copy(bytes, 0, b, pos, 2);
        }

        public static ushort getU16from(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[2];
                b1[1] = b[pos + 0];
                b1[0] = b[pos + 1];
                return BitConverter.ToUInt16(b1, 0);
            }
            else
                return BitConverter.ToUInt16(b, pos);
        }

        public static void putU16at(byte[] b, int pos, ushort value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 1] = bytes[0];
                b[pos] = bytes[1];
            }
            else
                Array.Copy(bytes, 0, b, pos, 2);
        }

        public static int getS32from(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[4];
                b1[3] = b[pos];
                b1[2] = b[pos + 1];
                b1[1] = b[pos + 2];
                b1[0] = b[pos + 3];
                return BitConverter.ToInt32(b1, 0);
            }
            else
                return BitConverter.ToInt32(b, pos);
        }

        public static Int64 getS64from(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[8];
                b1[7] = b[pos];
                b1[6] = b[pos + 1];
                b1[5] = b[pos + 2];
                b1[4] = b[pos + 3];
                b1[3] = b[pos + 4];
                b1[2] = b[pos + 5];
                b1[1] = b[pos + 6];
                b1[0] = b[pos + 7];
                return BitConverter.ToInt64(b1, 0);
            }
            else
                return BitConverter.ToInt64(b, pos);
        }

        public static void putS32at(byte[] b, int pos, int value)
        {
            byte[] bytes = BitConverter.GetBytes((value));
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 3] = bytes[0];
                b[pos + 2] = bytes[1];
                b[pos + 1] = bytes[2];
                b[pos] = bytes[3];
            }
            else
                Array.Copy(bytes, 0, b, pos, 4);
        }

        public static void putS64at(byte[] b, int pos, Int64 value)
        {
            byte[] bytes = BitConverter.GetBytes((value));
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 7] = bytes[0];
                b[pos + 6] = bytes[1];
                b[pos + 5] = bytes[2];
                b[pos + 4] = bytes[3];
                b[pos + 3] = bytes[4];
                b[pos + 2] = bytes[5];
                b[pos + 1] = bytes[6];
                b[pos] = bytes[7];
            }
            else
                Array.Copy(bytes, 0, b, pos, 8);
        }

        public static uint getU32from(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[4];
                b1[3] = b[pos];
                b1[2] = b[pos + 1];
                b1[1] = b[pos + 2];
                b1[0] = b[pos + 3];
                return BitConverter.ToUInt32(b1, 0);
            }
            else
                return BitConverter.ToUInt32(b, pos);
        }

        public static UInt64 getU64from(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[8];
                b1[7] = b[pos];
                b1[6] = b[pos + 1];
                b1[5] = b[pos + 2];
                b1[4] = b[pos + 3];
                b1[3] = b[pos + 4];
                b1[2] = b[pos + 5];
                b1[1] = b[pos + 6];
                b1[0] = b[pos + 7];
                return BitConverter.ToUInt64(b1, 0);
            }
            else
                return BitConverter.ToUInt64(b, pos);
        }

        public static void putU32at(byte[] b, int pos, uint value)
        {
            byte[] bytes = BitConverter.GetBytes((value));
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 3] = bytes[0];
                b[pos + 2] = bytes[1];
                b[pos + 1] = bytes[2];
                b[pos] = bytes[3];
            }
            else
                Array.Copy(bytes, 0, b, pos, 4);
        }

        public static void putU64at(byte[] b, int pos, UInt64 value)
        {
            byte[] bytes = BitConverter.GetBytes((value));
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 7] = bytes[0];
                b[pos + 6] = bytes[1];
                b[pos + 5] = bytes[2];
                b[pos + 4] = bytes[3];
                b[pos + 3] = bytes[4];
                b[pos + 2] = bytes[5];
                b[pos + 1] = bytes[6];
                b[pos] = bytes[7];
            }
            else
                Array.Copy(bytes, 0, b, pos, 8);
        }

        public static void putDateTimeat(byte[] b, int pos, DateTime mydatetime)
        {
            int tmp;

            tmp = mydatetime.Year / 100;
            tmp = tmp * 100;
            tmp = mydatetime.Year - tmp;
            b[pos] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Month;
            b[pos + 1] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Day;
            b[pos + 2] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Hour;
            b[pos + 3] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Minute;
            b[pos + 4] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Second;
            b[pos + 5] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Millisecond;
            b[pos + 6] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = mydatetime.Millisecond;
            tmp = tmp / 10;
            var rem = mydatetime.Millisecond % 10;
            b[pos + 6] = Convert.ToByte((tmp / 10) << 4 | tmp % 10);

            tmp = (int)mydatetime.DayOfWeek;
            b[pos + 7] = Convert.ToByte((rem) << 4 | tmp % 10);
        }

        public static void putS5Timeat(byte[] b, int pos, TimeSpan value)
        {
            byte basis;
            int wert;
            if (value.TotalMilliseconds <= 999 * 10)
            {
                basis = 0;
                wert = Convert.ToInt32(value.TotalMilliseconds) / 10;
            }
            else if (value.TotalMilliseconds <= 999 * 100)
            {
                basis = 1;
                wert = Convert.ToInt32(value.TotalMilliseconds) / 100;
            }
            else if (value.TotalMilliseconds <= 999 * 1000)
            {
                basis = 2;
                wert = Convert.ToInt32(value.TotalMilliseconds) / 1000;
            }
            else if (value.TotalMilliseconds <= 999 * 10000)
            {
                basis = 3;
                wert = Convert.ToInt32(value.TotalMilliseconds) / 10000;
            }
            else
            {
                basis = 3;
                wert = 999;
            }

            int p1, p2, p3;

            p3 = (wert / 100);
            p2 = ((wert - p3 * 100) / 10);
            p1 = (wert - p3 * 100 - p2 * 10);

            b[pos] = Convert.ToByte(basis << 4 | p3);
            b[pos + 1] = Convert.ToByte((p2 << 4 | p1));
        }

        public static void putTimeat(byte[] b, int pos, TimeSpan value)
        {
            putS32at(b, pos, Convert.ToInt32(value.TotalMilliseconds));
        }

        public static void putLTimeat(byte[] b, int pos, TimeSpan value)
        {
            putS64at(b, pos, Convert.ToInt64(value.Ticks * 100));
        }

        public static void putTimeOfDayat(byte[] b, int pos, DateTime value)
        {
            var tmp = new TimeSpan(0, value.Hour, value.Minute, value.Second, value.Millisecond);
            putU32at(b, pos, Convert.ToUInt32(tmp.TotalMilliseconds));
        }

        public static void putLTimeOfDayat(byte[] b, int pos, DateTime value)
        {
            putU64at(b, pos, Convert.ToUInt64(value.Ticks * 100));
        }

        public static void putDateat(byte[] b, int pos, DateTime value)
        {
            DateTime tmp = new DateTime(1990, 1, 1);
            var tmp2 = value.Subtract(tmp);
            putU16at(b, pos, Convert.ToUInt16(tmp2.Days));
        }

        public static DateTime getDatefrom(byte[] b, int pos)
        {
            DateTime tmp = new DateTime(1990, 1, 1);
            var tmp2 = TimeSpan.FromDays(getU16from(b, pos));
            tmp = tmp.Add(tmp2);
            return tmp;
        }

        public static float getS5Floatfrom(byte[] b, int pos)
        {
            //the bit 0 to bit 22 are the Mantissa
            //bit 23 --> 0 is positive / 1 is negative 
            //bit 24 to bit 30 exponent
            //bit 31 => 0 is positive exponent / 1 is negative exponent

            byte[] b1 = new byte[4];
            b1[3] = 0;
            b1[2] = (byte)(b[pos + 1] & 0x7f);
            b1[1] = (byte)(b[pos + 2]);
            b1[0] = (byte)(b[pos + 3]);

            var sign = (b[pos + 1] & 0x80);

            long mantissa = b1[2] * 256 * 256 + b1[1] * 256 + b1[0];
            //var mantissa = BitConverter.ToSingle(b1, 0);
            float wrt = mantissa;

            var exp = (b[pos + 0]);// & 0x7f);

            if (sign > 0)
            {
                mantissa = mantissa ^ 0xffffffff;
                mantissa = mantissa + 0x00800000;
                wrt = mantissa;
                wrt = -wrt;
            }


            /*exp = (byte)(exp >> 1);

            while (exp >0)
            {
                wrt = wrt * 2.0f;
                exp--;
            }*/

            while (exp > 23)
            {
                wrt = wrt * 2.0f;
                exp--;
            }
            while (exp < 23)
            {
                wrt = wrt / 2.0f;
                exp++;
            }

            /* int k = 0;
            while (wrt > 2.0f)
            {
                wrt = wrt / 2.0f;
                k++;
            }*/

            return wrt;
        }

        public static float getFloatfrom(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[4];
                b1[3] = b[pos];
                b1[2] = b[pos + 1];
                b1[1] = b[pos + 2];
                b1[0] = b[pos + 3];
                return BitConverter.ToSingle(b1, 0);
            }
            else
                return BitConverter.ToSingle(b, pos);
        }

        public static double getDoublefrom(byte[] b, int pos)
        {
            if (BitConverter.IsLittleEndian)
            {
                byte[] b1 = new byte[8];
                b1[7] = b[pos];
                b1[6] = b[pos + 1];
                b1[5] = b[pos + 2];
                b1[4] = b[pos + 3];
                b1[3] = b[pos + 4];
                b1[2] = b[pos + 5];
                b1[1] = b[pos + 6];
                b1[0] = b[pos + 7];
                return BitConverter.ToDouble(b1, 0);
            }
            else
                return BitConverter.ToDouble(b, pos);
        }

        /// <summary>
        /// This put's a String as a S7 String to the PLC
        /// </summary>
        /// <param name="b"></param>
        /// <param name="pos"></param>
        /// <param name="value"></param>
        /// <param name="length"></param>
        public static void putS7Stringat(byte[] b, int pos, string value, int length)
        {
            b[pos] = (byte)length;
            b[pos + 1] = length > value.Length ? (byte)value.Length : (byte)length;
            //Array.Copy(Encoding.ASCII.GetBytes(value), 0, b, pos + 2, value.Length > length ? length : value.Length);
            Array.Copy(Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage).GetBytes(value), 0, b, pos + 2, value.Length > length ? length : value.Length);
        }

        /// <summary>
        /// This put's a String as a Char-Array to the PLC
        /// </summary>
        /// <param name="b"></param>
        /// <param name="pos"></param>
        /// <param name="value"></param>
        /// <param name="length"></param>
        public static void putStringat(byte[] b, int pos, string value, int length)
        {
            //Array.Copy(Encoding.ASCII.GetBytes(value), 0, b, pos, value.Length > length ? length : value.Length);
            Array.Copy(Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage).GetBytes(value), 0, b, pos, value.Length > length ? length : value.Length);
        }

        public static void putFloatat(byte[] b, int pos, Single value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 3] = bytes[0];
                b[pos + 2] = bytes[1];
                b[pos + 1] = bytes[2];
                b[pos] = bytes[3];
            }
            else
                Array.Copy(bytes, 0, b, pos, 4);
        }

        public static void putDoubleat(byte[] b, int pos, Double value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
            {
                b[pos + 7] = bytes[0];
                b[pos + 6] = bytes[1];
                b[pos + 5] = bytes[2];
                b[pos + 4] = bytes[3];
                b[pos + 3] = bytes[4];
                b[pos + 2] = bytes[5];
                b[pos + 1] = bytes[6];
                b[pos] = bytes[7];
            }
            else
                Array.Copy(bytes, 0, b, pos, 8);
        }

        public static int getBCD8from(byte[] b, int pos)
        {
            //Acepted Values 00 to 99
            int bt1 = b[pos];
            bool neg = (bt1 & 0xf0) == 0xf0 ? true : false;
            if (neg)
            {
                bt1 = -1 * (bt1 & 0x0f);
                //bt1 = 0;
            }
            else
            {
                bt1 = (bt1 >> 4) * 10 + (bt1 & 0x0f);
            }
            return bt1;
        }

        public static void putBCD8at(byte[] b, int pos, int value)
        {
            int b0 = 0, b1 = 0;

            //setze höchstes bit == negativer wert!
            if (value >= 0)
            {
                b1 = (value % 100 / 10);
                b0 = value % 10;
            }
            b[pos] = (byte)((b1 << 4) + b0);
        }

        public static void putBCD16at(byte[] b, int pos, int value)
        {
            //Acepted Values -999 to +999
            int b0 = 0, b1 = 0, b2 = 0, b3 = 0;

            if (value < 0)
            {
                b3 = 0x0f;
                value = -1 * value;
            }
            else
            {
                b3 = 0x00;
            }
            b2 = (value % 1000 / 100);
            b1 = (value % 100 / 10);
            b0 = (value % 10);
            b[pos] = (byte)((b3 << 4) + b2);
            b[pos + 1] = (byte)((b1 << 4) + b0);
        }

        public static void putBCD32at(byte[] b, int pos, int value)
        {
            //Acepted Values -9999999 to +9999999
            int b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0, b7 = 0;

            if (value < 0)
            {
                b7 = 0x0f;
                value = -1 * value;
            }
            else
            {
                //b7 = (value % 100000000 / 10000000);
                b7 = 0x00;
            }
            b6 = (value % 10000000 / 1000000);
            b5 = (value % 1000000 / 100000);
            b4 = (value % 100000 / 10000);
            b3 = (value % 10000 / 1000);
            b2 = (value % 1000 / 100);
            b1 = (value % 100 / 10);
            b0 = (value % 10);

            b[pos] = (byte)((b7 << 4) + b6);
            b[pos + 1] = (byte)((b5 << 4) + b4);
            b[pos + 2] = (byte)((b3 << 4) + b2);
            b[pos + 3] = (byte)((b1 << 4) + b0);
        }

        public static int getBCD16from(byte[] b, int pos)
        {
            int bt1 = b[pos];
            int bt2 = b[pos + 1];
            bool neg = (bt1 & 0xf0) == 0xf0 ? true : false;

            bt1 = bt1 & 0x0f;
            bt2 = (bt2 / 0x10) * 10 + (bt2 & 0x0f % 0x10);

            return neg ? (bt1 * 100 + bt2) * -1 : bt1 * 100 + bt2;
        }

        public static int getBCD32from(byte[] b, int pos)
        {
            int bt1 = b[pos];
            int bt2 = b[pos + 1];
            int bt3 = b[pos + 2];
            int bt4 = b[pos + 3];
            bool neg = (bt1 & 0xf0) == 0xf0 ? true : false;

            bt1 = bt1 & 0x0f;
            bt2 = (bt2 / 0x10) * 10 + (bt2 % 0x10);
            bt3 = (bt3 / 0x10) * 10 + (bt3 % 0x10);
            bt4 = (bt4 / 0x10) * 10 + (bt4 % 0x10);
            return neg ? (bt1 * 1000000 + bt2 * 10000 + bt3 * 100 + bt4) * -1 : bt1 * 1000000 + bt2 * 10000 + bt3 * 100 + bt4;
        }

        public static DateTime getDateTimefrom(byte[] b, int pos)
        {
            int jahr, monat, tag, stunde, minute, sekunde, mili;
            int bt = b[pos];
            //BCD Umwandlung
            bt = (((bt >> 4)) * 10) + ((bt & 0x0f));
            if (bt < 90)
                jahr = 2000;
            else
                jahr = 1900;
            jahr += bt;

            //Monat
            bt = b[pos + 1];
            monat = (((bt >> 4)) * 10) + ((bt & 0x0f));

            //Tag
            bt = b[pos + 2];
            tag = (((bt >> 4)) * 10) + ((bt & 0x0f));

            //Stunde
            bt = b[pos + 3];
            stunde = (((bt >> 4)) * 10) + ((bt & 0x0f));

            //Minute
            bt = b[pos + 4];
            minute = (((bt >> 4)) * 10) + ((bt & 0x0f));

            //Sekunde
            bt = b[pos + 5];
            sekunde = (((bt >> 4)) * 10) + ((bt & 0x0f));

            //Milisekunden
            //Byte 6 BCD + MSB (Byte 7)
            bt = b[pos + 6];
            int bt1 = b[pos + 7];
            mili = (((bt >> 4)) * 10) + ((bt & 0x0f));
            mili = mili * 10 + (bt1 >> 4);

            //Wochentag
            //LSB (Byte 7) 1=Sunday
            //bt = b[pos + 7];
            //wochentag = (bt1 & 0x0f); 
            try
            {
                return new DateTime(jahr, monat, tag, stunde, minute, sekunde, mili);
            }
            catch (Exception ex)
            {
                return new DateTime(1900, 01, 01, 00, 00, 00);
            }
        }

        public static DateTime getTimeOfDayfrom(byte[] b, int pos)
        {
            long msval = getU32from(b, pos);
            return new DateTime(msval * 10000);
        }

        public static DateTime getLTimeOfDayfrom(byte[] b, int pos)
        {
            ulong msval = getU64from(b, pos);
            return new DateTime((long)msval / 100);
        }

        public static TimeSpan getTimefrom(byte[] b, int pos)
        {
            long msval = getS32from(b, pos);
            return new TimeSpan(msval * 10000);
        }

        public static TimeSpan getLTimefrom(byte[] b, int pos)
        {
            long msval = getS64from(b, pos);
            return new TimeSpan(msval / 100);
        }

        public static TimeSpan getS5Timefrom(byte[] b, int pos)
        {
            int w1 = getBCD8from(b, pos + 1);
            int w2 = ((b[pos] & 0x0f));

            long zahl = w2 * 100 + w1;

            int basis = (b[pos] >> 4) & 0x03;

            switch (basis)
            {
                case 0:
                    zahl = zahl * 100000;
                    break;
                case 1:
                    zahl = zahl * 1000000;
                    break;
                case 2:
                    zahl = zahl * 10000000;
                    break;
                case 3:
                    zahl = zahl * 100000000;
                    break;

            }
            return new TimeSpan(zahl);
        }

        public static bool getBit(int Byte, int Bit)
        {
            int wrt = System.Convert.ToInt32(System.Math.Pow(2, Bit));
            return ((Byte & wrt) > 0);
        }

        public static string dec2bin(byte Bytewert)
        {
            byte[] bitwert = { 128, 64, 32, 16, 8, 4, 2, 1 };
            byte[] bits = new byte[8];

            string bitstring = string.Empty; for (int Counter = 0; Counter < 8; Counter++)
            {
                if (Bytewert >= bitwert[Counter])
                {
                    bits[Counter] = 1; Bytewert -= bitwert[Counter];
                }
                bitstring += Convert.ToString(bits[Counter]);
            }
            return bitstring;
        }
    }
}