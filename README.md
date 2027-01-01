# OpsToolbox 运维工具箱

参考「联想金钥匙 / Lenovo Quick Fix」思路设计的 **Windows 运维一键工具箱**（WPF / C# / .NET 8）。
一个图形界面，主页 38 张功能卡片按「系统设置 / 软件安装 / 硬件维护」分组展示，卡片只保留标题（去除「安装」「打开」等动词）；全部操作以管理员身份运行，执行结果通过对话框告知（打开程序/文件夹类操作直接呈现结果，不额外弹窗）。

![主页预览](ui-preview/ui-preview.png)

![电子白板全家桶选择对话框](ui-preview/ui-preview-whiteboard.png)

![打印机驱动选择对话框](ui-preview/ui-preview-printer.png)

![打印机驱动扫描选择对话框](ui-preview/ui-preview-driver-select.png)

![LocalSend 选择对话框](ui-preview/ui-preview-localsend.png)

![文件缺失通用错误对话框](ui-preview/ui-preview-error.png)

![关于对话框](ui-preview/ui-preview-about.png)

![HarmonyOS Sans 选择对话框](ui-preview/ui-preview-harmonyos.png)

---

## 一、功能一览

> 安装包从 **本程序所在磁盘** 的 `软件安装包` 文件夹读取（`F:\软件安装包`、`G:\软件安装包` 均可，不写死盘符）。为了减轻磁盘读写压力，程序**只扫描自身所在磁盘**，不访问其他磁盘；仅当该磁盘找不到 `软件安装包` 时，才回退扫描该磁盘根目录。

| 序号 | 功能 | 实现要点 | 生效方式 |
|------|------|----------|----------|
| 原有 | 禁用 IPv6 | `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\DisabledComponents = 0xFF` | 重启生效 |
| 1 | KMS 激活 | **先检测授权通道**：仅 VL/VOL 批量许可（`Volume:*` 或描述含 `VOLUME_KMSCLIENT`/`VOLUME_MAK`）才可执行；OEM / Retail / 无法识别时直接拒绝，不调用 `slmgr`。通过后执行 `cscript slmgr.vbs /skms kms.03k.org`，随后 `/ato`；结果框只显示 `slmgr` 原始输出 | 立即（需管理员） |
| 2 | 任务栏时钟读秒 | `HKCU\...\Explorer\Advanced\ShowSecondsInSystemClock = 1` | 自动重启资源管理器 |
| 新增 | 桌面图标设置 | 显示「计算机」「回收站」「用户的文件」「网络」四个桌面图标（`HideDesktopIcons\NewStartPanel` / `ClassicStartMenu` 对应 GUID 值设为 `0`）；写入 `Shell\Bags\1\Desktop\Sort`（`System.ItemType`，升序，此电脑强制在前）并将 `FFlags` 置位 `FWF_AUTOARRANGE(0x1) \| FWF_SNAPTOGRID(0x4)`，即排序方式“项目类型”、开启“自动排列图标”和“将图标与网格对齐” | 自动重启资源管理器 |
| 3 | 复旦 NTP 时间同步 | 时间服务器 `ntp.fudan.edu.cn,0x8`；`w32tm /config` + `/resync`，并显示 `/query /status` | 立即 |
| 4 | 关闭资讯与兴趣 | `TaskbarMn = 0`（Win10 资讯和兴趣）；同时 `TaskbarDa = 0`（Win11 小组件） | 自动重启资源管理器 |
| 5 | 搜索栏改为图标 | `HKCU\...\Search\SearchboxTaskbarMode = 1` | 自动重启资源管理器 |
| 6 | 开启触摸键盘和触摸板 | `HKCU\Software\Microsoft\TabletTip\1.7\TipbandDesiredVisibility = 1`；`...\PrecisionTouchPad\Status\Enabled = 1`；`HKCU\Software\Microsoft\Touchpad\TouchpadDesiredVisibility = 1`；`HKLM\...\PrecisionTouchPad\EnableVirtualTouchpad = 1` | 自动重启资源管理器 |
| 新增 | 旧版触摸键盘 | `HKCU\Software\Microsoft\TabletTip\1.7\DisableNewKeyboardExperience = 1`；结束 `TabTip.exe` 并重启资源管理器 | 下次打开触摸键盘生效 |
| 7 | 默认输入法设为微软拼音 | `HKCU\Control Panel\International\User Profile\InputMethodOverride` 写入微软拼音 InputTip；若语言列表中缺少微软拼音，会尝试用系统 `International` 模块补全 | 新开窗口生效，个别应用需注销 |
| 新增 | 微软拼音兼容模式 | `HKCU\Software\Policies\Microsoft\InputMethod\Settings\CHS\ConfigureImeVersion = 1`（同时写入 `HKCU\Software\Microsoft\InputMethod\Settings\CHS\EnableLegacyIME = 1`），即“使用以前版本的微软拼音输入法” | 注销或重启后生效 |
| 8 | 关闭 SmartScreen | `Explorer\SmartScreenEnabled = "Off"`；策略 `EnableSmartScreen = 0`；Edge 的 `SmartScreenEnabled`、`SmartScreenPuaEnabled` 置 0 | 立即（Edge 需重启） |
| 新增 | 系统自带图片查看器 | 注册系统自带的 Windows 照片查看器 `PhotoViewer.FileAssoc.Tiff` 及 `Windows Photo Viewer\Capabilities\FileAssociations`（覆盖 `.jpg/.jpeg/.jpe/.jfif/.png/.bmp/.dib/.gif/.tif/.tiff/.ico/.tga`）；随后弹出确认框并打开系统「默认应用」设置页，由用户选择「Windows 照片查看器」并确认，流程与默认浏览器一致 | 用户在设置页确认后生效 |
| 9 | 设备管理器 | `devmgmt.msc` | 打开窗口 |
| 10 | 电子白板全家桶 | 点击后弹出**选择对话框**，含「希沃、海康、鸿合」三个按钮；选择后打开本程序所在磁盘的「软件安装包\<品牌>」文件夹 | 打开资源管理器 |
| 11a | WPS 64位 | 递归遍历安装包目录下名称带 `WPS` 的 `.exe/.msi`，优先选择以 `WPS` 开头的安装包并用 Shell 打开；排除鸿合演示助手 `HiteWPSHelper.exe` | 打开安装向导 |
| 11b | Chrome 64位（ungoogled-chromium） | 查找名称含 `chromium` 的安装包；优先静默参数 `/silent /install --system-level --do-not-launch-chrome`，最长等待 5 分钟；校验 `chrome.exe` 常见路径及卸载注册表项；失败或无法校验时自动回退为交互式打开安装程序。安装成功且检测到 Chromium 后，询问是否设为默认浏览器；同意则打开 Windows 默认应用设置页（Win11 优先直达 Chromium 专属页） | 静默成功无弹窗，回退时提示；已是默认则不再询问 |
| 新增 | 赫山教育云 | 在程序所在磁盘的搜索范围内遍历名称以 `hsjyy` 开头的 `.exe/.msi` 安装包，按修改时间较新优先选择并打开（当前匹配 `hsjyy-desktop-win-1.0.9-ia32.exe`） | 打开安装向导 |
| 12 | 系统信息 | `msinfo32.exe` | 打开窗口 |
| 13 | DxDiag | `dxdiag.exe` | 打开窗口 |
| 新增 | MSConfig | 打开 `msconfig.exe`（系统配置），位于 DxDiag 之后、UEFI BIOS 之前 | 打开窗口 |
| 14 | 重启进入安全模式 | 先弹确认框；`bcdedit /set {current} onetimeadvancedoptions on` 后 `shutdown /r /t 5`，下一次启动呈现蓝色「启动设置」画面（含启用安全模式等选项），由用户选择进入安全模式；该启动画面仅出现一次 | 5 秒后重启，进入启动设置画面 |
| 15 | 重启进入 UEFI BIOS | 先弹确认框；`shutdown /r /fw /t 0` 请求固件进入 UEFI BIOS 设置 | 立即重启（仅 UEFI） |

