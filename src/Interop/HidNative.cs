using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Voltide.Interop
{
    public class HidDeviceInfo
    {
        public ushort VendorId;
        public ushort ProductId;
        public ushort UsagePage;
        public ushort Usage;
        public int InputReportLength;
        public int OutputReportLength;
        public int FeatureReportLength;
        public string Path;
        public string ProductName;
        public string Manufacturer;
    }

    public static class HidNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct OVERLAPPED
        {
            public IntPtr Internal;
            public IntPtr InternalHigh;
            public uint Offset;
            public uint OffsetHigh;
            public IntPtr hEvent;
        }

        public const uint GENERIC_READ = 0x80000000;
        public const uint GENERIC_WRITE = 0x40000000;
        public const uint FILE_SHARE_RW = 0x00000003;
        public const uint OPEN_EXISTING = 3;
        public const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        public const int ERROR_IO_PENDING = 997;

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetAttributes(IntPtr h, ref HIDD_ATTRIBUTES a);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr pp);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_FreePreparsedData(IntPtr p);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern int HidP_GetCaps(IntPtr pp, ref HIDP_CAPS caps);

        [DllImport("hid.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool HidD_GetProductString(IntPtr h, StringBuilder sb, int len);

        [DllImport("hid.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool HidD_GetManufacturerString(IntPtr h, StringBuilder sb, int len);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_SetOutputReport(IntPtr h, byte[] buf, int len);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetFeature(IntPtr h, byte[] buf, int len);

        [DllImport("hid.dll")]
        public static extern bool HidD_SetFeature(IntPtr h, byte[] buf, int len);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr hwndParent, int flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr h, IntPtr devInfo, ref Guid guid, int index, ref SP_DEVICE_INTERFACE_DATA data);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr h, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int required, IntPtr devInfo);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr h);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr templ);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool WriteFile(IntPtr h, byte[] buf, int n, out int written, ref OVERLAPPED ov);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadFile(IntPtr h, byte[] buf, int n, out int read, ref OVERLAPPED ov);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetOverlappedResult(IntPtr h, ref OVERLAPPED ov, out int transferred, bool wait);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CancelIoEx(IntPtr h, ref OVERLAPPED ov);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr CreateEvent(IntPtr sec, bool manual, bool initial, IntPtr name);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ResetEvent(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint WaitForSingleObject(IntPtr h, uint ms);

        /// <summary>Enumerate every HID interface on the machine.</summary>
        public static List<HidDeviceInfo> Enumerate()
        {
            List<HidDeviceInfo> result = new List<HidDeviceInfo>();
            Guid hidGuid = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");
            IntPtr hDevInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (hDevInfo == new IntPtr(-1)) return result;

            SP_DEVICE_INTERFACE_DATA did = new SP_DEVICE_INTERFACE_DATA();
            did.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
            int idx = 0;

            while (SetupDiEnumDeviceInterfaces(hDevInfo, IntPtr.Zero, ref hidGuid, idx, ref did))
            {
                idx++;
                int req = 0;
                SetupDiGetDeviceInterfaceDetail(hDevInfo, ref did, IntPtr.Zero, 0, out req, IntPtr.Zero);
                if (req == 0) continue;

                IntPtr buf = Marshal.AllocHGlobal(req);
                try
                {
                    Marshal.WriteInt32(buf, 0, IntPtr.Size == 8 ? 8 : 6);
                    int req2 = 0;
                    if (!SetupDiGetDeviceInterfaceDetail(hDevInfo, ref did, buf, req, out req2, IntPtr.Zero)) continue;
                    string path = Marshal.PtrToStringUni(IntPtr.Add(buf, 4));
                    if (string.IsNullOrEmpty(path)) continue;

                    IntPtr h = CreateFile(path, 0, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
                    if (h == new IntPtr(-1)) continue;
                    try
                    {
                        HIDD_ATTRIBUTES attrs = new HIDD_ATTRIBUTES();
                        attrs.Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
                        if (!HidD_GetAttributes(h, ref attrs)) continue;

                        IntPtr pp = IntPtr.Zero;
                        HIDP_CAPS caps = new HIDP_CAPS();
                        caps.Reserved = new ushort[17];
                        bool ok = HidD_GetPreparsedData(h, out pp);
                        if (ok) ok = HidP_GetCaps(pp, ref caps) == 0x00110000;
                        if (pp != IntPtr.Zero) HidD_FreePreparsedData(pp);
                        if (!ok) continue;

                        HidDeviceInfo info = new HidDeviceInfo();
                        info.VendorId = attrs.VendorID;
                        info.ProductId = attrs.ProductID;
                        info.UsagePage = caps.UsagePage;
                        info.Usage = caps.Usage;
                        info.InputReportLength = caps.InputReportByteLength;
                        info.OutputReportLength = caps.OutputReportByteLength;
                        info.FeatureReportLength = caps.FeatureReportByteLength;
                        info.Path = path;

                        StringBuilder sb = new StringBuilder(256);
                        if (HidD_GetProductString(h, sb, 256)) info.ProductName = sb.ToString();
                        StringBuilder sb2 = new StringBuilder(256);
                        if (HidD_GetManufacturerString(h, sb2, 256)) info.Manufacturer = sb2.ToString();

                        result.Add(info);
                    }
                    finally { CloseHandle(h); }
                }
                finally { Marshal.FreeHGlobal(buf); }
            }

            SetupDiDestroyDeviceInfoList(hDevInfo);
            return result;
        }
    }

    /// <summary>
    /// One open HID handle. Uses overlapped I/O so a blocking read never
    /// races a write on the same handle (that combination kills the process).
    /// </summary>
    internal interface IHidReportSession : IDisposable
    {
        bool Write(byte[] report, int timeoutMs);
        byte[] Read(int timeoutMs);
        void Flush(int idleMs);
    }

    public sealed class HidSession : IHidReportSession
    {
        private IntPtr _handle;
        private IntPtr _evt;
        private int _inputLen;
        private int _outputLen;
        private bool _closed;

        /// <summary>Raw handle, needed by providers that call HidD_SetFeature directly.</summary>
        public IntPtr Handle { get { return _handle; } }

        public HidSession(string path, int inputLen, int outputLen)
            : this(path, inputLen, outputLen, false)
        {
        }

        /// <summary>
        /// readOnly avoids GENERIC_WRITE entirely — used for the passive battery
        /// listener, which must never inject a single byte into a shared receiver.
        /// </summary>
        public HidSession(string path, int inputLen, int outputLen, bool readOnly)
        {
            _inputLen = inputLen;
            _outputLen = outputLen;
            uint access = readOnly
                ? HidNative.GENERIC_READ
                : (HidNative.GENERIC_READ | HidNative.GENERIC_WRITE);

            _handle = HidNative.CreateFile(
                path,
                access,
                HidNative.FILE_SHARE_RW,
                IntPtr.Zero,
                HidNative.OPEN_EXISTING,
                HidNative.FILE_FLAG_OVERLAPPED,
                IntPtr.Zero);

            if (_handle == new IntPtr(-1))
                throw new InvalidOperationException("Cannot open HID device, error " + Marshal.GetLastWin32Error());

            _evt = HidNative.CreateEvent(IntPtr.Zero, true, false, IntPtr.Zero);
        }

        public bool Write(byte[] report, int timeoutMs)
        {
            if (_closed) return false;
            HidNative.ResetEvent(_evt);
            HidNative.OVERLAPPED ov = new HidNative.OVERLAPPED();
            ov.hEvent = _evt;
            int written = 0;
            bool ok = HidNative.WriteFile(_handle, report, report.Length, out written, ref ov);
            if (!ok)
            {
                int err = Marshal.GetLastWin32Error();
                if (err != HidNative.ERROR_IO_PENDING) return false;
                if (HidNative.WaitForSingleObject(_evt, (uint)timeoutMs) != 0)
                {
                    HidNative.CancelIoEx(_handle, ref ov);
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Send an output report through the control pipe (HID SET_REPORT).
        /// MCHOSE firmware only answers when the command arrives this way.
        /// </summary>
        public bool SetOutputReport(byte[] report)
        {
            if (_closed) return false;
            return HidNative.HidD_SetOutputReport(_handle, report, report.Length);
        }

        public byte[] Read(int timeoutMs)
        {
            if (_closed) return null;
            HidNative.ResetEvent(_evt);
            HidNative.OVERLAPPED ov = new HidNative.OVERLAPPED();
            ov.hEvent = _evt;
            byte[] buf = new byte[_inputLen];
            int read = 0;
            bool ok = HidNative.ReadFile(_handle, buf, _inputLen, out read, ref ov);
            if (!ok)
            {
                int err = Marshal.GetLastWin32Error();
                if (err != HidNative.ERROR_IO_PENDING) return null;
                if (HidNative.WaitForSingleObject(_evt, (uint)timeoutMs) != 0)
                {
                    // Finish the cancelled read before the next one starts. Leaving it
                    // pending makes the next ReadFile fail, which showed up as a device
                    // that was clearly in use but reported as asleep.
                    HidNative.CancelIoEx(_handle, ref ov);
                    HidNative.GetOverlappedResult(_handle, ref ov, out read, true);
                    return null;
                }
                if (!HidNative.GetOverlappedResult(_handle, ref ov, out read, false)) return null;
            }
            if (read <= 0) return null;
            byte[] res = new byte[read];
            Array.Copy(buf, res, res.Length);
            return res;
        }

        /// <summary>
        /// Arms an input report before sending the output report. Some receivers,
        /// notably the EWEADN X87 dongle, only deliver a reply to a read that was
        /// already pending when the command is written.
        /// </summary>
        public byte[] WriteWithPendingRead(byte[] report, int timeoutMs)
        {
            return WriteWithPendingRead(report, timeoutMs, null);
        }

        /// <summary>
        /// Repeatedly reads input reports after one command until a report is
        /// accepted. This keeps unrelated notifications or late replies from
        /// consuming the command's response window.
        /// </summary>
        public byte[] WriteWithPendingRead(byte[] report, int timeoutMs, Func<byte[], bool> accept)
        {
            if (_closed || report == null || _inputLen <= 0 || _outputLen <= 0) return null;

            byte[] output = new byte[_outputLen];
            Array.Copy(report, output, Math.Min(report.Length, output.Length));

            Stopwatch clock = Stopwatch.StartNew();
            byte[] first = WriteWithPendingReadCore(output, timeoutMs);
            if (first == null) return null;
            if (accept == null || accept(first)) return first;

            while (true)
            {
                int remaining = timeoutMs - (int)clock.ElapsedMilliseconds;
                if (remaining <= 0) return null;

                byte[] next = Read(Math.Min(remaining, 250));
                if (next == null) return null;
                if (accept(next)) return next;
            }
        }

        private byte[] WriteWithPendingReadCore(byte[] output, int timeoutMs)
        {
            byte[] input = new byte[_inputLen];

            IntPtr readEvent = HidNative.CreateEvent(IntPtr.Zero, true, false, IntPtr.Zero);
            IntPtr writeEvent = HidNative.CreateEvent(IntPtr.Zero, true, false, IntPtr.Zero);
            if (readEvent == IntPtr.Zero || writeEvent == IntPtr.Zero)
            {
                if (readEvent != IntPtr.Zero) HidNative.CloseHandle(readEvent);
                if (writeEvent != IntPtr.Zero) HidNative.CloseHandle(writeEvent);
                return null;
            }

            HidNative.OVERLAPPED readOv = new HidNative.OVERLAPPED();
            HidNative.OVERLAPPED writeOv = new HidNative.OVERLAPPED();
            readOv.hEvent = readEvent;
            writeOv.hEvent = writeEvent;

            int read = 0;
            int written = 0;
            bool readPending = false;
            bool readDone = false;
            bool writePending = false;
            bool writeDone = false;

            try
            {
                bool readOk = HidNative.ReadFile(_handle, input, input.Length, out read, ref readOv);
                if (!readOk)
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error != HidNative.ERROR_IO_PENDING) return null;
                    readPending = true;
                }
                else
                {
                    readDone = true;
                }

                bool writeOk = HidNative.WriteFile(_handle, output, output.Length, out written, ref writeOv);
                if (!writeOk)
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error != HidNative.ERROR_IO_PENDING) return null;
                    writePending = true;
                }
                else
                {
                    writeDone = true;
                }

                if (readPending)
                {
                    if (HidNative.WaitForSingleObject(readEvent, (uint)Math.Max(1, timeoutMs)) != 0)
                        return null;
                    if (!HidNative.GetOverlappedResult(_handle, ref readOv, out read, false)) return null;
                    readDone = true;
                }

                if (writePending)
                {
                    if (HidNative.WaitForSingleObject(writeEvent, 250) == 0)
                    {
                        if (HidNative.GetOverlappedResult(_handle, ref writeOv, out written, false))
                            writeDone = true;
                    }
                }

                if (!readDone || read <= 0) return null;
                byte[] result = new byte[read];
                Array.Copy(input, result, result.Length);
                return result;
            }
            finally
            {
                if (readPending && !readDone)
                {
                    HidNative.CancelIoEx(_handle, ref readOv);
                    HidNative.GetOverlappedResult(_handle, ref readOv, out read, true);
                }
                if (writePending && !writeDone)
                {
                    HidNative.CancelIoEx(_handle, ref writeOv);
                    HidNative.GetOverlappedResult(_handle, ref writeOv, out written, true);
                }

                HidNative.CloseHandle(readEvent);
                HidNative.CloseHandle(writeEvent);
                GC.KeepAlive(readOv);
                GC.KeepAlive(writeOv);
            }
        }

        public void Flush(int idleMs)
        {
            for (int i = 0; i < 32; i++)
            {
                if (Read(idleMs) == null) break;
            }
        }

        public void Dispose()
        {
            if (_closed) return;
            _closed = true;
            if (_evt != IntPtr.Zero) { HidNative.CloseHandle(_evt); _evt = IntPtr.Zero; }
            if (_handle != IntPtr.Zero && _handle != new IntPtr(-1)) { HidNative.CloseHandle(_handle); }
            _handle = IntPtr.Zero;
        }
    }
}
