using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace DotNetSiemensPLCToolBoxLibrary.Communication.Managed
{
    internal interface IS7OnlineDriver : IDisposable
    {
        bool Open(PLCConnectionConfiguration config);
        byte[] Exchange(byte[] request, int timeout);
    }

    // SCP uses a signed 32-bit channel number (zero is valid), even on 64-bit Windows.
    internal sealed class S7OnlineDriver : IS7OnlineDriver
    {
        private const string Library = "S7onlinx.dll";
        private int channel = -1;

        [DllImport(Library, ExactSpelling = true, CharSet = CharSet.Ansi)]
        private static extern int SCP_open(string accessPoint);
        [DllImport(Library, ExactSpelling = true)]
        private static extern int SetSinecHWnd(int channel, IntPtr window);
        [DllImport(Library, ExactSpelling = true)]
        private static extern int SCP_close(int channel);
        [DllImport(Library, ExactSpelling = true)]
        private static extern int SCP_get_errno();
        [DllImport(Library, ExactSpelling = true)]
        private static extern int SCP_send(int channel, ushort length, [In] byte[] request);
        [DllImport(Library, ExactSpelling = true)]
        private static extern int SCP_receive(int channel, ushort timeout, out int length,
            ushort capacity, [Out] byte[] response);

        private static bool UsesIp(PLCConnectionConfiguration config)
        {
            if (config.ConnectionType != LibNodaveConnectionTypes.Use_Step7_DLL_Automatic_TCP_Detection)
                return config.ConnectionType == LibNodaveConnectionTypes.Use_Step7_DLL;

            const string root = @"SOFTWARE\Siemens\SINEC\";
            using var name = Registry.LocalMachine.OpenSubKey(root + @"LogNames\" + config.EntryPoint);
            string device = name?.GetValue("LogDevice") as string;
            if (string.IsNullOrEmpty(device)) throw new IOException("Unknown S7ONLINE access point");
            using var adapter = Registry.LocalMachine.OpenSubKey(root + @"LogDevices\" + device);
            string protocol = adapter?.GetValue("L4_PROTOCOL") as string;
            return protocol == "TCPIP" || protocol == "ISO";
        }

        public bool Open(PLCConnectionConfiguration config)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                throw new PlatformNotSupportedException("S7ONLINE requires Windows and Siemens S7onlinx.dll.");
            bool ip = UsesIp(config);
            channel = SCP_open(config.EntryPoint);
            if (channel < 0)
            {
                int error = SCP_get_errno();
                throw new PLCException($"S7ONLINE could not open {config.EntryPoint} (SCP error {error})", error);
            }
            SetSinecHWnd(channel, IntPtr.Zero);
            return ip;
        }

        public byte[] Exchange(byte[] request, int timeout)
        {
            bool simulator = request[35] == 0xe4;
            if (simulator) Thread.Sleep(50);
            if (SCP_send(channel, checked((ushort)request.Length), request) < 0)
                throw new IOException($"SCP_send failed ({SCP_get_errno()})");
            if (simulator) Thread.Sleep(50);
            var buffer = new byte[2048];
            ushort wait = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, timeout));
            if (SCP_receive(channel, wait, out int length, (ushort)buffer.Length, buffer) < 0)
                throw new IOException($"SCP_receive failed ({SCP_get_errno()})");
            if (length < 0 || length > buffer.Length) throw new InvalidDataException("Invalid SCP length");
            Array.Resize(ref buffer, length);
            return buffer;
        }

        public void Dispose()
        {
            int handle = Interlocked.Exchange(ref channel, -1);
            if (handle >= 0) SCP_close(handle);
        }
    }
}