新增按钮一览（点击即启动对应程序/安装包；全部只查本程序所在磁盘）：

| 分类 | 按钮 | 对应文件（U 盘根目录 / 软件安装包下） |
|------|------|----------------------------------------|
| 系统设置 | 个人数据转移 | `pft.exe` |
| 系统设置 | LocalSend | 弹出选择框：「我要运行」直接运行 `LocalSend\localsend_app.exe`；「我要安装」选择路径后复制整个 LocalSend 目录并生成桌面快捷方式 `LocalSend.lnk` |
| 系统设置 | Dism++ | `Dism\Dism++x64.exe` |
| 软件安装 | 火绒应用商店（**软件安装分类第一个**） | `软件安装包\HrAppStore2-2.0.0.4.exe` |
| 软件安装 | 7-Zip | `软件安装包\7zfm.exe` |
| 软件安装 | 运行库 | `软件安装包\微软常用运行库合集 2026.11.10.exe` |
| 软件安装 | HarmonyOS Sans | 选择对话框：「仅安装」安装全部字体到当前用户；「设置默认字体」安装后把 Microsoft YaHei / Microsoft YaHei UI 映射为 HarmonyOS Sans SC Regular |
| 硬件维护 | 傲梅分区助手 | `PA_Green\PartAssist.exe`（PA_Green 根目录，不使用 x64 子目录） |
| 硬件维护 | 冰点还原密码查看器 | `bdhymmckq\MeltdownDFC.exe` |
| 硬件维护 | CPU-Z | `CPUZ\cpuz_x64.exe` |
| 硬件维护 | BGInfo | `软件安装包\Bginfo.exe` |
| 硬件维护 | 海光芯片组驱动 | `软件安装包\驱动\HygonSoCDriver-1.0.3.msi` |
| 硬件维护 | 英特尔驱动助理 | `软件安装包\驱动\Intel-Driver-and-Support-Assistant-Installer.exe` |
| 硬件维护 | 360驱动大师 | `软件安装包\驱动\gwwk__360DrvMgrInstaller_net .exe` |
| 硬件维护 | 打印机驱动 | 先选择品牌（惠普 / 奔图）；再扫描该品牌的驱动并弹出「打印机驱动: 驱动选择」对话框，在下拉框中选择所需驱动后点击「确定」执行。当前扫描结果：惠普 → `驱动\惠普\LJPro_MFP_M125-126_basic_15311.exe`；奔图 → `驱动\奔图\Pantum M6700-M6760-M6800-M6860 Series Windows Driver V2_7_41 CD.exe` |

---

## 二、界面与交互

