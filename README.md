<p align="center">
  <img src="docs/icon.png" width="112" alt="Voltide">
</p>

<h1 align="center">Voltide</h1>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-000000?logo=windows&logoColor=white" alt="Platform">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4" alt=".NET">
  <img src="https://img.shields.io/badge/size-8.3%20MB-74dd7c" alt="Size">
  <img src="https://img.shields.io/badge/license-MIT-74dd7c" alt="License">
</p>

一款轻量的 Windows 托盘工具，在一块面板中显示 2.4G 无线外设（键盘、鼠标、耳机、手柄）的电量，无需安装任何厂商软件。

目前内置 25 个品牌的适配。这是作者与贡献者手头拥有的设备，而非工具的能力边界：适配层被设计成「支持一个新品牌 = 新增一个独立的类」。

![Voltide 面板](docs/panel.png)

*三台设备：89% 放电中、47% 中等电量，以及一台休眠设备保留着最后一次读数。*

![Voltide 四台设备](docs/panel-4-devices.png)

*四台设备——超过三台时，卡片行可用鼠标滚轮横向翻阅。*

若你使用的设备尚未被支持，可以通过 Issue 提出。作者也欢迎借用设备进行实测，并据此补充对应型号的适配。

## 功能

- **一块面板容纳全部设备。** 卡片自动排布并居中；设备接入即出现。超过三台时，卡片行可用鼠标滚轮横向翻阅，两侧有渐隐的暗角作为过渡。
- **液面指示。** 闪电随电量注满，面板打开时有缓慢的波动。
- **三档配色。** 50% 及以上为绿色，20% 至 49% 为黄色，20% 以下为红色。百分比与液面同步变色。
- **准确的休眠状态。** 曾经上报过的设备在休眠时保留最后一次读数并变暗——一台睡着的鼠标仍然能提供信息。尚未拿到读数的设备排在末尾一组，同样变暗且不绘制液面，避免把缓存值误认成实测值。
- **可调刷新间隔。** 面板打开时可选 15 秒、30 秒或 90 秒，设置会被保存并在下次启动时恢复。
- **托盘集成。** 左键打开面板，右键菜单列出每台设备及其当前电量。
- **开机自启。** 可选，在托盘菜单中切换。
- **单文件发布。** 8.3 MB，无安装程序，除 Windows 自带的 .NET Framework 外无其他依赖。

## 当前已支持

以下设备均已在真实硬件上验证。它们代表作者与贡献者手头拥有的设备，而非架构所能覆盖的上限。

