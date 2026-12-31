using System;
using System.Collections.Generic;
using System.IO;
using DotNetSiemensPLCToolBoxLibrary.Communication.LibNoDave;
using static DotNetSiemensPLCToolBoxLibrary.Communication.Managed.S7Frame;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal sealed partial class S7Connection
    {
        private static byte[] UserData(byte[] payload) => payload == null
            ? new byte[] { 10, 0, 0, 0 }
            : Join(new byte[] { 255, 9 }, Bytes(payload.Length), payload);

        private S7Frame UserJob(byte[] parameters, byte[] payload) =>
            Exchange(new S7Frame(7, NextReference(), parameters, UserData(payload)).Encode());

        private static int ValidatePayload(S7Frame response)
        {
            var p = response.Parameters;
            var d = response.Data;
            if (response.Type != 7 || p.Length < 12) throw new InvalidDataException("Missing user data parameters");
            if (Word(p, 10) != 0) throw new StatusException(Word(p, 10));
            if (d.Length < 4) throw new StatusException(-124);
            if (d[0] != 255) throw new StatusException(d[0] == 0 ? -125 : d[0]);
            int length = Word(d, 2);
            if (d[1] == 4 || d[1] == 5) length = (length + 7) / 8;
            if (length > d.Length - 4) throw new StatusException(-1024);
            return length;
        }

        private static byte[] Payload(S7Frame response) =>
            Slice(response.Data, 4, ValidatePayload(response));

        // Raw diagnostic and VAT services distinguish the initial reply from a later indication.
        public int daveBuildAndSendPDU(IPDU p, byte[] parameters, byte[] data)
        {
            var request = (S7Request)p;
            request.Response = null;
            return request.Status = Run(() =>
            {
                request.Response = parameters[0] == 0x28 ? Job(parameters, data)
                    : Exchange(new S7Frame(7, NextReference(), parameters, data == null ? null : UserData(data)).Encode());
                // Keep the raw response for callers, but validate both service and data status.
                if (request.Response.Type == 7) ValidatePayload(request.Response);
                return 0;
            });
        }

        public int daveGetPDUData(IPDU p, out byte[] data, out byte[] param)
        {
            var request = (S7Request)p;
            data = request.Response?.Data ?? Array.Empty<byte>();
            param = request.Response?.Parameters ?? Array.Empty<byte>();
            return request.Status;
        }

        public int daveRecieveData(out byte[] data, out byte[] param)
        {
            S7Frame response = null;
            int result = Run(() => (response = Receive()).Error);
            data = response?.Data ?? Array.Empty<byte>();
            param = response?.Parameters ?? Array.Empty<byte>();
            return result;
        }

        private static byte[] Service(byte group, byte function) =>
            new byte[] { 0, 1, 0x12, 4, 0x11, group, function, 0 };

        private int Collect(byte group, byte function, byte[] input, byte[] buffer)
        {
            var response = UserJob(Service(group, function), input);
            byte sequenceId = response.Parameters[7];
            int pos = 0;
            while (true)
            {
                var chunk = Payload(response);
                if (chunk.Length > buffer.Length - pos) return -132;
                chunk.CopyTo(buffer, pos);
                pos += chunk.Length;
                if (response.Parameters[9] == 0) break;
                if (chunk.Length == 0) return -124;
                if (group == 0x43) sequenceId = response.Parameters[7];
                response = UserJob(new byte[] { 0, 1, 0x12, 8, 0x12, group, function, sequenceId, 0, 0, 0, 0 }, null);
                if (group == 0x43 && response.Parameters.Length == 12 &&
                    (Word(response.Parameters, 10) == 0xd20e || Word(response.Parameters, 10) == 10)) break;
            }
            SetAnswer(Slice(buffer, 0, pos));
            return 0;
        }

        public int readSZL(int id, int index, byte[] buffer) =>
            Run(() => Collect(0x44, 1, Join(Bytes(id), Bytes(index)), buffer));

        public int ListBlocksOfType(int type, byte[] buffer)
        {
            lock (gate)
            {
                int status = Run(() => Collect(0x43, 2, new byte[] { 48, (byte)type }, buffer));
                if (status != 0) return -Math.Abs(status);
                if (answer.Length % 4 != 0) return -123;
                for (int i = 0; i < answer.Length; i += 4)
                    (buffer[i], buffer[i + 1]) = (buffer[i + 1], buffer[i]);
                return answer.Length / 4;
            }
        }

        public int alarmQueryAlarm_S(byte[] buffer, int length, ref int alarmCount)
        {
            int count = 0;
            int result = Run(() =>
            {
                if (length < 0 || length > buffer.Length) return -132;
                var raw = new byte[checked(length + 6)];
                int status = Collect(0x44, 0x13, new byte[] { 0, 1, 18, 8, 26, 0, 1, 52, 0, 0, 0, 4 }, raw);
                if (status != 0 || answer.Length <= 6 || raw[1] != 1 || raw[2] != 255) return status;
                if (answer.Length - 6 > buffer.Length) return -132;
                for (int pos = 6; pos < answer.Length; pos += raw[pos] + 2)
                {
                    if (raw[pos] + 2 > answer.Length - pos) return -1024;
                    count++;
                }
                Buffer.BlockCopy(raw, 6, buffer, 0, answer.Length - 6);
                return 0;
            });
            alarmCount = result == 0 ? count : 0;
            return result;
        }

        public int daveReadPLCTime(out DateTime dateTime)
        {
            DateTime value = default;
            int status = Run(() =>
            {
                var bytes = Payload(UserJob(Service(0x47, 1), null));
                if (bytes.Length != 10) return -1024;
                value = libnodave.getDateTimefrom(bytes, 2);
                if (value.Year < 1990) return 0xdc01;
                SetAnswer(bytes);
                return 0;
            });
            dateTime = value;
            return status;
        }

        public int daveSetPLCTime(DateTime tm) => Run(() =>
        {
            var bytes = new byte[10];
            bytes[1] = 0x19;
            var fields = new[] { tm.Year % 100, tm.Month, tm.Day, tm.Hour, tm.Minute, tm.Second, tm.Millisecond / 10 };
            for (int i = 0; i < fields.Length; i++) libnodave.putBCD8at(bytes, i + 2, fields[i]);
            bytes[9] = (byte)((tm.Millisecond % 10 << 4) | ((int)tm.DayOfWeek + 1));
            Payload(UserJob(Service(0x47, 2), bytes));
            return 0;
        });

        private static byte[] SizedText(string value) => Join(new[] { checked((byte)value.Length) }, Text(value));

        private int Control(string service, byte[] arguments) => Run(() =>
        {
            Job(Join(new byte[] { 0x28, 0, 0, 0, 0, 0, 0, 0xfd }, Bytes(arguments.Length), arguments, SizedText(service)));
            return 0;
        });

        public int start() => Control("P_PROGRAM", Array.Empty<byte>());
        public int stop() => Run(() =>
        {
            Job(Join(new byte[] { 0x29, 0, 0, 0, 0, 0 }, SizedText("P_PROGRAM")));
            return 0;
        });

        internal int MemoryService(byte[] parameters) => Run(() =>
        {
            if (transport == null) return -1025;
            var current = transport;
            int timeout = current.Timeout;
            try
            {
                current.Timeout = checked(timeout * 10);
                Job(parameters);
                return 0;
            }
            finally { current.Timeout = timeout; }
        });

        public int PI_StartNC(string service, string[] param, int count)
        {
            var args = new List<byte>();
            for (int i = 0; i < count; i++)
            {
                args.AddRange(SizedText(param[i]));
                if ((args.Count & 1) != 0) args.Add(0);
            }
            return Control(service, args.ToArray());
        }

        public int force200(int area, int start, int val) => Run(() =>
        {
            var request = new S7Request(4);
            request.addVarToReadRequest(area, 0, start, 1);
            var spec = Slice(request.Encode(0), 12, 12);
            spec[0] = 0;
            spec[1] = 1;
            var data = Join(UserData(spec), new byte[] { 0, 4, 0, 8, (byte)val, (byte)(val >> 8) });
            var p = new byte[] { 0, 1, 18, 8, 18, 72, 14, 0, 0, 0, 0, 0 };
            Payload(Exchange(new S7Frame(7, NextReference(), p, data).Encode()));
            return 0;
        });
    }
}
