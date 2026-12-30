# Kali Alive

一张会等你按下第一个键的 Windows 动态壁纸。

[下载 Windows x64 版](https://github.com/jackyzzh0099/Kali-Alive/releases/download/v1.1.0/Kali-Alive-v1.1.0-win-x64.zip) · [下载浏览器预览](https://github.com/jackyzzh0099/Kali-Alive/releases/download/v1.1.0/Kali-Alive-v1.1.0.html) · [版本与校验值](https://github.com/jackyzzh0099/Kali-Alive/releases/tag/v1.1.0)

![Kali Alive 桌面实拍，状态栏使用 DEMO 数据](docs/desktop.png)

*程序运行截图，左下角的 DEMO 表示硬件读数为演示值。Windows 版默认显示本机负载。*

## 按任意键，进入桌面

![等待按键的启动提示](docs/prompt.png)

1. 在 Windows 11 x64 上解压整个 ZIP，双击 `bin\KaliAlive.exe`。需要 .NET Framework 4.8 和 [Microsoft Edge WebView2 运行时](https://developer.microsoft.com/microsoft-edge/webview2/)。此版本未做代码签名。
2. 在黑色窗口按任意键。约 7.6 秒的动画结束后，画面会退到桌面图标后方。等待窗口可以切走，右键可打开菜单。显示的命令只是动画，不会执行。
3. 右键托盘里的青色 `>_`，可重播开场、观看彩蛋巡演、切换状态栏或退出。双击暂停或继续。退出后系统原壁纸重新可见。

**只想先看看动画？** 下载单文件 HTML，保存在本地后用 Edge 或 Chrome 打开。按 H 打开设置，B 重播开场，E 看巡演，F 全屏。纯浏览器版只显示浏览器能提供的信息，没有 Windows 登录等待页和托盘。

## 可以试试这些细节

- 鼠标移过红色骷髅，字符会在原来的格子里短暂变化。停止移动 0.3 秒后淡出。移到龙眼附近，眼睛会逐渐亮起。
- 看左侧的兔子、坦克和下方的小老鼠、卡车。白色龙标上的反光只沿笔画移动。
- 顶部是处理器、内存、显卡和时钟，底部是电量、运行时间和流量。右键托盘可以手选监控的显卡。

![鼠标经过时，部分红色字符在原位变化](docs/hover.png)

## v1.1.0　这台电脑上有几张显卡？

右键托盘的青色 `>_`，打开「监控显卡」。默认跟随显示输出，菜单里列出 Windows 检测到的显卡型号。选择具体型号后会记住这张卡。拔掉外接显卡时自动回退，接回后可点「重新检测」。这项设置只改变监控对象，不会切换显卡直连模式。

![同一台电脑分别选择 Intel 核显和 NVIDIA 独显的两次采样](docs/gpu.png)

*同一台电脑的两次实测。上面是 Intel 核显，下面是 NVIDIA 独显。编号按本机 PCI 地址排序，可能与任务管理器不同，请按型号选择。*

| 读数 | 来源和限制 |
| --- | --- |
| CPU、RAM、UP | Windows 提供的处理器使用率、物理内存占用率和系统运行时间。首次计算负载需要两次采样。 |
| GPU、VRAM、SHM | 通过 Windows 识别适配器和内存类型。驱动提供计数器时，可读取最忙引擎的负载、专用显存占比或共享内存用量。NVIDIA 优先使用对应 PCI 设备的 NVML 数据。 |
| 温度和功率 | 取决于驱动和传感器。尝试 Windows 能耗计数器、驱动温度、NVML 和部分 ASUS 机型的只读温度接口。若本机已在运行 LibreHardwareMonitor，还会尝试读取它提供的部分 WMI 传感器。无需安装额外驱动。 |
| GT | Intel 核显的图形域功耗，已包含在 CPU 封装功耗中。 |
| SYS | 电池供电时读取系统上报的放电功率。接电时按 CPU 封装、可读的内存和独显功耗估算，采用 6% 供电开销和 10 W 其他负载假设。未计入充电和适配器损耗，在不同机器上误差可能很大。缺少必要读数或有多张独显时不显示接电估值。 |
| 电源、网络 | 没有电池时显示 AC POWER。流量累计从程序启动后开始，汇总活动的非回环网卡，使用 VPN 或虚拟网卡时可能重复统计。 |

实测环境为 Windows 11 x64、Intel Core Ultra 9 386H、Intel Graphics 和 NVIDIA GeForce RTX 5090 Laptop GPU。单卡、多卡、无电池、显卡断开和供电切换等另有逻辑测试。AMD、其他厂商机器及 LibreHardwareMonitor 补充读数尚未实机验证。程序以单 CPU 插槽的个人电脑为目标。读不到的数据用短横线占位，DEMO 需手动开启。

硬件读数约每两秒更新一次，暂停时停止轮询。电池供电时，直连显示器的 NVIDIA 显卡可继续提供驱动读数。未接管显示输出的独显不主动调用 NVML。

## 常驻和退出

默认自适应 120 FPS，可选 60 / 120 / 240 上限。闲置 32 秒或使用电池时自适应模式降帧，OLED 选项在闲置 90 秒后降亮。锁屏、前台全屏或最大化覆盖主屏时默认暂停。帧率计显示场景更新频率，实际呈现取决于硬件、系统调度和显示器。

- 便携运行时，托盘可以开启「登录时立即启动」。移动文件夹前先关掉该选项。登录任务不设置额外延迟，Windows 决定启动顺序。
- 如需安装到当前用户的程序目录，退出壁纸后，在解压目录用 PowerShell 7 运行 `.\install.ps1`。这会创建开始菜单快捷方式并开启登录自启。卸载前先从托盘退出，再运行安装目录的 `uninstall.ps1`。用户设置和缓存保留在 `%LOCALAPPDATA%\Kali Alive`。
- 自定义开场文字时，先在托盘调整一项设置并退出，再编辑上述目录下的 `settings.json`。将 `workspace` 的值改为自己喜欢的短句，最多 46 个字符。不要删除其余字段。
- 当前只在主显示器绘制，画面按 16∶10 等比缩放。桌面嵌入依赖 Explorer 窗口层次，其他 Windows 版本和同时运行的壁纸程序可能影响显示。

## 从源码构建

Windows x64、PowerShell 7、Node.js 22 或更高版本和 .NET Framework 4.8。首次构建会从 NuGet 下载固定版本的 Microsoft.Web.WebView2，校验包哈希与两个运行组件的微软签名。

```powershell
pwsh -File tests/run.ps1
node src/build.cjs
pwsh -File native/build.ps1
.\native\bin\KaliAlive.exe
```

单文件预览输出到 `outputs/Kali Alive.html`。本地版由 Windows Forms 管理桌面、输入和托盘，WebView2 直接加载 `Scene` 里的本地文件。桌面端编译时仅取 `MonitorPreview.cs` 中的计数器，不启动 HTTP 服务。运行 `.\native\bin\KaliAlive.exe --test` 可用演示数据自测开场、暂停和三个帧率档，结果写入 `%LOCALAPPDATA%\Kali Alive QA`。测试窗口不会挂载到桌面。

本项目与 Kali Linux 官方无隶属关系。图案和标志归各自权利人所有。随包附有 WebView2 组件的许可及声明。
