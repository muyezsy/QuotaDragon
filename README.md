# QuotaDragon · 青芽

一只住在 Windows 桌面上的小龙。**戳一下，查看当前 Codex 的剩余额度和重置时间。**

<p align="center"><img src="docs/jade.gif" width="248" alt="青芽会眨眼、思考、挥手和打盹"></p>

<p align="center"><a href="https://github.com/muyezsy/QuotaDragon/raw/main/downloads/QuotaDragon-win-x64.zip"><b>下载 Windows x64 免安装版</b></a> · <a href="docs/skins.md">制作角色包</a> · <a href="#从源码构建">从源码构建</a></p>

## 第一次使用

1. 在 Windows 10 / 11 x64 上安装 Codex，并用 ChatGPT 账号登录。程序依赖 .NET Framework 4.8。
2. 下载免安装包，解压后双击 `QuotaDragon.exe`。这是个人项目，当前版本未进行代码签名。
3. 在桌面右下角找到青芽。点她一次，等气泡显示本次查询的结果。点气泡即可收起，也可等它在 8 秒后消失。

| 想做什么 | 如何操作 |
| --- | --- |
| 查额度 | 左键单击。查询期间重复点击会复用本次请求 |
| 移动 | 按住左键拖动，松开后自动记住位置 |
| 换表情 | 右键选择“表情”，可选自动反应或固定表情 |
| 换角色 | 右键选择“选择角色”，支持静态图片和[本地 PNG 动画包](docs/skins.md) |
| 减少干扰 | 在右键菜单调整大小、取消置顶、暂停动画或隐藏到托盘 |
| 找回桌宠 | 单击托盘图标或再次运行程序。也可以从托盘菜单移回右下角 |

## 八种表情

青芽的头发、角、眼睛、手臂、翅膀和尾巴由 WPF 矢量图形分层绘制。查询时她会思考，查到充足的余量时会挥手。任一有效周期只剩 15% 或更少、查询失败或周期已过时，她会露出担心的表情。拖动她试试，还会有别的反应。

![从左至右依次为微笑、开心、眨眼、惊讶、思考、气鼓鼓、打盹、担心](docs/expressions.png)

## 额度从哪里来

查询时，程序通过标准输入输出调用本机 [Codex App Server](https://learn.chatgpt.com/docs/app-server) 的 `account/rateLimits/read`。优先使用 `rateLimitsByLimitId.codex`，兼容旧的 `rateLimits`。每个周期独立显示剩余比例和本地重置时间。缺失或过期的数值显示为“—”。气泡内倒计时在本机计算。

账号是否与 ChatGPT 共享使用额度，请以产品设置和 [OpenAI 共享额度说明](https://help.openai.com/en/articles/20001625-understanding-chatgpt-and-codex-shared-usage-limits) 为准。剩余比例无法换算为固定消息条数。

- 空闲时不轮询。查询完成后关闭本次启动的子进程。桌宠不发起模型对话、不购买积分、不消耗重置机会。
- 由 Codex 管理登录。桌宠不解析凭据，不读取聊天记录或浏览器 Cookie。正式版不写额度日志。
- 窗口位置、表情等偏好保存在 `%LOCALAPPDATA%\QuotaDragon\preferences.json`，本地动画包放在同目录的 `Skins` 下。
- 下载版不会修改代理、设置登录自启动或创建计划任务。需要随登录启动时，可自行把程序快捷方式放入 Windows 启动文件夹。

## 从源码构建

在 Windows PowerShell 或 PowerShell 7 中进入仓库根目录，运行

```powershell
.\Build.ps1
```

脚本使用 Windows 自带的 .NET Framework 64 位 C# 编译器，先绘制图标，再生成单文件 `QuotaDragon.exe`。全部源码和内置角色均在仓库中，构建不需要下载组件。

开发时可运行以下命令执行窗口测试。测试版会读取一次真实额度，并在它所在的目录写入测试截图和日志。请勿将这些文件公开。

```powershell
.\Build.ps1 -Smoke -Target .\DragonTest.exe
Start-Process -FilePath .\DragonTest.exe -Wait
Get-Content -LiteralPath .\smoke.log -Tail 15
```

| 文件 | 用途 |
| --- | --- |
| `Jade.cs`、`Skin.cs` | 内置角色分层绘制、表情状态和本地动画包 |
| `Pet.cs`、`Bubble.cs` | 透明窗口、鼠标交互、托盘和额度气泡 |
| `Feed.cs` | 定位本机 Codex、读取额度、解析周期 |
| `Render.cs`、`docs/MakeDemo.cs` | 生成程序图标、表情图和演示 GIF |
| `Tests.cs`、`Smoke.cs` | 数值边界测试和窗口集成测试 |

本项目参考 [ArkMates](https://github.com/ShangGuanPeiYin/ArkMates) 的本地角色管理和动作回退思路，独立实现 WPF 渲染与交互。不包含游戏模型或素材。本项目与 OpenAI、ArkMates 无官方关联。
