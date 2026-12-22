# ZMotion Control Panel

ZMotion Control Panel 是一款基于 C# 和 Windows Forms 的正运动（ZMotion）控制器调试工具。它通过以太网连接控制器，在一个窗口中完成三轴运动操作、参数配置和数字 I/O 监控，并根据采集到的轴位置绘制 XY 运动轨迹。

> A C# WinForms tool for commissioning ZMotion controllers over Ethernet, with XYZ motion control, XY trajectory plotting, and digital I/O monitoring.

## 主要功能

- **控制器连接** · 搜索局域网内的 ZMotion 控制器，按 IP 连接并显示连接状态。
- **三轴控制** · 支持 X、Y、Z 轴点动、相对和绝对定位、回原点、轴使能控制和轴状态查询。界面中的 X、Y、Z 分别对应控制器轴号 `2`、`3`、`4`。
- **XY 插补与轨迹** · 支持直线、三点圆弧和圆心插补，实时绘制 XY 位置轨迹。
- **运动参数** · 配置低速、中速和高速档位的速度、加减速度及 S 曲线参数，以及轴类型、脉冲当量、原点和限位输入。
- **数字 I/O** · 查看原点和正负限位输入，监控并切换界面上已映射的数字输出。

## 项目背景

这套上位机用于调试搭载正运动 **ZMC308B** 控制器的三轴实训台。调试一条 XY 圆弧轨迹时，操作人员需要先确认各轴的原点和限位信号，再选择速度档位、输入坐标，最后查看两轴联动的轨迹。主窗体把这些操作放在一起，方便对照参数、轴状态和运动结果。

实训台还装有工业相机和环形光源。当前源码覆盖三轴运动控制、参数管理和 I/O 监控，未集成 VisionMaster、视觉定位或 OCR。

## 主界面与轴号

左侧显示 XY 轨迹、点动方向和速度档位，右侧按用途分成四个选项卡。底部日志记录操作信息，状态栏显示连接状态和三轴位置。

| 选项卡 | 主要操作 | 调试时可以查看的内容 |
| --- | --- | --- |
| 运动控制 | 连接控制器、切换轴使能、单轴回原点、三轴一键回原点、定位与插补 | 各轴状态码、中文状态说明、使能状态和 XY 轨迹 |
| 限位原点设置 | 按轴设置轴类型、脉冲当量、正负限位和原点输入 | 每个信号对应的输入端口及反向设置 |
| 运动参数设置 | 分别编辑低速、中速、高速三组参数并保存 | 起始速度、运行速度、加速度、减速度、S 曲线和快速减速度 |
| IO监控 | 查看数字输入和输出，点击已映射的输出指示灯切换状态 | 原点、正负限位及输出点的当前状态 |

| 界面轴 | 控制器轴号 | 在本项目中的用途 |
| --- | --- | --- |
| X | `2` | 平面运动，轨迹图横坐标 |
| Y | `3` | 平面运动，轨迹图纵坐标 |
| Z | `4` | 升降运动，代码通过数字输出 `1` 控制抱闸 |

> **接入其他设备前**，请核对轴号、脉冲当量、限位极性和抱闸接线。程序连接成功后会下发限位与原点配置。部分回原点、插补和状态采集代码直接使用轴号 `2 / 3 / 4`，更换轴号时还需检查 [Form1.cs](ZmotionProject/Form1.cs) 和 [控件的 Tag 设置](ZmotionProject/Form1.Designer.cs)。

## 运动控制示例

### 点动与定位

点动按钮使用 `MouseDown` 和 `MouseUp` 事件。按下界面上的方向按钮时，程序读取所选档位的参数并下发连续运动指令，松开时向对应轴发送停止指令。

单轴定位共用“距离/目标”输入框，按钮决定了输入值的含义。假设 X 轴当前坐标为 `20`，输入值为 `5`，两种操作的目标就不同。

| 按钮 | 输入值的含义 | 计算出的目标坐标 |
| --- | --- | --- |
| 相对 | 从当前位置移动的距离 | `20 + 5 = 25` |
| 绝对 | 当前坐标系中的目标位置 | `5` |

以上数字只用于解释坐标关系。实际位移取决于设备的脉冲当量和坐标设置。

### XY 插补与轨迹

支持直线插补、三点画圆弧和圆心插补。调试时可以在左侧轨迹图中查看 XY 两轴联动形成的路径，点击“清除轨迹”后再对比下一次运动。

