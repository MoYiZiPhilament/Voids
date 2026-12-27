# AGENTS.md

Voids 是基于 .NET 10 的 Arcaea 谱面生成工具。核心库 `VoidsLibrary` 没有第三方依赖。Web 和 WPF 都直接引用它，桌面端无需启动 Web 服务。修改项目约定时，同步根目录的 `AGENTS.md` 和 `CLAUDE.md`。

## 按功能找入口

Web 和 WPF 共用 [ChartGenerator](VoidsLibrary/Generation/ChartGenerator.cs) 的三个入口。请求和效果标识在 [Generation](VoidsLibrary/Generation/)，参数映射、默认值回退、生成与序列化由核心库处理。[ChartResult](VoidsLibrary/Generation/ChartResult.cs) 只包含方法名、条数、文本和可选警告。编号、暂存和界面提示由两端各自处理。

| 功能 | 共享入口与底层算法 | Web 接口 | WPF 方法 |
| --- | --- | --- | --- |
| ArcRain | `Generate` → [ArcUtils](VoidsLibrary/Utils/ArcUtils.cs) → `ChartUtils.SerializeArcs` | `POST /api/generate` | `Generate` |
| Timing | `GenerateTimings` → [TimingUtils](VoidsLibrary/Utils/TimingUtils.cs) 的 `BezierTimings`、`SerializeTimings` | `POST /api/timing` | `GenerateTimings` |
| 虚空化 | `Voidlize` → [ChartUtils](VoidsLibrary/Utils/ChartUtils.cs) 的 `ParseChart`、`Voidlize`、`SerializeArcs` | `POST /api/voidlize` | `Voidlize` |
| 取回结果 | 两端各自暂存最近 20 条 | `GET /api/results/{id:guid}` | `TryGetResult` |

- **ArcRain** 的 [GenerateRequest](VoidsLibrary/Generation/GenerateRequest.cs) 沿用 Web 字段名。`Param1` 是步进，`Param2` 是时长（毫秒）。步进须为正，结束时间不能早于开始时间。仅 `cube` 使用 `Param3`（间距）和 `Param4`（大小）。为 `null` 时分别取 `ArcUtils.DefaultCubeDistance`（0.5）和 `DefaultCubeScale`（0.25），显式填写的 `0` 要保留。两端的输入提示也读取这两个常量。
- **Timing** 按贝塞尔曲线改变 BPM。分段数须为正，输出含首尾共 `segments + 1` 条。`BezierTimings` 返回 `ICollection<ITimingPoint>`，可直接交给 `SerializeTimings`。两端都从 `TimingUtils.BezierType` 读取选项，初始选中 [TimingRequest.DefaultEasing](VoidsLibrary/Generation/TimingRequest.cs)（`OutBack`）。API 仍须传 `easing`，解析时忽略大小写。新增缓动时同步枚举和控制点。
- **虚空化** 的 Web 请求用 `text/plain` 传谱面，`isDesignant`、`useTimingGroup` 走查询串。只有未识别出任何物件时才给出警告。ArcRain 和虚空化支持将输出整体包进一个 `TimingGroup`，条数不计分组首尾。

## 谱面兼容规则

- **新增物件**时，在 `VoidsLibrary/ChartObject/` 定义接口和实现，按需组合 `VoidsLibrary/Interface/` 下的接口。`IChartObject.Timing` 以毫秒计。可克隆类型提供强类型 `Clone()`，由显式实现的 `ICloneable.Clone()` 转发。
- **参数校验**复用 [ChartValidation](VoidsLibrary/ChartObject/ChartValidation.cs)。轨道范围为 0–5。`Hold` 和 `Arc` 构造时通过 `SetTiming` 检查 `Timing <= EndTiming`。`TimingPoint` 时间非负，`SetBpmBeats` 要求 BPM 非零时拍数非零。分别给成对属性赋值会绕过组合校验。
- **虚空化**通过 `IVoidable.ToVoids` 生成轮廓。Tap 和 Hold 各生成 4 条弧，分别持续 20 ms 和整个 Hold 时长。实心 Arc 生成 12 条弧。轨道矩形和实心弧轮廓分别由 [VoidShapes](VoidsLibrary/ChartObject/VoidShapes.cs) 的 `LaneRectangle` 和 `ArcOutline` 构建。`isDesignant` 为真时新弧用 Designant，否则用 Void。已有的非实心弧会深拷贝并保留原类型。
- **序列化**以 [Arc.ToString()](VoidsLibrary/ChartObject/Arc.cs) 为准。文本中 `easing` 位于 `endX` 与 `startY` 之间，和构造参数顺序不同。浮点数按 `InvariantCulture` 的 `F2` 输出。省略值为 `1` 的平滑度和空的 `arctap` 列表。Void、Solid、Designant 分别写作 `true`、`false`、`designant`。
- **单条解析**由具体类实现 `IParseable<T>`，如 `Tap : IParseable<Tap>`。固定字段语句复用 [ChartParsing](VoidsLibrary/ChartObject/ChartParsing.cs) 的 `ParseFields`。`ChartParsing.TryParse` 通过 `T.Parse` 调用具体实现，遇到 `FormatException` 或 `ArgumentException` 时，`TryParse` 返回 `false`。
- **批量解析**用 `ParseChart` 按分号切分，去掉空片段和首尾空白，按首字符选择解析器。只识别 Tap、Hold、Arc，跳过其他片段。`TimingPoint` 可单独解析。`TimingGroup` 只用于分组输出，`Voidlize` 不会展开分组。例如粘贴 `timinggroup(){(25,1);(120,3);};`，当前只会识别第二个 Tap。

