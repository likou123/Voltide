using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Voltide.Core;
using Voltide.Interop;

namespace Voltide.Providers
{
    /// <summary>
    /// Xbox-compatible gamepads, read through XInput instead of a HID frame.
    ///
    /// A pad in Xbox mode does not expose a vendor HID collection at all: Windows
    /// binds it to the Xbox Gaming Device driver and the only public way in is
    /// XInput. There is no report to build and no dongle to wake, so this adapter
    /// looks nothing like the mouse ones — Discover() ignores the HID catalog and
    /// walks the four XInput slots instead.
    ///
    /// The catch is resolution. XInputGetBatteryInformation returns a step, not a
    /// percentage:
    ///
    ///     BatteryType  0 disconnected, 1 wired, 2 alkaline, 3 NiMH
    ///     BatteryLevel 0 empty, 1 low, 2 medium, 3 full
    ///
    /// The rest of this app is built around a percentage (card, liquid, tray row),
    /// so each step is shown as the middle of its band and Detail() says so:
    ///
    ///     full -> 100, medium -> 50, low -> 20, empty -> 5
    ///
    /// Treat the number as a four-notch gauge, not a measurement. A wired pad
    /// reports type 1 and is shown as 100% charging, which is what it is.
    ///
    /// Verified on 8BitDo Ultimate 3E Xbox (VID 2DC8 / PID 202F, 2.4G): type 3,
    /// level 2 while the cell was half charged.
    /// </summary>
    public class XInputProvider : IDeviceProvider
    {
        private const int MaxSlots = 4;

        /// <summary>飞智接收器：XInput 只会回「有线 / 满」，真实电量走 FlydigiProvider。</summary>
        private const ushort FlydigiVid = 0x37D7;

        public string Name { get { return "XInput"; } }

        public List<DeviceInfo> Discover(List<HidDeviceInfo> catalog)
        {
            List<DeviceInfo> found = new List<DeviceInfo>();

            for (int slot = 0; slot < MaxSlots; slot++)
            {
                if (!XInputNative.Connected(slot)) continue;

                // 有专用 HID 适配的手柄，跳过 XInput 卡，避免同一台设备出现两张。
                // 飞智的接收器只会对 XInput 回「有线 / 满」，真实电量由 FlydigiProvider
                // 从厂商报文读取；LEADJOY 同理（LeadjoyProvider 自己认领）。
                ushort vid, pid;
                if (XInputNative.Ids(slot, out vid, out pid) &&
                    (LeadjoyProvider.Owns(vid, pid) || vid == FlydigiVid))
                {
                    continue;
                }

                DeviceInfo d = new DeviceInfo();
                d.Id = "xinput-" + slot;
                d.Brand = "XBOX";
                d.Model = "CONTROLLER";
                d.ShortModel = "XBOX " + (slot + 1);
                d.Name = "Xbox 手柄";
                d.Kind = DeviceKind.Other;

                // No HID handle exists for this device; the slot number is the
                // address. Encoded here so Read() stays stateless.
                d.HidPath = "@xinput:" + slot;
                d.ProviderName = Name;
                found.Add(d);
            }

            return found;
        }

        public DeviceReading Read(DeviceInfo device)
        {
            DeviceReading r = new DeviceReading();
            r.UpdatedAt = DateTime.Now;
            r.Online = false;
            r.Level = BatteryLevel.Unknown;

            int slot = SlotOf(device);
            if (slot < 0)
            {
                r.Error = "手柄编号无效";
                return r;
            }

            if (!XInputNative.Connected(slot))
            {
                r.Sleeping = true;
                r.Error = "设备休眠";
                return r;
            }

            XInputNative.BatteryInfo info;
            if (!XInputNative.Battery(slot, out info))
            {
                r.Online = true;
                r.Error = "读数失败";
                return r;
            }

            r.Online = true;

            if (info.BatteryType == 1)
            {
                // Wired: the pad runs off the cable. XInput has no charge flag,
                // and a cable is the closest thing to one.
                r.Percent = 100;
                r.Level = BatteryLevel.Full;
                r.Charging = true;
                r.Detail = "XInput 有线";
                r.Raw = "type=1 level=" + info.BatteryLevel;
                return r;
            }

            int? percent = PercentFor(info.BatteryLevel);
            if (!percent.HasValue)
            {
                r.Error = "读数异常";
                r.Raw = "type=" + info.BatteryType + " level=" + info.BatteryLevel;
                return r;
            }

            r.Percent = percent;
            r.Level = BatteryMath.FromPercent(percent.Value);
            r.Detail = "XInput 四档";
            r.Raw = "type=" + info.BatteryType + " level=" + info.BatteryLevel;
            return r;
        }