连接成功后，界面定时器按 **200 ms** 的设定间隔刷新。每次成功读取 X、Y 两轴的位置后，程序将这一对坐标添加到图表中。

## 技术实现

- **界面与交互** · C#、.NET Framework 4.8、Windows Forms 和 SunnyUI。主窗体处理按钮事件、参数校验和状态显示，使用 Chart 控件绘制轨迹。
- **控制器通信** · `BaseMotion` 定义连接、运动和 I/O 接口，`ZMotion` 通过 `Zmcaux.cs` 调用正运动原生函数库。主窗体用 `ZAux_SearchEthlist` 的搜索结果填充 IP 列表，连接时调用 `ZAux_OpenEth`。
- **参数保存** · SqlSugar 将速度档位和轴配置映射到 SQL Server 的两张表。保存速度参数时，程序先校验三组输入，再通过事务写入数据库。
- **错误提示** · `ZMotion` 初始化时读取错误码文件，按返回码查找对应说明。界面同时保留轴状态原始数值，便于对照控制器手册排查问题。

## 构建与运行

1. 在 Windows 上使用装有 **.NET 桌面开发**工作负载和 **.NET Framework 4.8 目标包**的 Visual Studio 打开 [`ZmotionProject.sln`](ZmotionProject.sln)，然后还原 NuGet 包。这些依赖在 [`packages.config`](ZmotionProject/packages.config) 中声明，包括 SunnyUI、SqlSugar 和 Newtonsoft.Json。
2. 在 SQL Server 中准备 `zmotion` 数据库。GitHub 公开版默认通过 Windows 身份验证连接 `localhost`，也可以在启动前设置环境变量 `ZMOTION_CONNECTION_STRING` 指定其他连接。若使用原始工程，请以本地 [`SqlHelp.cs`](ZmotionProject/Help/SqlHelp.cs) 的连接配置为准。程序启动时会读取配置表，需要提前建表并录入与设备匹配的参数。

   | 配置表 | 所需数据 |
   | --- | --- |
   | `zmotionConfig` | `mode` 分别为 `慢速`、`中速`、`高速` 的三条记录。字段定义见 [`SpeedConfigEntity.cs`](ZmotionProject/Entity/SpeedConfigEntity.cs)。 |
   | `LimitHomeConfig` | 轴号 `2`、`3`、`4` 各一条记录。字段定义见 [`LimitHomeConfig.cs`](ZmotionProject/Entity/LimitHomeConfig.cs)。 |

3. 生成项目，将 ZMotion SDK 的 `zauxdll.dll`、`zmotion.dll` 和非空的 `errorMessage.txt` 放到 `ZmotionProject.exe` 同目录。原生 DLL 的位数需与进程一致。错误码文件的每个有效行以十进制错误码开头，后接空格和说明。
4. 启动程序，在 IP 下拉框中选择控制器并点击 **连接**。连接时程序会应用限位配置。发出运动指令前，核对轴号、脉冲当量、I/O 接线及输入反向设置。

### 配置表字段

| 数据表 | 查询依据 | 关键字段 |
| --- | --- | --- |
| `zmotionConfig` | 按 `mode` 读取档位。界面“低速”对应数据库中的“慢速” | `TextBox_lspeed` 起始速度、`TextBox_speed` 运行速度、`TextBox_accel` 加速度、`TextBox_decel` 减速度、`TextBox_sramp` S 曲线、`TextBox_fast` 快速减速度 |
| `LimitHomeConfig` | 按 `axisNum` 读取轴配置 | `axisType` 轴类型、`pulseNum` 脉冲当量、`forwardLimitIo` 正限位、`negativeLimitIo` 负限位、`homeIo` 原点。输入反向标志分别为 `forwardReversed`、`negativeReversed` 和 `homeReversed` |

## 源码导航

- [`Form1.cs`](ZmotionProject/Form1.cs) 处理界面操作、状态刷新和轨迹绘制。
- [`Motion/BaseMotion.cs`](ZmotionProject/Motion/BaseMotion.cs) 定义运动控制接口，[`Motion/ZMotion.cs`](ZmotionProject/Motion/ZMotion.cs) 实现控制器连接、轴运动及 I/O 操作。
- [`Zmcaux.cs`](ZmotionProject/Zmcaux.cs) 声明 ZMotion 原生 SDK 的 P/Invoke 接口。
- [`Entity/`](ZmotionProject/Entity/) 和 [`Help/SqlHelp.cs`](ZmotionProject/Help/SqlHelp.cs) 定义配置模型及数据库访问。