| 品牌 | 设备 | 匹配 | 协议 |
|---|---|---|---|
| 罗技 Logitech | G304 / GPW3 / M750M / G102 / Unifying | VID `046D` | HID++ 2.0 |
| 迈丛 MCHOSE | K99 v2、G75 Pro | `3554:FA09` | 20 字节帧 |
| 迈丛 MCHOSE | K7 V2 Ultra+ | `3837:1014` | 64 字节 |
| 迈丛 MCHOSE | A5 V3 | VID `3837` | 65 字节 Feature |
| 迈丛 MCHOSE | A7 Ultra | `5253:1020`（接收器）/ `5253:0011`（有线） | 64 字节，0xFF01 |
| 迈丛 MCHOSE | Z75S | `258A:01BB` | 64 字节 Feature |
| 迈丛 MCHOSE | V9 Turbo+（耳机） | `3837:600A` | 64 字节，0xFF90 |
| 迈丛 MCHOSE | V7 Pro | `3837:101D` | 64 字节 report 0x4D，命令 0x0900 |
| 迈丛 MCHOSE | G87 V3（键盘） | `3837:1015` | 64 字节 report 0x4D，命令 0x0900 |
| 迈丛 MCHOSE | G98 V2（键盘） | `41E4:2004` | 20 字节帧，与 K99 同协议，仅 USB 身份不同 |
| 达尔优 DAREU | A950 AIR V2 | `260D:1175` | 64 字节，0xFF02 |
| 达尔优 DAREU | A950（2.4G 接收器） | `260D:1074` | 17 字节，命令 0xFF02 / 回传 0xFF01 |
| 达尔优 DAREU | A950（有线 USB） | `260D:1084` | 与 2.4G 接收器同一套 17 字节帧 |
| 达尔优 DAREU | A950（蓝牙 BLE） | `25A7:FA6C` | 无厂商通道，只读系统电量属性（估算值） |
| 雷柏 Rapoo | VT3S | `24AE:1411` | 19 字节，0xFF00 |
| 雷柏 Rapoo | VT9 | `24AE:1414`（接收器）/ `24AE:4614`（有线） | 19 字节，0xFF00，被动上报约 3 秒一帧 |
| 雷柏 Rapoo | MK 系列组合接收器 | `24AE:1464` | 19 字节，0xFF00；型号不可知，显示为 Mouse |
| EWEADN | S9 Pro | `372E:103D` | 64 字节 Feature，0xFF00 |
| EWEADN | A5 Pro | `258A:0138`（接收器）/ `258A:0136`（有线） | 520 字节 Feature，0xFF02 |
| EWEADN | X87 | `0C45:FEFE` | 33 字节，0xFF60 |
| ATK | A9 Air 大师+（鼠标） | `373B:1278` | 17 字节，和校验 0x4D |
| ATK | N9 V2 Ultimate（耳机） | `373B:1262` | 64 字节，report 0x55 |
| ATK | V75（键盘） | `320F:5088` | 64 字节，report 0x04，col04 |
| ATK | 烈空 F1 Extreme | `373B:1031` | 17 字节，和校验 0x4D |
| ATK | X1 Ultimate | `373B:101B` / `373B:11A7` / `373B:103D` | 17 字节，和校验 0x4D |
| VXE | R1 | `373B:10C9` | 17 字节，0xFF02 |
| XIBERIA 西伯利亚 | T7 / T7 GT（耳机） | `36F9:F008` | 0xFF00 |
| CROCIRIS | X7 | `36F9:AA20` | 65 字节，0xFF0A |
| 索尼 SONY | DualSense（PS5）/ DualSense Edge | `054C:0CE6` / `054C:0DF2` | USB Report `0x01`，蓝牙 `0x31` |
| 索尼 SONY | INZONE H5（耳机） | `054C:0EBF` | 64 字节，0xFF00 |
| 华硕 ROG | AZOTH EXTREME（夜魔 Extreme） | `0B05:1ACE` | 64 字节帧；Omni 键鼠分离（实验性） |
| 华硕 ROG | Delta II、Pelta | VID `0B05` | 64 字节，0xFF00 |
| 泰度 TAIDU | TSG809 | VID `A8A5` | 厂商自定义 |
| IMECOO | P1 | `3554:FB34` | 17 字节 |
| Xbox | Series X\|S、8BitDo 等 XInput 手柄 | 槽位 0–3 | 四档电量 |
| 雷蛇 Razer | 毒蝰、炼狱蝰蛇、巴塞利斯蛇等 24 款无线鼠标 | VID `1532` | 91 字节 Feature |
| 雷蛇 Razer | 旋风黑鲨 V2 专业版 | `1532:0555` | 64 字节音频通道 |
| KEYCHRON | M6（M6-A3） | `3434:D03F` | 64 字节 Feature，0x008C |
| SteelSeries | Arctis Nova Pro X / Nova Pro | `1038:12E0` / `1038:12E5` | 64 字节 Feature |
| AUSDOM | G03 Ultra | VID `363C` | Feature 65 字节，0xFF9F / 0xFF9E |
| VALKYRIE 瓦尔基里 | VK M3 | `249A:5C2F` | 33 字节 Info 应答 |
| XINMENG 新盟 | M87（2.4G 键盘） | `05AC:024F`（伪装）→ 校验 `0C45:8006` | 0xFF60 厂商集合 |
| AULA 狼蛛 | SC580se | `248D:5B5F` | 65 字节，0xFF00 |
| VGN | V98 Pro | `320F:5088`（2.4G）/ `320F:5055`（有线） | 64 字节；与 ATK V75 共用 PID，靠 UsagePage 区分 |
| LEADJOY | Saber Plus | `4131:3519` | 0xFF80 厂商集合 |
| FLYDIGI 飞智 | Vader 5 Pro | `37D7:2401` | 0xFF80 厂商集合 |
| ZOWIE | EC2-DW | `04A5:800A` / `04A5:800D` | 64 字节 Feature |