- 启动时通过 `app.manifest` 的 `requireAdministrator` **请求管理员权限**（UAC 弹窗）。
- 程序使用内嵌 Logo 图标：`app.ico` 作为 exe 图标嵌入，同时作为主窗口、LocalSend 对话框、品牌选择对话框的标题栏/任务栏图标。
- **自定义标题栏**：主窗口不使用系统标题栏；顶部蓝色标题区右上角提供最小化、最大化/还原、关闭按钮，支持拖动标题栏移动窗口、双击标题栏切换最大化。最大化时通过 `WM_GETMINMAXINFO` 适配当前显示器的工作区，不遮挡任务栏。电子白板、打印机驱动（品牌与驱动选择）、LocalSend、HarmonyOS Sans、关于对话框同样不使用系统标题栏，改为自定义标题条 + 关闭按钮。系统原生 MessageBox（确认框、结果框、文件缺失错误框）保持 Windows 原生外观。
- **关于**：状态栏右下角固定提供「关于」按钮（任务执行期间禁用），点击弹出经典样式的关于对话框，显示软件版本、作者 kut、主页、GitHub、Gitee、邮箱；网址与邮箱为可点击链接。
- 主页只保留标题，不显示图标与说明文字；卡片按「系统设置 / 软件安装 / 硬件维护」三组展示，宽屏下 5 列排布，窗口较窄时自动换行。
- 主窗口初始化大小固定为 960×785，默认居中显示。
- 「系统设置」按钮顺序为：禁用 IPv6、KMS 激活、复旦 NTP 时间同步、任务栏时钟读秒、桌面图标设置、触摸键盘/触摸板、旧版触摸键盘、微软拼音设为默认、微软拼音兼容模式、关闭资讯与兴趣、搜索栏改为图标、关闭 SmartScreen、系统自带图片查看器、个人数据转移、LocalSend、Dism++。
- 「软件安装」按钮顺序为：火绒应用商店（第一个）、电子白板全家桶、WPS 64位、Chrome 64位、赫山教育云、7-Zip、运行库、HarmonyOS Sans。
- 「硬件维护」按钮顺序为：设备管理器、系统信息、DxDiag、MSConfig、傲梅分区助手、冰点还原密码查看器、CPU-Z、BGInfo、海光芯片组驱动、英特尔驱动助理、360驱动大师、打印机驱动、重启进入安全模式、重启进入 UEFI BIOS。
- 点击卡片 → 后台线程执行（界面不冻结、按钮临时禁用防重复点击）→ 弹出结果对话框；打开程序/文件夹/安装包等操作直接呈现结果，不额外弹窗。
- **结果对话框统一风格**：标题为功能名；正文第一行固定显示「成功」或「失败」，空一行后显示详情；KMS 激活的详情只显示 `slmgr` 的原始输出（设置 KMS 服务器与 `/ato` 的输出），其他功能显示必要的设置项、系统输出或失败原因；异常/失败也按同一格式开头。
- **文件缺失通用错误对话框**：任何需要文件/文件夹的按钮找不到目标时，统一弹出系统原生 MessageBox——标题「错误」，红色错误图标，正文「文件缺失，请检查！」。覆盖 WPS、Chrome、赫山教育云、LocalSend、电子白板品牌文件夹、打印机驱动、各独立工具与驱动等。
- **选择对话框只留标题**：电子白板、打印机驱动、LocalSend、HarmonyOS Sans 四个选择对话框仅保留对话框标题、选项按钮与「取消」，不再显示副标题、说明文字或安装包数量。
- **对话框统一为 Windows 经典样式**：所有确认框、结果框、错误框均使用系统原生 MessageBox；四个多选对话框也采用同样的经典外观——浅灰背景、系统问号图标、普通黑字、右下角经典灰色按钮，不再使用大标题、白色卡片等自定义视觉。
- **任务执行期间**，窗口右下角状态栏会出现红色的「强制重启」按钮：点击后立即中止当前正在执行的任务，重新启动本程序的新实例并退出旧实例，用于应对任务长时间无响应或疑似假死的情况。空闲时该按钮隐藏。
- **单实例限制**：同一 Windows 会话中只允许运行一个 OpsToolbox。重复启动第二个实例时，会弹出提示「一次只能运行一个程序！」并自动退出，不会打开第二个主窗口。
- 重启类操作（安全模式、UEFI BIOS）会先显示警告确认框，默认按钮为「否」。
- 底部状态栏显示当前执行步骤与结果。
- 「电子白板全家桶」点击后弹出选择对话框，含「希沃」「海康」「鸿合」三个选项；选择后直接打开对应文件夹，取消则停留主页。
- 「打印机驱动」点击后先弹出品牌选择对话框，含「惠普」「奔图」两个选项；选好品牌后扫描该品牌可用的驱动安装包（扫描 `软件安装包` 以及本程序所在磁盘的有界回退结果，按文件名/品牌子目录关键词匹配：惠普 `LJPro`/`LaserJet`/`惠普`，或 `HP` 同时含 `Printer`/`打印`/`LJ`/`MFP`/`Laser`/`Deskjet`/`OfficeJet`，或品牌子目录；奔图 `Pantum`/`奔图`），再弹出经典样式的「打印机驱动: 驱动选择」对话框（下拉框列出全部匹配驱动，默认选中第一个，点击「确定」执行，点击「退出(X)」或关闭取消）。若该品牌一个驱动都没扫描到，则弹出通用错误对话框「文件缺失，请检查！」。

---

## 三、项目结构

