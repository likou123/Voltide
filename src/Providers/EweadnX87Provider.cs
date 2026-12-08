using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using Voltide.Core;
using Voltide.Interop;

namespace Voltide.Providers
{
    /// <summary>
    /// EWEADN (前行者) classic X87 keyboard on the 2.4G receiver.
    ///
    /// The receiver exposes a 33-byte HID report on 0C45:FEFE, usage page 0xFF60,
    /// usage 0x61. The report ID byte is zero; the protocol frame is 32 bytes:
    ///
    ///   request : AA cmd len addr-lo addr-hi 00 last 00 data...
    ///   response: 55 cmd len addr-lo addr-hi 00 00 data...
    ///
    /// Battery is in GET_DEVICE_INFO (0x10), response data[17] = percent and
    /// data[18] = charge status. The shared receiver also serves other keyboards,
    /// so the identity is checked as manufacturer:product = 2:5 before the
    /// device is exposed. Only read commands are sent; lighting and key maps are
    /// never modified.
    /// </summary>
    public class EweadnX87Provider : IDeviceProvider
    {
        private const ushort EweadnVid = 0x0C45;
        private const ushort X87ReceiverPid = 0xFEFE;
        private const ushort VendorPage = 0xFF60;
        private const ushort VendorUsage = 0x0061;
        private const int ReportLength = 33;
        private const int FrameLength = 32;

        private const byte RequestMagic = 0xAA;
        private const byte ResponseMagic = 0x55;
        private const byte CmdDeviceInfo = 0x10;
        private const byte DeviceInfoLength = 0x18;
        private const int HeaderLength = 8;

        private const ushort X87Manufacturer = 2;
        private const ushort X87Product = 5;

        private readonly HashSet<string> _knownPaths =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private enum QueryStatus
        {
            Answered,
            WrongModel,
            Unavailable
        }

        private sealed class X87Device : DeviceInfo
        {
            public DeviceReading InitialReading;
        }

        private sealed class X87Identity
        {
            public ushort Manufacturer;
            public ushort Product;
            public byte WorkMode;
            public byte Battery;
            public byte ChargeStatus;
        }

        public string Name { get { return "EWEADN X87 HID"; } }

        public List<DeviceInfo> Discover(List<HidDeviceInfo> catalog)
        {
            List<DeviceInfo> found = new List<DeviceInfo>();
            if (catalog == null) return found;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (HidDeviceInfo h in catalog)
            {
                if (h == null || string.IsNullOrEmpty(h.Path) || !seen.Add(h.Path)) continue;
                if (h.VendorId != EweadnVid || h.ProductId != X87ReceiverPid) continue;
                if (h.UsagePage != VendorPage || h.Usage != VendorUsage) continue;
                if (h.InputReportLength != ReportLength || h.OutputReportLength != ReportLength) continue;

                bool known = _knownPaths.Contains(h.Path);
                X87Identity identity;
                DeviceReading reading;
                QueryStatus status = Query(h, out identity, out reading);

                if (status == QueryStatus.WrongModel)
                {
                    _knownPaths.Remove(h.Path);
                    continue;
                }

                if (status == QueryStatus.Answered)
                {
                    if (identity == null ||
                        identity.Manufacturer != X87Manufacturer ||
                        identity.Product != X87Product)
                    {
                        _knownPaths.Remove(h.Path);
                        continue;
                    }
                    _knownPaths.Add(h.Path);
                }
                else if (!known)
                {
                    // A sleeping shared receiver cannot be identified safely on
                    // first sight. Once a path is proven to be X87, keep it on
                    // screen while it sleeps so the last value remains available.
                    continue;
                }

                X87Device device = new X87Device();
                device.Id = "eweadn-x87-" + h.Path;
                device.Brand = "EWEADN";
                device.Model = "X87";
                device.Name = "前行者 X87";
                device.ShortModel = "X87";
                device.Kind = DeviceKind.Keyboard;
                device.VendorId = h.VendorId;
                device.ProductId = h.ProductId;
                device.HidPath = h.Path;
                device.ProviderName = Name;
                device.InitialReading = reading;
                found.Add(device);
            }

            return found;
        }

