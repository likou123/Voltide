// VK M3 系列 2.4G 鼠标（VK M3 Lite 等），在真实硬件 VID_249A/PID_5C2F 上验证。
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
    ///  Klever/KVK VK M3 系列鼠标的 33 字节 HID 协议。
    ///
    ///  设备以复合 USB 设备出现，同一 VID/PID 下有四个 HID 集合：
    ///    MI_01 Col01  usage 0001/0006  键盘
    ///    MI_01 Col02  usage 000C/0001  消费类
    ///    MI_00        usage 0001/0002  标准鼠标
    ///    MI_02        usage 0001/0000  厂商控制集合  <-- 只有它应答本协议
    ///  用 hid_open(vid, pid) 会打开枚举到的第一个集合（键盘），写返回 -1、
    ///  读抛错，表现为“设备不识别”。因此这里按 usage + MI_02 精确挑选。
    ///
    ///  查询（output report，33 字节，首字节为 report ID）：
    ///    00 10 00 00 00 00 ... 00
    ///    [1]   = 0x10  Info 命令
    ///    [32]  = checksum = sum(data[5..31]) &amp; 0xFF（全部为 0，所以是 0x00）
    ///    注意：不能把头部字节算进校验和；那会得到 0x10。
    ///
    ///  应答（同一 handle 读回，hidapi 会剥掉 report ID，HidSession 保留）：
    ///    00 10 00 01 0B 4D 32 32 30 84 01 11 01 01 64 00 00 ...
    ///    索引: 0  1  2  3  4  5  6  7  8  9 10 11 12 13 14 15 16
    ///    [5..8]  = "M220" 设备 ID
    ///    [13]    = 充电标志 ChargeFlagIndex = 13：非 0 充电中 / 0 放电中
    ///              （hidapi 剥 ID 后为 [12]，与 mist-m3 的 Session.ApplyInfo 一致）
    ///    [14]    = 电量百分比 PercentIndex = 14（0x64 = 100；hidapi 剥 ID 后为 [13]）
    ///
    ///  下列索引均按 HidSession 的原始缓冲区（含 report ID）计算，与类内常量
    ///  ChargeFlagIndex = 13 / PercentIndex = 14 的取值一致。
    ///  注意 [15]（hidapi 剥 ID 后为 [14]）不是充电标志：真机在 81% 放电状态下
    ///  连续读出 0x01，数分钟后同一电量又读出 0x00；它不能用于判断充放电，
    ///  类内也没有对应的充电标志常量。
    ///  MI_02 还会推送 0xC2 / 0xC0 状态通知，必须过滤到 [1] == 0x10 的应答。
    /// </summary>
    public class VkM3Provider : IDeviceProvider
    {
        private const ushort VendorId = 0x249A;
        private const ushort ProductId = 0x5C2F;
        private const ushort ControlUsagePage = 0x0001;
        private const ushort ControlUsage = 0x0000;
        private const ushort AltUsagePage = 0xFF01;
        private const ushort AltUsage = 0x0010;

        private const int ReportLength = 33;
        private const byte ReportId = 0x00;
        private const byte InfoCommand = 0x10;
        private const int PercentIndex = 14;      // 原始缓冲 [14]，hidapi 剥 ID 后为 [13]
        private const int ChargeFlagIndex = 13;   // 原始缓冲 [13]，hidapi 剥 ID 后为 [12]，充电状态

        private const int ReplyTimeoutMs = 1200;
        private const int ReadSliceMs = 60;
        private const int RetryCount = 3;

        private DeviceReading _last;

        public string Name { get { return "VK M3 HID"; } }

        public List<DeviceInfo> Discover(List<HidDeviceInfo> catalog)
        {
            List<DeviceInfo> found = new List<DeviceInfo>();
            if (catalog == null) return found;

            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            HidDeviceInfo control = null;

            foreach (HidDeviceInfo hid in catalog)
            {
                if (!IsControlCollection(hid)) continue;
                if (string.IsNullOrEmpty(hid.Path) || seen.ContainsKey(hid.Path)) continue;
                seen.Add(hid.Path, true);

                // Prefer the known control interface if several collections match.
                if (control == null || IsMi02(hid.Path)) control = hid;
            }

            if (control == null) return found;

            DeviceInfo device = new DeviceInfo();
            device.Id = "vkm3-" + control.VendorId.ToString("X4") + ":" + control.ProductId.ToString("X4");
            device.Brand = "VALKYRIE";
            device.Model = "VK M3";
            device.ShortModel = "M3";
            device.Name = "VK M3 系列鼠标";
            device.Kind = DeviceKind.Mouse;
            device.VendorId = control.VendorId;
            device.ProductId = control.ProductId;
            device.HidPath = control.Path;
            device.ProviderName = Name;
            found.Add(device);
            return found;
        }

        public DeviceReading Read(DeviceInfo device)
        {
            DeviceReading reading = new DeviceReading();
            reading.UpdatedAt = DateTime.Now;
            reading.Level = BatteryLevel.Unknown;

            if (device == null || device.VendorId != VendorId || device.ProductId != ProductId ||
                string.IsNullOrEmpty(device.HidPath))
            {
                reading.Error = "不支持的 VK-M3 设备";
                return reading;
            }

            try
            {
                byte[] query = CreateInfoRequest();
                using (HidSession session = new HidSession(device.HidPath, ReportLength, ReportLength))
                {
                    session.Flush(10);  // drop stale 0xC2 / 0xC0 notifications

                    byte[] reply = null;
                    for (int attempt = 0; attempt < RetryCount && reply == null; attempt++)
                    {
                        if (attempt > 0) Thread.Sleep(100);
                        if (!session.Write(query, 500))
                        {
                            reading.Error = "发送电量查询失败（设备被占用？）";
                            return reading;
                        }
                        reply = WaitForReply(session);
                    }

                    if (reply == null)
                    {
                        RestoreLast(reading);
                        reading.Sleeping = true;
                        reading.Error = "设备休眠";
                        return reading;
                    }

                    int percent;
                    bool charging;
                    if (!TryParse(reply, out percent, out charging))
                    {
                        reading.Raw = ToHex(reply);
                        reading.Error = "电量应答无效";
                        return reading;
                    }

                    reading.Percent = percent;
                    reading.Level = BatteryMath.FromPercent(percent);
                    reading.Charging = charging;
                    reading.ChargingKnown = true;
                    reading.Online = true;
                    reading.Detail = "2.4G";
                    reading.Raw = ToHex(reply);
                    _last = reading;
                    return reading;
                }
            }
            catch (Exception ex)
            {
                reading.Error = ex.Message;
            }

            return reading;
        }

        /// <summary>Internal so the parsing rules can be verified without hardware.</summary>
        internal static bool TryParse(byte[] report, out int percent, out bool charging)
        {
            percent = 0;
            charging = false;
            if (report == null || report.Length < ReportLength) return false;
            if (report[0] != ReportId || report[1] != InfoCommand) return false;

            int value = report[PercentIndex];
            if (value > 100) return false;

            percent = value;
            // 充电状态只看 [13]（hidapi 剥 ID 后的 [12]），与 mist-m3 的
            // Session.ApplyInfo 一致。[15] 在真实放电设备上也会变化，不能参与判断。
            charging = report[ChargeFlagIndex] != 0;
            return true;
        }

        internal static byte[] CreateInfoRequest()
        {
            byte[] request = new byte[ReportLength];
            request[0] = ReportId;
            request[1] = InfoCommand;
            int sum = 0;
            for (int i = 5; i <= 31; i++) sum += request[i];
            request[32] = (byte)(sum & 0xFF);
            return request;
        }

        private static byte[] WaitForReply(HidSession session)
        {
            Stopwatch timer = Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < ReplyTimeoutMs)
            {
                int remaining = ReplyTimeoutMs - (int)timer.ElapsedMilliseconds;
                byte[] report = session.Read(Math.Max(1, Math.Min(ReadSliceMs, remaining)));
                if (report == null) continue;

                int percent;
                bool charging;
                if (TryParse(report, out percent, out charging)) return report;
            }
            return null;
        }

        private static bool IsControlCollection(HidDeviceInfo hid)
        {
            if (hid == null || hid.VendorId != VendorId || hid.ProductId != ProductId) return false;
            bool usageMatch = (hid.UsagePage == ControlUsagePage && hid.Usage == ControlUsage) ||
                              (hid.UsagePage == AltUsagePage && hid.Usage == AltUsage);
            return usageMatch &&
                   hid.InputReportLength >= ReportLength &&
                   hid.OutputReportLength >= ReportLength;
        }

        private static bool IsMi02(string path)
        {
            return path != null && path.IndexOf("&mi_02&", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RestoreLast(DeviceReading reading)
        {
            if (_last == null || !_last.Percent.HasValue) return;
            reading.Percent = _last.Percent;
            reading.Level = _last.Level;
            reading.Raw = _last.Raw;
            // Deliberately do not copy Charging: the UI checks Charging before
            // Sleeping, so a stale "charging" flag would hide 设备休眠中.
            reading.Charging = false;
            reading.ChargingKnown = false;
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