        private static int SlotOf(DeviceInfo device)
        {
            string path = device.HidPath;
            if (path == null) return -1;
            const string prefix = "@xinput:";
            if (path.Length <= prefix.Length) return -1;
            if (!path.StartsWith(prefix, StringComparison.Ordinal)) return -1;

            int slot;
            if (!int.TryParse(path.Substring(prefix.Length), out slot)) return -1;
            if (slot < 0 || slot >= MaxSlots) return -1;
            return slot;
        }

        /// <summary>
        /// Middle of each band. XInput refuses to be more precise than this, and
        /// rounding up would make a half-full pad read as nearly full.
        /// </summary>
        private static int? PercentFor(byte level)
        {
            if (level == 3) return 100;
            if (level == 2) return 50;
            if (level == 1) return 20;
            if (level == 0) return 5;
            return null;
        }
    }

    /// <summary>
    /// XInput1_4 ships with Windows 10+; 1_3 covers 8 and 8.1. Both are probed at
    /// call time rather than at load, so a machine without either simply reports
    /// no gamepads instead of failing to start the app.
    /// </summary>
    internal static class XInputNative
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct BatteryInfo
        {
            public byte BatteryType;
            public byte BatteryLevel;
        }

        [DllImport("XInput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState14(uint index, byte[] state);

        [DllImport("XInput1_3.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState13(uint index, byte[] state);

        [DllImport("XInput1_4.dll", EntryPoint = "XInputGetBatteryInformation")]
        private static extern uint GetBattery14(uint index, byte devType, out BatteryInfo info);

        [DllImport("XInput1_3.dll", EntryPoint = "XInputGetBatteryInformation")]
        private static extern uint GetBattery13(uint index, byte devType, out BatteryInfo info);

        // 通过序号 108 调用未公开的 XInputGetCapabilitiesEx。
        // 返回结构前 20 字节是 XINPUT_CAPABILITIES，随后依次是 VID、PID 和版本号。
        [DllImport("XInput1_4.dll", EntryPoint = "#108")]
        private static extern uint GetCapabilitiesEx14(uint one, uint index, uint flags, byte[] caps);

        /// <summary>
        /// 读取 XInput 槽位对应设备的 VID/PID；接口不可用或调用失败时返回 false。
        /// 这是区分「真手柄」和「厂商接收器」的唯一手段——XInput 本身不给身份。
        /// </summary>
        internal static bool Ids(int slot, out ushort vid, out ushort pid)
        {
            vid = 0;
            pid = 0;
            byte[] caps = new byte[32];
            try
            {
                if (GetCapabilitiesEx14(1, (uint)slot, 0, caps) != 0) return false;
            }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }

            vid = BitConverter.ToUInt16(caps, 20);
            pid = BitConverter.ToUInt16(caps, 22);
            return true;
        }

        internal static bool Connected(int slot)
        {
            byte[] state = new byte[16];
            try
            {
                if (GetState14((uint)slot, state) == 0) return true;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }

            try
            {
                if (GetState13((uint)slot, state) == 0) return true;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }

            return false;
        }

        internal static bool Battery(int slot, out BatteryInfo info)
        {
            info = new BatteryInfo();
            BatteryInfo scratch;

            try
            {
                if (GetBattery14((uint)slot, 0, out scratch) == 0)
                {
                    info = scratch;
                    return true;
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }

            try
            {
                if (GetBattery13((uint)slot, 0, out scratch) == 0)
                {
                    info = scratch;
                    return true;
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }

            return false;
        }
    }
}
