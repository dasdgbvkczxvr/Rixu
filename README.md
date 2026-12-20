# 日序 · Rixu

**[下载 Windows 版（ZIP，解压即用）](https://github.com/dasdgbvkczxvr/Rixu/archive/main.zip)**　·　[版本说明](https://github.com/dasdgbvkczxvr/Rixu/releases/latest)　·　[使用指南](docs/guide.txt)　·　[反馈问题](https://github.com/dasdgbvkczxvr/Rixu/issues)

下载后解压，打开 `Rixu-main` 文件夹，双击 **`日序.exe`** 即可。普通用户无需编译，`src` 目录里是对应的完整源码。

免安装、免登录，数据保存在本机。需要 Windows 和 .NET Framework 4.8。程序未做数字签名。

## 给明天留一条安排

我知道明天要剪完一条视频，却说不准几点能开始。所以我给自己做了一本按天记事的 Windows 日历。

点一个日期，写下想做的事。第二天打开日序，它就出现在「今天」。遇到有具体时间的直播，再单独设提醒。

![按天显示的 12 月，21 日的剪辑任务和晚间直播，以及跨三天的拍摄安排](docs/images/calendar.png)

## 一天怎么用

| 页面 | 可以做什么 |
| --- | --- |
| 任务 | 打开「今天」查看安排和习惯。长期项目放进「计划」，拆成可单独勾选的子任务。 |
| 日历 | 按月或周浏览，点日期写备注、任务和事件。跨天任务连起来显示，完成时只勾一次。内置 20 项可编辑的文化节庆。 |
| 四象限 | 把未分配的任务按重要和紧急程度分类，拖动即可调整。 |
| 番茄钟 | 从任务或习惯开始专注。用倒计时或正计时，把用过的时间记下来。 |
| 习惯 | 设定周期、结束日和打卡目标。关联计时后，专注分钟数会累计到时长目标。 |

![同一条剪辑任务在第二天出现在「今天」](docs/images/today.png)

<details>
<summary>查看四象限、番茄钟和习惯</summary>

![按轻重缓急排列任务](docs/images/matrix.png)
![关联剪辑练习的 25 分钟番茄钟](docs/images/focus.png)
![每周习惯和打卡记录](docs/images/habits.png)

</details>

以上截图使用演示数据。第一次打开时可以从一条空清单开始。

## 使用前了解这几件事

- 提醒需要日序保持运行。想关闭窗口后继续提醒，可在设置中开启收至系统托盘。
- 数据保存在 `%LOCALAPPDATA%\RiXuPlanner`，使用本机 XML 文件，没有云同步或加密。换机或更新前可在设置中导出备份。请勿在公开反馈中上传个人备份。
- 节日按当地日历日显示，部分活动只记传统日期或开幕日。[日期依据](docs/festivals.txt)

<details>
<summary>核对 1.0 版日序.exe 的 SHA-256</summary>

在解压后的程序目录中打开 PowerShell，运行 `Get-FileHash -LiteralPath .\日序.exe -Algorithm SHA256`。本版程序的校验值如下。

```text
B378AEEF9803A7C0693FD4AD4821AC0E6288AF14775A622F51757863DDC8AB7C
```

</details>

## 从源码构建

在 64 位 Windows、.NET Framework 4.8 和 PowerShell 下，进入项目根目录执行下列命令。构建脚本使用系统的 C# 编译器和 WPF 程序集，无需下载第三方依赖。

```powershell
Set-Location .\src
.\build.ps1
.\Rixu.exe
```

发放的 `日序.exe` 由 `Rixu.exe` 改名得到。要运行检查，在同一个 `src` 目录执行下列命令。

```powershell
.\build.ps1 -Test
.\smoke.ps1
```

第一组检查日期、存储、计时和界面。第二组通过实际控件添加任务与习惯、开始专注并重新加载，需在可用的 Windows 桌面会话中运行。结果写入 `checks.log` 和 `smoke.log`，测试读写独立的 `samples` 目录。

## 关于这个项目

这是我第一次把自己和 AI 一起做的 Windows 工具开源。我提出日常使用中的需求，决定功能取舍，自己试用。AI 协助编写代码、测试和整理发布材料。欢迎在 Issues 里告诉我哪一步用起来不顺手。

日序使用 [GNU GPL 第 3 版](LICENSE)（`GPL-3.0-only`）。你可以使用、研究、修改和分享。对外分发改版时，请按同一许可向接收者提供相应源码并保留许可声明。软件按现状提供，不附带担保。