## Web 与 WPF 注意事项

- **Web 只监听本机**。[Program.cs](VoidsWeb/Program.cs) 用 `UseUrls` 绑定 `http://localhost:8801`，并注册页面与 API。谱面输入只作文本解析，禁止执行或用作文件路径。暂存结果重启即失效，Web 取回接口没有鉴权，勿存敏感信息。
- [ChartPage](VoidsWeb/ChartPage.cs) 通过 `GET /` 和 `GET /20947.png` 显式提供页面和图标，向 [index.html](VoidsWeb/wwwroot/index.html) 注入版本、缓动选项和方块默认值。保留 `ResolveWwwrootFile` 从内容根目录到程序输出目录的回退。
- [ChartEndpoints](VoidsWeb/Api/ChartEndpoints.cs) 处理 HTTP 绑定、状态码和[响应格式](VoidsWeb/Api/Responses.cs)。ArcRain 和 Timing 的参数异常返回 HTTP 400，找不到结果返回 404。虚空化首次响应带 `warning`，按编号取回统一返回 `id/method/count/text`。[ResultStore](VoidsWeb/Api/ResultStore.cs) 按插入顺序淘汰旧结果，读写都要加锁。接口示例见 [VoidsWeb/README.md](VoidsWeb/README.md)。
- WPF 的 [ChartDispatch](VoidsApplication/ChartDispatch.cs) 在 UI 线程直接调用核心库并暂存结果。[MainWindow.xaml.cs](VoidsApplication/MainWindow.xaml.cs) 读取表单、显示结果和状态栏提示，`Checked` 可能在控件初始化完成前触发，保留判空。布局见 [MainWindow.xaml](VoidsApplication/MainWindow.xaml)，样式见 [App.xaml](VoidsApplication/App.xaml)。图标 `6fba4-ye7dj-001.ico` 需同时配置 `ApplicationIcon` 和 WPF `Resource`。

## 编码与验证

- 遵循 `.editorconfig`。使用 UTF-8、CRLF、4 空格缩进，清理行尾空白并保留文件末尾换行。C# 使用文件范围命名空间、显式访问修饰符，优先用 `var`，省略 `this.`。属性校验参考 `Tap.Lane` 的 `field` 写法。
- 普通注释和 XML 文档注释都采用中文在前、英文在后的单行格式，如 `/// <summary>生成轮廓 / Generates an outline.</summary>`。提交说明用简短中文。

在 Windows 上使用 .NET 10 SDK，从解决方案根目录按需运行以下命令。同时调试两端时，分别在两个终端启动。

```powershell
dotnet build Voids.sln
dotnet run --project VoidsConsole
dotnet run --project VoidsWeb
dotnet run --project VoidsApplication
```

- **改动核心库后**运行 [VoidsConsole](VoidsConsole/Program.cs)。控制台保留原有示例，直接检查共享生成入口，失败时抛出异常。Cube 应生成 32 条弧，检查默认值与显式零值。4 段 OutBack 应输出 5 条语句。混合输入应识别 3 条语句并生成 20 条弧（4 + 4 + 12），分组后共 22 行。无法识别的输入应有警告。
- **改动公共行为后**用同一组输入分别验证 Web 和 WPF，覆盖正常输出、无效输入、Designant、TimingGroup 和结果取回。随机效果核对数量、类型和结构，确定性输出可直接比对文本。交付时说明实测结果和未验证项。

## 发版

[发布工作流](.github/workflows/release.yml) 在推送新版本标签时运行。`1.6.0a`、`1.6.0` 和带小写 `v` 前缀的写法均发布为正式版，形如 `1.6.0-rc.1` 的标签发布为预发布版。标签删除、移动和普通分支推送不发布。手动运行只生成试用包。

[打包脚本](scripts/Build-Release.ps1) 在构建时用标签覆盖版本，去掉开头的 `v`。`Version`、`AssemblyVersion`、`FileVersion` 保持纯数字，`InformationalVersion` 带后缀。`IncludeSourceRevisionInInformationalVersion` 保持 `false`。Web 和 WPF 从各自程序集读取产品版本，脚本只改发布目录内的 Web README。普通本地构建仍以各 `.csproj` 为准，更新默认值时同步检查 [Web README](VoidsWeb/README.md)。

工作流在 Windows 上构建解决方案、运行 VoidsConsole，并将两个 win-x64 ZIP 作为构建产物保留 7 天。只有发布任务拥有 `contents: write`，它会核对标签仍指向本次构建的提交，并跳过已有 Release。验证打包时可用 `workflow_dispatch` 试包。

本地打包前将 PowerShell 变量 `$version` 设为目标版本（含后缀）。在 PowerShell 7.3 及以上可运行 `./scripts/Build-Release.ps1 -Tag $version -OutputDirectory "../Publish/$version"` 复现 CI 打包，输出目录需为空。两个程序分别输出到上级目录的 `Publish/` 下，仓库内的 `publish/` 存放历史包。

如需按项目文件中的默认版本单独发布，仍可使用以下命令。

```powershell
dotnet publish VoidsWeb -c Release -r win-x64 -o "../Publish/$version/VoidsWeb"
dotnet publish VoidsApplication -c Release -r win-x64 -o "../Publish/$version/VoidsApplication"
```