        public DeviceReading Read(DeviceInfo device)
        {
            X87Device x87 = device as X87Device;
            if (x87 != null && x87.InitialReading != null) return x87.InitialReading;

            DeviceReading reading;
            X87Identity identity;
            QueryStatus status = Query(
                new HidDeviceInfo
                {
                    Path = device == null ? null : device.HidPath,
                    InputReportLength = ReportLength,
                    OutputReportLength = ReportLength
                },
                out identity,
                out reading);

            if (status == QueryStatus.WrongModel)
            {
                reading.Error = "接收器返回的设备不是 EWEADN X87";
                reading.Sleeping = false;
            }
            return reading;
        }

        private QueryStatus Query(HidDeviceInfo hid, out X87Identity identity, out DeviceReading reading)
        {
            identity = null;
            reading = new DeviceReading();
            reading.UpdatedAt = DateTime.Now;
            reading.Level = BatteryLevel.Unknown;
            reading.ChargingKnown = false;
            reading.Detail = "2.4G · X87";

            if (hid == null || string.IsNullOrEmpty(hid.Path))
            {
                reading.Sleeping = true;
                reading.Error = "未找到 X87 接收器";
                return QueryStatus.Unavailable;
            }

            try
            {
                if (IsEhubRunning())
                {
                    // E-HUB owns the keyboard command session while its device
                    // page is open. Its replies are broadcast to read-only
                    // handles, so prefer listening before sending commands.
                    using (HidSession passive = new HidSession(hid.Path, ReportLength, ReportLength, true))
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            byte[] response = passive.Read(150);
                            X87Identity parsed;
                            DeviceReading parsedReading;
                            if (TryParseDeviceInfo(response, out parsed, out parsedReading))
                            {
                                identity = parsed;
                                reading = parsedReading;
                                if (parsed.Manufacturer != X87Manufacturer ||
                                    parsed.Product != X87Product)
                                    return QueryStatus.WrongModel;
                                return QueryStatus.Answered;
                            }
                        }
                    }
                }