```
ops-toolbox/
├── OpsToolbox.sln
├── README.md
├── Publish.ps1                     # 一键编译打包单文件 exe
├── dist/                           # 发布产物（执行 Publish.ps1 后生成）
├── ui-preview/                     # 界面截图
│   ├── ui-preview.png
│   ├── ui-preview-whiteboard.png
│   ├── ui-preview-printer.png
│   ├── ui-preview-localsend.png
│   ├── ui-preview-error.png
│   └── ui-preview-about.png
└── src/OpsToolbox/
    ├── OpsToolbox.csproj          # WPF; net8.0-windows
    ├── app.manifest               # requireAdministrator
    ├── App.xaml / App.xaml.cs     # 全局样式；启动时抢单实例锁并创建主窗口
    ├── MainWindow.xaml            # 主页（白板、打印机、LocalSend 均通过对话框选择）
    ├── MainWindow.xaml.cs         # 导航、确认框、异步执行、操作工厂
    ├── Assets/
    │   ├── app.ico                # 多尺寸应用图标（16~256，32 位透明）
    │   ├── logo.png               # 原始 Logo 图片
    │   ├── dialog-question.png    # 经典对话框问号图标
    │   └── dialog-info.png        # 关于对话框信息图标
    ├── Core/
    │   ├── IOpsOperation.cs
    │   ├── IConfirmableOperation.cs   # 需要二次确认的操作
    │   ├── OperationResult.cs         # 支持静默成功（不弹结果框）
    │   ├── CommandRunner.cs           # 命令执行（退出码/超时/输出）、slmgr、Shell 启动、重启资源管理器
        │   ├── RegistryHelper.cs          # 注册表读写、存在性检查
        │   ├── SourceLocator.cs           # 按程序所在磁盘定位软件安装包、独立工具、白板/打印机品牌目录
        │   ├── AppRestarter.cs            # 「强制重启」：释放单实例锁，拉起本程序新实例并退出当前进程
        │   ├── SingleInstanceGuard.cs     # 单实例互斥锁（Local\OpsToolbox.SingleInstance）
        │   └── ShortcutHelper.cs          # 通过 WScript.Shell 创建 .lnk 快捷方式
    └── Services/                      # 各功能实现
        ├── DisableIpv6Operation.cs
        ├── KmsActivationOperation.cs
        ├── WindowsLicenseInfo.cs        # 只读检测 Windows 授权通道（VL/VOL 判定）
        ├── ShowClockSecondsOperation.cs
        ├── TimeSyncOperation.cs
        ├── DisableNewsAndInterestsOperation.cs
        ├── SearchBoxToIconOperation.cs
        ├── SetDefaultInputMethodOperation.cs
        ├── EnableTouchFeaturesOperation.cs
        ├── DisableSmartScreenOperation.cs
        ├── OpenDeviceManagerOperation.cs
        ├── OpenWhiteboardFolderOperation.cs
        ├── InstallWpsOperation.cs
        ├── InstallChromiumOperation.cs
        ├── ChromiumIntegration.cs        # Chromium 路径检测、默认浏览器判断、默认应用设置页深链
        ├── InstallHsjyyOperation.cs      # 赫山教育云：打开 hsjyy 开头的安装包
        ├── InstallHarmonyOsSansOperation.cs  # HarmonyOS Sans：安装字体 / 设置默认字体
        ├── OpenSystemInfoOperation.cs
        ├── OpenDxDiagOperation.cs
        ├── OpenMsConfigOperation.cs        # 打开 msconfig
        ├── LaunchToolOperation.cs          # 通用启动器：启动独立程序或 .exe/.msi 安装包
        ├── InstallLocalSendOperation.cs    # LocalSend「我要安装」：复制目录并创建桌面快捷方式
        ├── RebootSafeModeOperation.cs
        └── RebootToBiosOperation.cs
    └── Dialogs/
        ├── ChoiceDialog.xaml / .xaml.cs      # 通用选择对话框（白板 / 打印机 / HarmonyOS Sans）
        ├── DriverSelectDialog.xaml / .xaml.cs # 打印机驱动扫描结果选择对话框（下拉框 + 确定/退出）
        ├── LocalSendDialog.xaml / .xaml.cs   # LocalSend「我要运行 / 我要安装」对话框
        ├── AboutDialog.xaml / .xaml.cs        # 关于对话框（作者信息与链接）
        └── ErrorDialog.cs                    # 通用错误对话框（封装原生 MessageBox）
```

---

## 四、编译与打包（在 Windows 上）

### 0. 前提：.NET SDK

- 安装 **.NET 8 SDK**（或更高版本 SDK，本项目目标框架为 `net8.0-windows`）：
  <https://dotnet.microsoft.com/download/dotnet/8.0>
- 安装后可用 `dotnet --version` 验证。

### 方案 1（推荐）：一键产出免安装单文件 exe

在 PowerShell 中进入 `ops-toolbox\` 目录，执行：

```powershell
.\Publish.ps1
```

若系统执行策略禁止运行本地脚本，可用单次绕过方式（不会修改系统策略）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Publish.ps1
```

脚本会发布并输出：

```
ops-toolbox\dist\OpsToolbox.exe   （自包含单文件，约 69 MB，含管理员提权清单）
```

把 `OpsToolbox.exe` 拷贝到目标电脑双击即可用（无需装 .NET、无需装 VS）。

> **目标环境**：面向 **Windows 10 Enterprise LTSC 2021（老坛酸菜 2021，64 位，Build 19044）**，全部功能均可在该系统使用；同时兼容 Windows 10 21H2 及以上与 Windows 11 x64。无需 32 位系统支持。目标机器不需要安装 .NET SDK、.NET Runtime 或 Visual Studio——exe 为 win-x64 自包含单文件。

等价的手工命令：

```powershell
dotnet publish src\OpsToolbox\OpsToolbox.csproj -c Release -r win-x64 --self-contained true `
  -o dist -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true
