# Voids

Voids 是一款本地运行的 **Arcaea 谱面生成工具**。你可以批量生成黑线雨和方块雨，用贝塞尔曲线改变 BPM，或把已有的 Tap、Hold 和实心 Arc 转成虚空弧轮廓。生成的谱面片段可直接复制到编辑器，也可以保存为文本文件。

[下载最新版本](https://github.com/MoYiZiPhilament/Voids/releases/latest) · [Web API 文档](VoidsWeb/README.md#api) · [Apache-2.0](LICENSE)

## 下载与运行

桌面版和网页版使用同一个生成库。从 [Releases](https://github.com/MoYiZiPhilament/Voids/releases/latest) 选择一个 Windows x64 压缩包，安装对应的 [.NET 10 运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)，再完整解压 ZIP。

| 版本 | 在 Releases 中选择 | 所需运行时 | 启动方式 |
| --- | --- | --- | --- |
| 桌面版 | `VoidsApplication_*_win-x64.zip` | .NET Desktop Runtime 10 | 双击 `VoidsApplication.exe`，无需启动 Web 服务 |
| 网页版 | `VoidsWeb_*_win-x64.zip` | ASP.NET Core Runtime 10 | 运行 `VoidsWeb.exe`，在浏览器打开 [localhost:8801](http://localhost:8801/) |

网页版只监听本机。在控制台按 `Ctrl+C` 可停止服务。两个程序各自暂存最近 20 条结果，退出后清空，请及时保存要保留的谱面。

## 把一个 Tap 变成四条弧

1. 切换到 **反序列化**，在左侧粘贴 `(1000,2);`。
2. 勾选 **启用 TimingGroup**，保持 **是否为 Designant** 关闭。
3. 点击 **读取并生成**。右侧会输出四条弧，组成一个持续 20 毫秒的矩形轮廓。

```text
timinggroup(){
  arc(1000,1020,0.05,0.05,s,-0.20,-0.20,0,none,true);
  arc(1000,1020,0.45,0.45,s,-0.20,-0.20,0,none,true);
  arc(1000,1000,0.05,0.45,s,-0.20,-0.20,0,none,true);
  arc(1020,1020,0.05,0.45,s,-0.20,-0.20,0,none,true);
};
```

前两条弧画出左右两边，后两条弧在起点和终点封口。把输入换成 `hold(1000,2000,2);`，轮廓就会从第 1 秒持续到第 2 秒。

## 三种生成方式

| 页面 | 用法 |
| --- | --- |
| **ArcRain 生成** | 选择界内黑线雨、界外黑线雨、界外方块雨或轨道黑线雨。起止时间、步进和时长均以毫秒计。方块雨另有间距和大小，留空时分别取 `0.5` 和 `0.25`，填 `0` 会保留零值。 |
| **Timing 生成** | 输入起止时间、起止 BPM、分割数量和拍数，从 25 种缓动中选择曲线。分成 4 段会得到含首尾在内的 5 条 `timing` 语句。默认的 `OutBack` 可能让 BPM 短暂越过目标值。需要线性变化时选 `Linear`。 |
| **反序列化** | 将 Tap、Hold 和 Arc 用分号分隔后粘贴进来。Tap 和 Hold 各生成 4 条弧，实心 Arc 生成 12 条弧。已有的 Void 和 Designant 弧保留原类型与弧点。 |

ArcRain 和反序列化都可以将新生成的弧设为 `Designant`，也可以将整个输出包进一个 `TimingGroup`。

> **粘贴分组谱面时，请只复制花括号内的语句。** 反序列化不会展开已有的 `timinggroup`。它会跳过无法识别的语句，只有整段都未识别时才显示警告。

## 从源码运行

在 Windows 上安装 [.NET 10 SDK](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)，从 `Voids.sln` 所在目录构建并运行控制台示例。

```powershell
dotnet build Voids.sln
dotnet run --project VoidsConsole
```

启动桌面版用 `dotnet run --project VoidsApplication`，启动网页版用 `dotnet run --project VoidsWeb`。两端可以独立运行。

### 在 C# 中调用

引用 [VoidsLibrary](VoidsLibrary/VoidsLibrary.csproj) 即可直接生成谱面。核心库不依赖第三方包。[ChartGenerator](VoidsLibrary/Generation/ChartGenerator.cs) 提供 `Generate`、`GenerateTimings` 和 `Voidlize` 三个入口。下面的代码会生成与上面示例相同的四条弧。

```csharp
using System;
using VoidsLibrary.Generation;

var result = ChartGenerator.Voidlize("(1000,2);", useTimingGroup: true);
Console.WriteLine(result.Text);
```

更多示例见 [VoidsConsole](VoidsConsole/Program.cs)。通过 HTTP 调用时，请参阅 [VoidsWeb 的请求与响应示例](VoidsWeb/README.md#api)。

## 发布新版本

将版本标签推到 GitHub 后，[Release 工作流](.github/workflows/release.yml) 会在 Windows 上构建解决方案并运行 `VoidsConsole`。检查通过后，它会分别打包桌面版和网页版，生成发布说明，并把两个 win-x64 ZIP 附到同一个 Release。

在准备发布的提交上创建一个未使用过的标签。例如，发布 `1.6.0a` 可以运行以下命令。

```powershell
git tag -a 1.6.0a -m "Voids 1.6.0a"
git push origin refs/tags/1.6.0a
```

- `1.6.0a` 和 `1.6.0` 发布为正式版。带连字符的 `1.6.0-rc.1` 发布为预发布版。可加小写 `v` 前缀，程序和 ZIP 文件名会省略这个前缀。
- 标签决定发布包中的版本号，无需手改源码。普通分支推送不会发版，已有 Release 不会被覆盖。
- 仅需试包时，在 [Actions → Release](https://github.com/MoYiZiPhilament/Voids/actions/workflows/release.yml) 点击 **Run workflow**。可以填写模拟标签，留空则使用 Web 项目默认版本。手动运行只生成可下载的构建产物，不创建标签或 Release。

## 许可证与图标来源

Voids 的源代码采用 [Apache License 2.0](LICENSE)（`Apache-2.0`）授权。

项目图标取自以下四张《游戏王》OCG 卡图。点击卡名可查看官方卡片数据库中的对应条目。

| 项目 | 图标文件 | 原卡名 |
| --- | --- | --- |
| VoidsApplication | [桌面图标](VoidsApplication/6fba4-ye7dj-001.ico) · [包图标](VoidsApplication/14098.png) | [オルフェゴール・トロイメア](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=14098&ope=2&request_locale=ja) |
| VoidsWeb | [网页图标](VoidsWeb/wwwroot/20947.png) · [包图标](VoidsWeb/20947.png) | [オルフェゴール・ガラテアi](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=20947&ope=2&request_locale=ja) |
| VoidsLibrary | [包图标](VoidsLibrary/20948.png) | [宵星の騎士エンリルギルス](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=20948&ope=2&request_locale=ja) |
| VoidsConsole | [包图标](VoidsConsole/15010.png) | [宵星の騎士ギルス](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=15010&ope=2&request_locale=ja) |

上述卡图及其衍生图标的权利归各自权利人所有，不在本项目的 Apache-2.0 授权范围内。