                using (HidSession session = new HidSession(hid.Path, ReportLength, ReportLength))
                {
                    session.Flush(10);

                    // The vendor client cycles these three frames while waking the
                    // keyboard. Chunk 0 carries the battery fields.
                    byte[][] requests = new byte[][]
                    {
                        BuildRequest(DeviceInfoLength, 0x0000, false, 0),
                        BuildRequest(DeviceInfoLength, 0x0018, false, 0),
                        BuildRequest(0x08, 0x0030, true, 1)
                    };

                    for (int cycle = 0; cycle < 2; cycle++)
                    {
                        for (int i = 0; i < requests.Length; i++)
                        {
                            byte[] response = null;
                            int attempts = i == 0 ? 3 : 1;
                            for (int attempt = 0; attempt < attempts && response == null; attempt++)
                            {
                                response = session.WriteWithPendingRead(
                                    requests[i],
                                    500,
                                    delegate(byte[] report)
                                    {
                                        return IsResponseFor(report, CmdDeviceInfo, (ushort)(i == 0 ? 0x0000 : i == 1 ? 0x0018 : 0x0030));
                                    });
                            }

                            if (i == 0 && response != null)
                            {
                                X87Identity parsed;
                                DeviceReading parsedReading;
                                if (TryParseDeviceInfo(response, out parsed, out parsedReading))
                                {
                                    identity = parsed;
                                    reading = parsedReading;
                                    if (parsed.Manufacturer != X87Manufacturer ||
                                        parsed.Product != X87Product)
                                        return QueryStatus.WrongModel;

                                    return QueryStatus.Answered;
                                }
                                response = null;
                            }

                            Thread.Sleep(50);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reading.Error = ex.Message;
            }

            reading.Sleeping = true;
            if (string.IsNullOrEmpty(reading.Error)) reading.Error = "键盘休眠或未应答";
            return QueryStatus.Unavailable;
        }

        private static bool IsEhubRunning()
        {
            try
            {
                Process[] processes = Process.GetProcessesByName("eweadn-hub-desktop");
                bool running = processes.Length > 0;
                foreach (Process process in processes) process.Dispose();
                return running;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsResponseFor(byte[] report, byte command, ushort address)
        {
            int offset = report != null && report.Length > 1 && report[0] == 0 && report[1] == ResponseMagic
                ? 1
                : 0;
            return report != null &&
                   report.Length >= offset + 5 &&
                   report[offset] == ResponseMagic &&
                   report[offset + 1] == command &&
                   report[offset + 3] == (byte)(address & 0xFF) &&
                   report[offset + 4] == (byte)(address >> 8);
        }

        private static byte[] BuildRequest(byte length, ushort address, bool last, byte data)
        {
            byte[] frame = new byte[FrameLength];
            frame[0] = RequestMagic;
            frame[1] = CmdDeviceInfo;
            frame[2] = length;
            frame[3] = (byte)(address & 0xFF);
            frame[4] = (byte)(address >> 8);
            frame[6] = (byte)(last ? 1 : 0);
            if (data != 0) frame[8] = data;

            byte[] report = new byte[ReportLength];
            report[0] = 0; // HID report ID for an unnumbered report.
            Array.Copy(frame, 0, report, 1, frame.Length);
            return report;
        }

        private static bool TryParseDeviceInfo(byte[] report, out X87Identity identity, out DeviceReading reading)
        {
            identity = null;
            reading = null;
            if (report == null || report.Length < 27) return false;

            int offset = report[0] == ResponseMagic
                ? 0
                : (report[0] == 0 && report.Length > 1 && report[1] == ResponseMagic ? 1 : -1);
            if (offset < 0 || report.Length - offset < 27) return false;
            if (report[offset + 1] != CmdDeviceInfo || report[offset + 2] != DeviceInfoLength) return false;
            if (report[offset + 3] != 0x00 || report[offset + 4] != 0x00) return false;

            int data = offset + HeaderLength;
            byte battery = report[data + 17];
            if (battery > 100) return false;

            identity = new X87Identity();
            identity.Manufacturer = (ushort)(report[data + 12] | (report[data + 13] << 8));
            identity.Product = (ushort)(report[data + 14] | (report[data + 15] << 8));
            identity.WorkMode = report[data + 16];
            identity.Battery = battery;
            identity.ChargeStatus = report[data + 18];

            reading = new DeviceReading();
            reading.UpdatedAt = DateTime.Now;
            reading.Percent = battery;
            reading.Level = BatteryMath.FromPercent(battery);
            reading.Online = true;
            reading.Detail = identity.WorkMode == 2 ? "2.4G · X87" : "X87";
            reading.Raw = ToHex(report);

            byte charge = identity.ChargeStatus;
            if (charge <= 2)
            {
                reading.ChargingKnown = true;
                reading.Charging = charge == 1;
                reading.Full = charge == 2 || battery == 100;
            }
            else if ((charge & 0x80) != 0)
            {
                // Older X87 firmware reports charging in bit 7.
                reading.ChargingKnown = true;
                reading.Charging = true;
                reading.Full = battery == 100;
            }
            else
            {
                reading.ChargingKnown = false;
                reading.Full = battery == 100;
            }

            return true;
        }

        private static string ToHex(byte[] report)
        {
            StringBuilder text = new StringBuilder(report.Length * 3);
            for (int i = 0; i < report.Length; i++)
            {
                if (i != 0) text.Append(' ');
                text.Append(report[i].ToString("X2"));
            }
            return text.ToString();
        }
    }
}