> **致谢**
>
> 下列设备的协议由社区贡献者在真实硬件上逆向、验证并提交，没有他们 Voltide 不可能覆盖到这些品牌：
>
> [@yiwluoq](https://github.com/yiwluoq)（ATK A9 Air）、[@Mor16rty](https://github.com/Mor16rty)（IMECOO、Xbox）、
> [@whitzard0421](https://github.com/whitzard0421)（K7 V2 Ultra+）、[@koobzx](https://github.com/koobzx)（A5 V3）、
> [@ptaritsu](https://github.com/ptaritsu)（TAIDU）、[@Cantrarella](https://github.com/Cantrarella)（ROG Delta II / Pelta）、
> [@RealRayTan](https://github.com/RealRayTan)（Sony DualSense）、
> [@Yim-7](https://github.com/Yim-7)（XIBERIA T7、CROCIRIS X7）、
> [@CLR0512](https://github.com/CLR0512)（VXE R1）、
> [@waitter-01](https://github.com/waitter-01)（MCHOSE V9 Turbo+、DAREU A950 AIR V2）、
> [@HSOTrany80](https://github.com/HSOTrany80)（MCHOSE A7 Ultra）、
> [@study-yang](https://github.com/study-yang)（EWEADN S9 Pro）、
> [@yuanmie](https://github.com/yuanmie)（EWEADN A5 Pro、MCHOSE Z75S）、
> [@LinWeiLong](https://github.com/LinWeiLong)（雷柏 VT3S，以及 `HidNative` 重叠 I/O 的生命周期修复）、
> [@znc15](https://github.com/znc15)（ROG Omni 键鼠分离）、
> [@WeiqiaoCode](https://github.com/WeiqiaoCode)（修复切换刷新间隔时的崩溃）。
> [@likou123](https://github.com/likou123)（DAREU A950 三模：2.4G / 有线 / 蓝牙）。
>
>
> 2.1.6 新增设备的贡献者：
> [@SKI-NIGHT](https://github.com/SKI-NIGHT)（VGN V98 Pro、LEADJOY Saber Plus、SteelSeries Nova Pro、EWEADN A5 Pro 修复）、
> [@zqw66](https://github.com/zqw66)（MCHOSE G87 V3、雷柏组合接收器、FLYDIGI Vader 5 Pro）、
> [@Daieenbo](https://github.com/Daieenbo)（ZOWIE EC2-DW、SONY INZONE H5）、
> [@Tarrasques](https://github.com/Tarrasques)（AULA SC580se、EWEADN X87）、
> [@fushigi823](https://github.com/fushigi823)（KEYCHRON M6，附测试脚本与协议文档）、
> [@dynamicoder98](https://github.com/dynamicoder98)（VALKYRIE VK M3）、
> [@Fewfind](https://github.com/Fewfind)（ATK 烈空 F1 Extreme）、
> [@Miku-H](https://github.com/Miku-H)（MCHOSE V7 Pro）、
> [@bfzds](https://github.com/bfzds)（XINMENG M87，含接收器身份校验）、
> [@EshonT](https://github.com/EshonT)（ATK V75）、
> [@YU030X](https://github.com/YU030X)（ATK X1 Ultimate）、
> [@AliangHam](https://github.com/AliangHam)（AUSDOM G03 Ultra）、
> [@Hush-xv](https://github.com/Hush-xv)（雷柏 VT9 的实测数据，以评论形式补充在 #63 下）。
>
> 雷蛇与狼蛛协议的逆向由 B 站网友 木兮丶念旧 完成并分享，一并致谢。

### 如何添加新设备

若你的设备不在列表中，可以在不触碰界面的前提下完成扩展。每个品牌都是一个自包含的适配器：

```csharp
public interface IDeviceProvider
{
    string Name { get; }
    List<DeviceInfo> Discover(List<HidDeviceInfo> catalog);   // catalog 由 DeviceManager 统一枚举
    DeviceReading Read(DeviceInfo device); // 发送查询，解析回复
}
```

添加步骤：

1. 新建 `src/Providers/YourBrandProvider.cs`，实现 `IDeviceProvider`。
2. 在 `src/Core/DeviceManager.cs` 中与现有适配器一并注册。
3. 重新编译。

`Discover()` 会收到系统暴露的全部 HID 集合；`src/Interop/HidNative.cs` 提供枚举能力，`HidSession` 负责读写。现有适配器是复杂度递进的可参考样例，具体帧格式见[协议说明](#协议说明)。

若厂商协议未公开，可以通过抓包还原：运行官方工具，用 [USBPcap](https://desowin.org/usbpcap/) 记录 USB 流量，定位返回百分比的那一次请求。多数现有适配器都是这样写成的。

**欢迎为新增设备提交 Pull Request。** 请附上型号名称与承载电量的原始回复报文，以便核对。

## 使用方法

1. 从 [Releases](../../releases) 下载 `Voltide.exe`。
2. 运行。面板会打开一次，之后常驻托盘。
3. 左键点击托盘图标打开面板，右键查看设备列表。

无需安装、无后台服务、无需管理员权限。

![托盘菜单](docs/tray-menu.png)

*托盘菜单列出每台设备及其当前电量，并提供刷新间隔与开机自启开关。*

### 如何理解面板

| 显示状态 | 含义 |
|---|---|
| 彩色百分比 + 已填充的闪电 | 设备在线并正常上报 |
| `--` 与「无电量上报」 | 设备在线，但协议没有转发电量；卡片变暗、不绘制液面，位置在有读数设备之后 |
| `--` 与「设备休眠中」 | 设备处于休眠或不可达状态 |
| 灰色百分比 + 空的闪电 | 设备休眠；所示数值为最后一次读数 |

### 设置

- **刷新间隔** —— 面板底部的三个选项（`15s / 30s / 90s`），默认 90 秒。面板隐藏到托盘后，刷新放慢至 5 分钟。
- **开机自启** —— 托盘菜单中的开关。写入当前用户的启动项，无需提权。

## 系统要求

- Windows 10 1903 或更高版本，或 Windows 11
- .NET Framework 4.8（上述系统已内置）

## 构建

```powershell
# 编译（使用 Windows 自带的 C# 编译器）
powershell -ExecutionPolicy Bypass -File build.ps1

# 生成可分发的单文件版本
powershell -ExecutionPolicy Bypass -File pack.ps1 -Target dist
```

三款字体以清单资源的形式嵌入可执行文件，因此产物为单个文件。

## 协议说明

这些协议均非厂商公开。各帧格式已写在对应适配器的文件头注释中。

- **罗技** —— HID++ 2.0。特性 `0x1004` 的功能 1 返回百分比；老款接收器回退到特性 `0x1000`。
- **迈丛** —— 报告 `0x13` 上的 20 字节帧。命令 `0x4A`，第 5 字节为百分比，第 19 字节为前序字节的模 256 校验和。
- **ROG** —— 向接收器的厂商集合（用途页 `0xFF00`）写入 64 字节帧 `02 12 01`。回复的第 6 字节为百分比，第 10 字节为设备上配置的低电量阈值。
- **雷蛇** —— 91 字节 Feature 报告，VID `1532`。
- **DualSense** —— USB 走 Report `0x01`，蓝牙走 Report `0x31`，两者第 53 字节均为电量。

- **达尔优 A950** —— 17 字节帧。命令集合 `0xFF02`（Usage 2）只写 Feature，回传集合 `0xFF01`（Usage 0）只读中断 IN，两个集合按同一 `InstanceKey` 配对；第 6 字节为百分比（5% 一档），第 7 字节 `0` 放电 / `1` 充电中，校验 `sum(0..15) < 55 ? 85 - sum : 341 - sum`。有线 `260D:1084` 与 2.4G 接收器 `260D:1074` 共用同一套帧，只是身份与标签不同。
- **达尔优 A950（蓝牙）** —— BLE HID（HOGP `0x1812`）下只有标准鼠标/键盘/消费者集合，没有厂商集合，因此无法收发上面的 17 字节帧；电量只能读 Windows 缓存的设备属性 `{104EA319-6EE2-4701-BD47-8DDBF425BBE5}` 第 2 项。

有一处值得记录的陷阱：罗技 `0x1004` 的**功能 0** 返回的是电压而非电量——设备空闲时它恒定为 3.85 V，与真实电量无关。返回百分比的是功能 1（`0x1E`）。早期版本读取功能 0，这正是 Voltide 显示的数值与 G HUB 不一致的原因。

另一处：`0x1000` 与 `0x1004` 的状态字节语义不同，前者 bit0 表示充电、bit1 表示外接电源，后者 bit0 表示是否接电。统一按 bit0 判断即可覆盖两种情况，早期按 bit1 判断会让 G304 在有线连接时误报「充电中」。

## 已知限制

- 从未上报过电量的设备在休眠时无法被查询唤醒，将显示 `--`，直至被使用。
- **ROG Omni 键鼠分离为实验性功能**：已实现配对表读取与按报告 ID 分通道查询，贡献者在 Strix Scope II 96 Wireless + Harpe Ace 上验证过（100% / 3%）。若接收器配对表无应答，会回退到只读键盘通道；覆盖的鼠标型号仍有待补充。
- 共享同一接收器的无线设备通过接收器上报，而非各自独立上报。
- 同品牌但不同型号的设备会被识别为现有型号。适配层目前按厂商与接口特征匹配，尚未区分具体型号。
- 迈丛与狼蛛共用 USB 标识（`3554:FA09`）。目前仅适配迈丛的查询协议，狼蛛键盘可能被识别为迈丛型号，读数也可能不正确。两者需要通过监听设备主动上报来区分，尚未实现。
- 迈丛 K99 v2 与 G75 Pro 共用 `3554:FA09`，且固件不提供可区分的型号字段，因此 G75 Pro 会显示为 K99 v2。
- ATK A9 Air 大师+ 与 F1 V3 Ultimate+ 共用 `373B:1278`，现有协议无法区分两者，统一显示为 A9 Air。
- XInput 手柄只能读到**四档**电量（满 100% / 中 50% / 低 20% / 空 5%），不是精确百分比。卡片详情会标注 `XInput 四档`，避免误读为实测值。
- 达尔优 A950 的蓝牙链路**没有充电位**：电量取的是系统缓存值，且是估算——插上数据线会瞬跳到 100%，拔线后逐档回落（95 → 85 → 80 → 75 → 65 → 真实值）。因此蓝牙卡片的详情写作 `BT（估算）`，充电状态显示未知；需要精确读数与充电状态请用 2.4G 接收器或有线。
- 同一只 A950 可能同时被三条链路认领（接收器插着、蓝牙连着、又插了数据线），而在蓝牙模式下接收器回的是缓存值。`DeviceManager.KeepOnePerDevice` 按 **有线 > 蓝牙 > 2.4G** 只保留一条，其它品牌不受影响。
- 蓝牙的认领条件是「HOGP 集合在 **且** 设备节点在」。切回 2.4G 后设备节点不会立刻消失，会带着最后一次读数残留；只判节点存在会读到过期值。

## 许可

MIT，详见 [LICENSE](LICENSE)。

设计与开发：[Joko](https://github.com/sdparklab)。