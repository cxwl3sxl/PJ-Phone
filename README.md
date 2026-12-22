# PJ-Phone

**把分机电话装进电脑：一部跨平台 SIP 软电话，附带可复用的 C# SDK。**

*A cross-platform SIP softphone built on PJSIP, with a reusable C# SDK.*

PJ-Phone 基于 [PJSIP](https://www.pjsip.org/) 协议栈，界面使用 .NET 8 + Avalonia 编写，一套代码面向 Windows / Linux / macOS。它适合通信测试、线路巡检和需要在 .NET 程序里集成 SIP 通话能力的场景。



## 功能

- **SIP 注册与通话**：填写服务器地址（端口默认 5060）、分机号和密码即可注册上线，支持拨号、接听、挂断。
- **多分机同时在线**：每个分机一个独立窗口，在线状态、通话时长、服务器信息一目了然，适合并排盯多条线路。
- **分机档案（Profile）**：名称、号码、服务器、端口、录音与自动播放等设置可保存，下次打开直接用。
- **通话录音**：可按分机开启，录音保存为 WAV 文件（16 kHz 单声道 16-bit PCM），方便复盘核对。
- **通话中播放音频**：接通后可向通话中播放录制好的音频文件（同上格式），可用于测试提示音、自动应答语等。
- **自动化呼叫 / 接听**：可把分机编成呼叫组与接听组，按设定的间隔自动拨打、按设定的时长自动接听保持，适合并发验证和线路连通性巡检。自动化接管时界面会显示「机器人已接管」提示。
- **C# SDK（`PJ.SoftPhoneSdk`）**：把登录、呼叫、接听、挂断、播放音频、设置录音目录封装成简洁接口（`IPhone`），注册状态、来电、接通、挂断均有事件通知，可直接集成到自己的 .NET 程序中。

## 快速开始

前提：你需要一个可用的 SIP 服务器和分机账号（例如公司内部 IP 交换机、FreeSWITCH、Asterisk 等环境）。PJ-Phone 是软电话终端，本身不是运营商线路，不能直接拨打普通手机号。

目前仓库暂未提供现成安装包，需要从源码构建。安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) 后：

```bash
git clone https://github.com/cxwl3sxl/PJ-Phone.git
cd PJ-Phone
dotnet build PJ-Phone.sln
dotnet run --project SoftPhone/SoftPhone.csproj
```

打开后新建一个分机档案，填入服务器地址、端口（默认 5060）、分机号和密码，看到在线状态后即可拨号。需要录音时，在档案设置里打开录音开关。

## 项目结构

| 目录 | 说明 |
| --- | --- |
| `SoftPhone/` | GUI 主程序（.NET 8 + Avalonia） |
| `PJ.SoftPhoneSdk/` | 可复用的 C# SDK，封装 SIP 登录、呼叫与事件 |
| `PJ-Phone/` | 另一套 UI 工程 |

## 适合谁

- **通信 / 运维工程师**：测线路、测交换机、做并发呼叫验证，一台电脑顶一排座机。
- **.NET 开发者**：想给自己的程序加上 SIP 通话能力，可参考或复用 SDK。
- **爱折腾的玩家**：实验室里搭了 SIP 服务器，想找个开源软电话玩玩、改改。

如果你想要的是开箱即用的消费级通话软件，它现在还不是那个形态：没有安装包、需要自己构建，也需要你有 SIP 账号。

## 参与贡献

欢迎提 Issue 和改进意见。项目还在快速迭代中，功能与构建方式以仓库最新代码为准。

## 许可证

本项目采用 [GNU General Public License v2.0 or later](LICENSE) 开源。你可以自由使用、修改和分发本项目，包括用于商业用途；但分发本项目或其衍生作品（包括打包好的二进制成品）时，必须同样以 GPL 开源并提供对应源码。

底层 SIP 协议栈 PJSIP 本身为 GPL / 商业双授权，本项目按其 GPL 路线分发。第三方组件及各自许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。如需将本项目或其 SDK 用于闭源商业产品，请先取得 PJSIP 的商业授权（licensing@teluu.com）。
