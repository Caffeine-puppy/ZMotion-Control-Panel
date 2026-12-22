# ZMotion Control Panel

ZMotion Control Panel 是一款基于 C# 和 Windows Forms 的正运动（ZMotion）控制器调试工具。它通过以太网连接控制器，在一个窗口中完成三轴运动操作、参数配置和数字 I/O 监控，并根据采集到的轴位置绘制 XY 运动轨迹。

> A C# WinForms tool for commissioning ZMotion controllers over Ethernet, with XYZ motion control, XY trajectory plotting, and digital I/O monitoring.

## 主要功能

- **控制器连接** · 搜索局域网内的 ZMotion 控制器，按 IP 连接并显示连接状态。
- **三轴控制** · 支持 X、Y、Z 轴点动、相对和绝对定位、回原点、轴使能控制和轴状态查询。界面中的 X、Y、Z 分别对应控制器轴号 `2`、`3`、`4`。
- **XY 插补与轨迹** · 支持直线、三点圆弧和圆心插补，实时绘制 XY 位置轨迹。
- **运动参数** · 配置低速、中速和高速档位的速度、加减速度及 S 曲线参数，以及轴类型、脉冲当量、原点和限位输入。
- **数字 I/O** · 查看原点和正负限位输入，监控并切换界面上已映射的数字输出。

## 构建与运行

1. 在 Windows 上使用装有 **.NET 桌面开发**工作负载和 **.NET Framework 4.8 目标包**的 Visual Studio 打开 [`ZmotionProject.sln`](ZmotionProject.sln)，然后还原 NuGet 包。这些依赖在 [`packages.config`](ZmotionProject/packages.config) 中声明，包括 SunnyUI、SqlSugar 和 Newtonsoft.Json。
2. 在 SQL Server 中准备 `zmotion` 数据库，并默认使用 Windows 身份验证连接 `localhost`。需要指定其他连接时，可在启动前设置环境变量 `ZMOTION_CONNECTION_STRING`。程序启动时会读取配置表，需要提前建表并录入与设备匹配的参数。

   | 配置表 | 所需数据 |
   | --- | --- |
   | `zmotionConfig` | `mode` 分别为 `慢速`、`中速`、`高速` 的三条记录。字段定义见 [`SpeedConfigEntity.cs`](ZmotionProject/Entity/SpeedConfigEntity.cs)。 |
   | `LimitHomeConfig` | 轴号 `2`、`3`、`4` 各一条记录。字段定义见 [`LimitHomeConfig.cs`](ZmotionProject/Entity/LimitHomeConfig.cs)。 |

3. 生成项目，将 ZMotion SDK 的 `zauxdll.dll`、`zmotion.dll` 和非空的 `errorMessage.txt` 放到 `ZmotionProject.exe` 同目录。原生 DLL 的位数需与进程一致。错误码文件的每个有效行以十进制错误码开头，后接空格和说明。
4. 启动程序，在 IP 下拉框中选择控制器并点击 **连接**。连接时程序会应用限位配置。发出运动指令前，核对轴号、脉冲当量、I/O 接线及输入反向设置。

## 源码导航

- [`Form1.cs`](ZmotionProject/Form1.cs) 处理界面操作、状态刷新和轨迹绘制。
- [`Motion/`](ZmotionProject/Motion/) 封装控制器连接、轴运动及 I/O 操作。
- [`Zmcaux.cs`](ZmotionProject/Zmcaux.cs) 声明 ZMotion 原生 SDK 的 P/Invoke 接口。
- [`Entity/`](ZmotionProject/Entity/) 和 [`Help/SqlHelp.cs`](ZmotionProject/Help/SqlHelp.cs) 定义配置模型及数据库访问。