```

### 方案 2：调试运行

```powershell
dotnet run --project src\OpsToolbox\OpsToolbox.csproj
```

或打开 `OpsToolbox.sln` 用 Visual Studio 2022 按 F5 调试。

> 注意：`dotnet run` 和 `dotnet OpsToolbox.dll` 不会应用 exe 清单里的管理员提权要求，涉及 HKLM、KMS、bcdedit、shutdown 的操作可能失败；正式使用请运行发布出的 `OpsToolbox.exe`。

---

## 五、安装包目录约定

以 U 盘盘符为 F: 为例，目录如下（U 盘换成 G:、H: 等盘符时程序会自动跟随自身所在磁盘，无需改代码）：

```
F:\软件安装包\
├── 希沃\        EasiNote5C_...exe、SeewoServiceSetup_...exe 等（5 个安装包）
├── 海康\        CloudviewTeach_V1.23.4.exe（1 个安装包）
├── 鸿合\        HiteTools.exe、鸿合应用中心.exe 等（7 个安装包）
├── WPS_Setup_x64_30323.exe
└── ungoogled-chromium_159.0.8154.112-1.1_installer_x64.exe
```

- **部署位置要求**：`OpsToolbox.exe` 需与 `软件安装包` 文件夹位于**同一磁盘**（同一个 U 盘，盘符任意）。exe 可放在 U 盘根目录、`软件安装包` 内，或 U 盘上任意子目录；程序会沿 exe 所在目录向上查找同级的 `软件安装包`，也会识别 `<磁盘根目录>\软件安装包`。若把 exe 单独拷到桌面（C:），它只扫描 C:，不会去 F: 找安装包。
- **路径解耦与回退扫描（重点）**：
  - 优先按既定相对路径与 `软件安装包` 目录查找；**找不到时**，回退为只扫描**本程序所在磁盘**（盘符任意，随 exe 变化，不会跨盘），风格类似“以程序所在目录为根的有限深度 BFS”。
  - 回退扫描最多 **6 层**，跳过系统与重目录：`System Volume Information`、`$RECYCLE.BIN`、`$WinREAgent`、`$Windows.~BT`、`$Windows.~WS`、`Windows`、`Program Files`、`Program Files (x86)`、`ProgramData`、`Users`、`AppData`、`Config.Msi`、`Recovery`、`PerfLogs`、`WEPE`、`node_modules`、`.git`、`__pycache__`，以及 7-Zip 的 `7zS*`/`7zO*` 临时解压目录；不跟随符号链接/联接点。
  - 独立工具按**文件名**匹配（如 `cpuz_x64.exe`、`PartAssist.exe`、`pft.exe`、`Dism++x64.exe`、`MeltdownDFC.exe`、`localsend_app.exe`），因此放到别的文件夹、甚至改名了上层目录仍能找到；有多个同名文件时优先路径较短（更靠近根目录）的一个。
  - 安装包/驱动按**文件名或品牌关键词**匹配（如 `chromium`、`hsjyy`、`WPS`、`LJPro`、`Pantum`、`Hygon`、`Intel`、`360Drv`、`运行库` 等）；打印机驱动会同时扫描 `软件安装包` 与整盘有界回退结果，位于自定义目录的同品牌驱动也会出现在下拉框中。
  - 字体目录 `HarmonyOS Sans` 同样支持按目录名在本程序所在磁盘内做最多 6 层的有界搜索。
  - 仍存在的约束：**不跨磁盘**（exe 所在盘是唯一扫描范围）；文件/文件夹名需匹配既定名称或关键词，**任意改名后无法识别**；回退扫描最多 6 层，过深的目录不会命中。
- **电子白板全家桶**：在程序所在磁盘查找 `软件安装包\希沃`、`软件安装包\海康`、`软件安装包\鸿合`；若不存在，再查找 `<磁盘根目录>\<品牌>`，最后在程序所在磁盘内按目录名做有界搜索（最多 6 层，跳过系统目录和 WEPE 等重目录）。不扫描其他磁盘。
- **WPS**：遍历程序所在磁盘的 `软件安装包`（若不存在则回退到该磁盘根目录）下所有名称含 `WPS` 的 `.exe/.msi`，按「以 WPS 开头优先、x64 优先、修改时间较新优先」排序后打开首个。`鸿合\HiteWPSHelper.exe` 实为「鸿合演示助手」，不是 WPS Office 安装包，已被显式排除。
- **Chrome**：在同一搜索范围内遍历名称含 `chromium` 的 `.exe/.msi`，优先 x64、installer 版本，再用修改时间排序。当前唯一匹配 `ungoogled-chromium_159.0.8154.112-1.1_installer_x64.exe`。
- **赫山教育云**：在同一搜索范围内遍历名称以 `hsjyy` 开头的 `.exe/.msi`，按修改时间较新优先排序，打开首个（当前匹配 `hsjyy-desktop-win-1.0.9-ia32.exe`）。同样只扫描程序所在磁盘。
- **新增独立工具/驱动**：先在本程序所在磁盘的根目录及同级 `常用软件` 目录按相对路径查找（如 `pft.exe`、`LocalSend\localsend_app.exe`、`Dism\Dism++x64.exe`、`PA_Green\PartAssist.exe`、`bdhymmckq\MeltdownDFC.exe`、`CPUZ\cpuz_x64.exe`）；找不到时按上面的“路径解耦与回退扫描”在本程序所在磁盘按文件名查找。驱动与软件安装包则优先在 `软件安装包` 搜索范围内按文件名匹配（如 `HygonSoCDriver`、`Intel-Driver-and-Support`、`360Drv`、`LJPro`、`Pantum`、`HrAppStore`、`运行库`、`7zfm`、`Bginfo`），找不到时再整盘有界回退。`.msi` 由 `msiexec /i` 打开，其余 `.exe` 由 Shell 启动。傲梅分区助手固定优先使用 `PA_Green\PartAssist.exe`（PA_Green 根目录）。
- **HarmonyOS Sans 字体**：在主程序所在磁盘查找 `HarmonyOS Sans` 文件夹（通常在 U 盘根目录），递归收集其中的 `.ttf/.otf/.ttc` 字体文件：
  - 「仅安装」：复制到当前用户字体目录 `%LOCALAPPDATA%\Microsoft\Windows\Fonts`（已存在则跳过），注册到 `HKCU\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts`，并广播 `WM_FONTCHANGE` 刷新字体列表；不修改默认字体。
  - 「设置默认字体」：先完成上述安装，再把 `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes` 中的 `Microsoft YaHei`、`Microsoft YaHei UI` 设置为 `HarmonyOS Sans SC Regular`；系统界面（开始菜单、标题栏等）需注销或重启后完全生效，新打开的程序会优先使用新字体。
- **LocalSend 对话框**：点击「LocalSend」先弹出选择框（截图见上）：
  - 「我要运行」：直接运行当前磁盘上的 `LocalSend\localsend_app.exe`。
  - 「我要安装」：打开系统文件夹选择框选择安装路径；程序递归复制整个 LocalSend 文件夹到该路径（同名文件覆盖，跳过符号链接/联接点），然后在桌面创建 `LocalSend.lnk`，指向 `<安装目录>\localsend_app.exe`，工作目录为安装目录。
  - 安装路径不能选择 LocalSend 源目录或其子目录；安装成功/失败均按统一结果对话框显示；若复制成功但快捷方式创建失败，会作为失败提示并给出原因。
- **静默安装说明**：Chromium 官方 `mini_installer` 支持 `/silent /install` 无人值守；`--system-level` 请求按机器安装，`--do-not-launch-chrome` 避免装完自动拉起浏览器。若静默安装退出码非 0、超时或未检测到 `chrome.exe`，会自动改为普通方式打开安装程序（与 WPS 一致）。检测路径包括 `Program Files\Chromium\Application\chrome.exe`、`Program Files (x86)\...`、`%LOCALAPPDATA%\Chromium\Application\chrome.exe` 以及卸载注册表项。
- **默认浏览器流程**：Chrome 安装成功（或已安装但没有安装包）后，如果 Chromium 还不是默认浏览器，会弹窗询问「是否现在将它设为默认浏览器？」。选择「是」后：
  - Windows 11 且 Chromium 已在 `RegisteredApplications` 中注册时，打开 `ms-settings:defaultapps?registeredAppMachine=Chromium`（按用户安装则用 `registeredAppUser=Chromium`），直接进入 Chromium 的默认应用页面；旧版 Windows 11 或 Windows 10 打开通用 `ms-settings:defaultapps`。
  - Windows 10/11 禁止程序静默抢占默认浏览器，因此最后一步必须由用户在系统设置页中点击确认；程序会在之后约 5 分钟内每秒检查一次 `http`/`https` 的 `UserChoice`，一旦检测到 Chromium 成为默认浏览器，就在状态栏显示「完成：Chromium 已设为默认浏览器。」。
  - 若 `http`、`https` 已经都关联到 Chromium 的 ProgId（如 `ChromiumHTM`），直接跳过询问并提示「Chromium 已是默认浏览器」。

---

## 六、使用注意事项与回滚

### 1. 禁用 IPv6
- `DisabledComponents=0xFF` 为**全局强禁用**，需重启生效。
- **回滚**：把该键值改为 `0x00`（或删除）后重启。
- 若只想「优先 IPv4 而非彻底禁用」，可将代码中的 `0xFF` 改为 `0x20`。

### 2. 任务栏时钟读秒 / 3. 关闭资讯与兴趣 / 4. 搜索栏改为图标
- 回滚时钟：`ShowSecondsInSystemClock` 改为 `0` 并重启资源管理器。
- 回滚资讯与兴趣：`TaskbarMn`、`TaskbarDa` 改为 `1` 并重启资源管理器。
- 回滚搜索栏：`SearchboxTaskbarMode` 改为 `2`（搜索框）并重启资源管理器。

### 5. 默认输入法
- 本操作会覆盖当前用户的 `InputMethodOverride`；可在「设置 → 时间和语言 → 语言和区域」中重新选择，或删除该值恢复系统自动选择。
- 生效范围是当前用户的新输入会话；已打开的应用可能需重新激活窗口或注销。

### 6. 触摸键盘与触摸板
- 触摸键盘图标键位于 `HKCU\Software\Microsoft\TabletTip\1.7\TipbandDesiredVisibility`（旧版代码误写为 `...\CurrentVersion\TabletTip\1.7`，本版已修正）。
- 回滚：把相关 `DesiredVisibility` / `Enabled` / `EnableVirtualTouchpad` 值改为 `0`；虚拟触摸板依赖设备硬件与驱动支持。

### 7. KMS 激活
- 点击后先做**只读授权检测**，再决定是否执行：
  - 首选查询 `SoftwareLicensingProduct`（WMI/CIM）的 `ProductKeyChannel` 和 `Description`；若 PowerShell/WMI 不可用，回退解析 `slmgr /dli` 输出中的英文通道标识。
  - 判定为 VL/VOL 的条件：`ProductKeyChannel` 以 `Volume` 开头（如 `Volume:GVLK`、`Volume:MAK`），或描述含 `VOLUME_KMSCLIENT`、`VOLUME_MAK`、`VOLUME_CSVLK`。
  - OEM / Retail（如 `OEM:DM`、`Retail`）或无法识别授权通道时：**拒绝执行**，不调用任何 `slmgr` 命令，不修改系统激活状态，并在结果对话框中显示检测到的通道与描述。
- 仅对**批量 (Volume) 许可**版本生效（企业版/教育版等 SKU），家庭版无法 KMS 激活；第三方 KMS 服务器可用性不由本工具保证。
- 属软件激活范畴，请确认符合授权要求后再使用。

### 8. 关闭 SmartScreen
- 会**降低对恶意下载/未知应用的防护**，请仅在受控运维/内网环境使用。
- **回滚**：把 `Explorer\SmartScreenEnabled` 改回 `"Prompt"`（或 `"Warn"`），删除策略 `HKLM\SOFTWARE\Policies\Microsoft\Windows\System\EnableSmartScreen`，并删除 Edge 策略下的 `SmartScreenEnabled`、`SmartScreenPuaEnabled`。

### 9. 时间同步
- 使用复旦大学 NTP 服务器 `ntp.fudan.edu.cn`（UDP 123），并设置为自动同步（`W32Time` 自动启动、NTP 客户端模式）。若同步失败，请检查外网/UDP 123 是否放行。
- **回滚**：在「设置 → 时间和语言 → 日期和时间」中改回默认服务器（如 `time.windows.com`）或执行 `w32tm /config /manualpeerlist:"time.windows.com,0x9" /syncfromflags:manual /update`。

### 10. 电子白板全家桶
- 点击主页按钮后弹出选择对话框（希沃 / 海康 / 鸿合）；选择后只**打开对应品牌文件夹**，不会自动批量安装；请在文件夹中选择需要的安装包手动运行。

### 11. WPS / Chrome
- WPS 只查找并打开安装程序，不静默安装。
- Chrome 静默安装失败会自动回退到交互式安装并弹出提示。测试机上曾通过本功能静默安装 `ungoogled-chromium 159.0.8154.112`（普通权限下安装到 `%LOCALAPPDATA%\Chromium\Application\chrome.exe`；管理员权限下安装到 `Program Files\Chromium\Application\chrome.exe`）。
- 默认浏览器只能由用户在系统设置页确认，程序无法也不应绕过该限制；请勿相信「静默强制改默认浏览器」的注册表写法，现代 Windows 会校验并重置。

### 12. 重启进入安全模式（启动设置画面）
- 管理员运行时会先确认，然后清理可能遗留的 `{current} safeboot`，执行：
  ```powershell
  bcdedit /set {current} onetimeadvancedoptions on
  shutdown /r /t 5
  ```
- 下一次启动会直接显示 Windows 蓝色的「启动设置」画面（与高级启动 → 疑难解答 → 高级选项 → 启动设置 相同），其中包含「启用安全模式」「启用带网络连接的安全模式」等选项；按数字键 4 或 5 进入安全模式，按 Enter 正常启动。
- `onetimeadvancedoptions` 是**一次性**启动项，选择任意选项启动后自动失效，不会每次开机都停留在此画面。
- 如需手动关闭该一次性标志，可执行 `bcdedit /set {current} onetimeadvancedoptions off` 或 `bcdedit /deletevalue {current} onetimeadvancedoptions`。
- ⚠️ 请先保存工作；启用 BitLocker 的磁盘可能需要恢复密钥。

### 13. 重启进入 UEFI BIOS
- 使用 `shutdown /r /fw /t 0`，**需要 UEFI 启动且固件提供“进入固件设置”启动项**；传统 Legacy 启动方式，或固件不支持的机型（如报错 203），会收到失败提示且不会重启，请开机时按 Del/F2（Lenovo 机型可试 F1）等热键进入 UEFI BIOS。

### 14. 桌面图标设置 / 微软拼音兼容模式 / 旧版触摸键盘 / 系统自带图片查看器
- 桌面图标设置：显示「计算机」「回收站」「用户的文件」「网络」四个桌面图标，并将桌面排序设为“项目类型”（`System.ItemType` 升序，此电脑强制在前），同时开启“自动排列图标”和“将图标与网格对齐”（`HKCU\Software\Microsoft\Windows\Shell\Bags\1\Desktop` 的 `Sort` 二进制与 `FFlags` 位 `0x1|0x4`）。回滚：在系统「桌面图标设置」或桌面右键菜单中调整，或把 `HideDesktopIcons\NewStartPanel` 下对应 GUID 值改为 `1`、清除 `FFlags` 的 `0x1`/`0x4` 位并删除 `Sort` 值后重启资源管理器。
- 微软拼音兼容模式：写入 `ConfigureImeVersion = 1` 与 `EnableLegacyIME = 1`；注销或重启后生效。回滚：删除这两个值（或改为 `0`），再注销/重启。
- 旧版触摸键盘：写入 `HKCU\Software\Microsoft\TabletTip\1.7\DisableNewKeyboardExperience = 1`，并结束 `TabTip.exe`、重启资源管理器。回滚：删除该值或改为 `0`。
- 系统自带图片查看器：注册 `PhotoViewer.FileAssoc.Tiff` 与 `Capabilities\FileAssociations` 后，程序会弹出确认框并打开系统「默认应用」设置页，请在其中选择「Windows 照片查看器」并确认；程序会在 5 分钟内监视主要图片扩展名的 `UserChoice`，检测到后状态栏显示完成。Windows 10/11 对每个扩展名的 `UserChoice` 键有访问保护，程序不会也不能直接改写该键。回滚/更换：在「设置 → 应用 → 默认应用」中改回其他图片查看器（如 WPS 图片、照片）。

### 15. 执行中的「强制重启」按钮
- 仅在任务执行期间显示于窗口右下角，点击后重启的是**本程序**，不是计算机。
- 它只结束本程序并重新打开；**不会撤销已经执行了一半的任务**（例如已经启动的安装程序、已写入的系统设置）。被中止的任务可能已部分生效，请在重启后的新界面中检查状态并决定是否重试。

### 16. 单实例限制
- 程序启动时通过命名互斥锁 `Local\OpsToolbox.SingleInstance` 确保同一会话只运行一个实例；重复运行提示「一次只能运行一个程序！」后退出。
- 「强制重启」会先释放互斥锁再启动新实例，因此不会被单实例限制误拦截；若新实例启动失败，原实例会重新获取锁并保持可用。
- 互斥锁按 Windows 会话隔离：同一台电脑的不同登录会话各自可以运行一个实例。

---

## 七、开发验证记录

- `dotnet build OpsToolbox.sln -c Release`：**0 警告 0 错误**。
- `Publish.ps1`：成功生成自包含单文件 `dist\OpsToolbox.exe`（约 69.2 MB）。
- 安装包定位逻辑实测：从 F: 运行时自动命中 `F:\软件安装包`（希沃 5 个、海康 1 个、鸿合 7 个安装包；WPS 仅命中 `WPS_Setup_x64_30323.exe`，未误选 `HiteWPSHelper.exe`；Chromium 命中 `ungoogled-chromium_159.0.8154.112-1.1_installer_x64.exe`）；从 D: 运行时只扫描 D:，不会访问 F:。
- 新增的 15 个定位函数已从 U 盘逐一实测：个人数据转移、LocalSend、Dism++、傲梅分区助手、冰点还原密码查看器、CPU-Z、BGInfo、火绒应用商店、7-Zip、运行库、海光芯片组驱动、英特尔驱动助理、360驱动大师、惠普打印机驱动、奔图打印机驱动全部命中预期文件；傲梅分区助手实测命中 `F:\PA_Green\PartAssist.exe`，未使用 x64 子目录。
- 打印机驱动扫描实测：从 U 盘运行时，惠普品牌命中 `F:\软件安装包\驱动\惠普\LJPro_MFP_M125-126_basic_15311.exe`，奔图品牌命中 `F:\软件安装包\驱动\奔图\Pantum M6700-M6760-M6800-M6860 Series Windows Driver V2_7_41 CD.exe`，未混入海光、英特尔、360 等非打印机驱动；驱动选择对话框（含超长奔图文件名）在真实屏幕下显示完整。解耦测试中在 `F:\` 和 `D:\` 的自定义目录放入诱饵驱动（惠普 `HP_Custom\HP_Test_Decoy.exe`、奔图 `奔图\Pantum_Test_Decoy.exe`）均被扫描到；整盘扫描未再误收 `HPUSBFW.exe`（HP U 盘工具）、`D:\Personal\Temp\7zS*\` 临时解压目录中的 MSI 等无关项。
- 路径解耦实测：把测试程序放到 U 盘临时目录运行，`FindPartitionAssistant` 仍返回 `F:\PA_Green\PartAssist.exe`，`FindPrinterDrivers("hp")`/`("pantum")`、`FindHarmonyOsSansDirectory` 等均命中预期；把测试程序放到 `D:\Personal\Temp\OpsDecoupleTest\weird`，并在同级 `elsewhere\CPUZ\cpuz_x64.exe` 放置占位文件，`FindCpuz` 通过整盘有界回退成功找到该自定义目录文件；缺失时回退结果为 `null`。非程序所在磁盘不会被访问。
- 界面实测：主页 34 张卡片（可滚动）；电子白板、打印机驱动、LocalSend、HarmonyOS Sans 四个选择对话框改为 Windows 经典样式（灰底、问号图标、经典灰色按钮），只保留标题、选项与取消，真实屏幕下显示完整。
- HarmonyOS Sans 实测：定位到 `F:\HarmonyOS Sans`，共 48 个字体文件；「仅安装」流程返回成功（48 个字体已存在，已注册到当前用户字体列表）；字体显示名生成规则（Regular/Italic/Condensed/Black 等）与现有注册表命名一致。
- 文件缺失错误流程实测：模拟缺失文件的操作后弹出原生 MessageBox——标题「错误」、红色错误图标、正文「文件缺失，请检查！」，操作返回失败，状态栏显示“失败”。
- 图标实测：`app.ico` 含 16/20/24/32/40/48/64/128/256 九种尺寸（32 位透明），`ExtractAssociatedIcon` 可从编译后的 exe 中提取到新 Logo；主窗口、LocalSend 对话框、品牌选择对话框均成功从内嵌资源加载图标（128×128）。
- 自定义标题栏实测：主窗口 `WindowStyle=None`，右上角三个按钮渲染正常；模拟点击最大化后 Win32 实际窗口矩形为 `(0,0)-(1920,1032)`，与当前显示器工作区一致，还原后恢复原位置与尺寸；最小化、还原、最大化图标切换均正常；四个自绘对话框（白板、打印机、LocalSend、关于）的标题条与关闭按钮渲染正常。
- 关于对话框实测：版本号读取为 `版本 2.0.5`，作者 kut、主页、GitHub、Gitee、邮箱均正确显示且为可点击链接，并显示「采用 AI 辅助开发，使用deepseek-v4.1-flash + deepseek harness」；主窗口状态栏右下角「关于」按钮渲染正常。
- 2.0.2 新增：桌面图标设置、旧版触摸键盘、微软拼音兼容模式、系统自带图片查看器。
- 2.0.3 修复：系统自带图片查看器不再直接改写受 Windows 保护的 `FileExts\...\UserChoice` 注册表项（原写法会报 Access denied），改为与默认浏览器相同的流程——注册并启用后弹出确认框、打开系统「默认应用」设置页由用户确认。
- 2.0.4 增强“桌面图标设置”：额外将桌面排序方式设为“项目类型”，并启用“自动排列图标”“将图标与网格对齐”。
- 2.0.5 修正：桌面排序改用原生 `System.ItemType`（GUID 28636AA6-953D-11D2-B5D6-00C04FD918D0，PID 11）升序，此电脑强制排在最前；主窗口初始化大小调整为 960×785。
- Chromium 静默安装实测成功（由界面按钮触发），安装版本 `159.0.8154.112`。
- KMS 授权检测已实测：本机 `OEM:DM` 被判定为非 VL/VOL 并拒绝执行，未调用 `slmgr`；`Volume:GVLK`、`Volume:MAK`、`VOLUME_KMSCLIENT`/`VOLUME_MAK` 描述均判定为可执行。
- 重启（含启动设置）、时间同步、SmartScreen、输入法等会修改本机活跃状态的系统级操作未在构建验证中主动执行，需在目标机器上以管理员身份使用。

---

## 八、关于作者

- 作者：kut
- 主页：<https://soft.kut.hn.cn/>
- GitHub：<https://github.com/GYZsoftware>
- Gitee：<https://gitee.com/kut2005503>
- 邮箱：<kut@kut.hn.cn>
- 本软件采用 AI 辅助开发，使用 deepseek-v4.1-flash + deepseek harness。
