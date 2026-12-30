using System;
using DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    // AS511 has no S7 jobs, atomic bit access or NC services.
    internal sealed partial class As511Connection
    {
        private const int Unsupported = -131;

        public int daveBuildAndSendPDU(IPDU myPDU, byte[] Parameter, byte[] Data) => Unsupported;
        public int daveGetPDUData(IPDU myPDU, out byte[] data, out byte[] param) => throw new PLCException(Unsupported);
        public int daveReadPLCTime(out DateTime dateTime) => throw new PLCException(Unsupported);
        public int daveRecieveData(out byte[] data, out byte[] param) => throw new PLCException(Unsupported);
        public int daveSetPLCTime(DateTime tm) => Unsupported;
        public int deleteProgramBlock(int blockType, int number) => Unsupported;
        public int execReadRequest(IPDU p, IresultSet rl) => Unsupported;
        public int execWriteRequest(IPDU p, IresultSet rl) => Unsupported;
        public int force200(int area, int start, int val) => Unsupported;
        public int forceDisconnectIBH(int src, int dest, int MPI) => Unsupported;
        public int getGetResponse() => Unsupported;
        public int getMessage(IPDU p) => Unsupported;
        public int getProgramBlock(int blockType, int number, byte[] buffer, ref int length) => -134;
        public int ListBlocksOfType(int blockType, byte[] buffer) => Unsupported;
        public IPDU prepareReadRequest() => throw new PLCException(Unsupported);
        public IPDU prepareWriteRequest() => throw new PLCException(Unsupported);
        public IPDU createPDU() => throw new PLCException(Unsupported);
        public int putProgramBlock(int blockType, int number, byte[] buffer, int length) => Unsupported;
        public int readBits(int area, int DBnumber, int start, int len, byte[] buffer) => Unsupported;
        public int readSZL(int id, int index, byte[] buffer) => Unsupported;
        public int resetIBH() => Unsupported;
        public int useResult(IresultSet rs, int number, byte[] buffer) => Unsupported;
        public int useResultBuffer(IresultSet rs, int number, byte[] buffer) => Unsupported;
        public int writeBits(int area, int DBnumber, int start, int len, byte[] buffer) => Unsupported;
        public IresultSet getResultSet() => throw new PLCException(Unsupported);
        public int PI_StartNC(string piservice, string[] param, int paramCount) => Unsupported;
        public int initUploadNC(string file, ref byte[] uploadID) => Unsupported;
        public int doUploadNC(out int more, byte[] buffer, out int len, byte[] uploadID) => throw new PLCException(Unsupported);
        public int endUploadNC(byte[] uploadID) => Unsupported;
        public int daveGetNCProgram(string filename, byte[] buffer, ref int length) => Unsupported;
        public int daveGetNcFile(string filename, byte[] buffer, ref int length) => Unsupported;
        public int daveGetNcFileSize(string filename, ref int length) => Unsupported;
        public int davePutNCProgram(string filename, string path, string ts, byte[] buffer, int length) => Unsupported;
        public int alarmQueryAlarm_S(byte[] buffer, int length, ref int alarmCount) => Unsupported;
    }
}
