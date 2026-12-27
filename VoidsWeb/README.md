# VoidsWeb

**版本 / Version：1.5.0a**

谱面虚空弧生成器 · Web 版 / Void arc generator, web edition —— 把 VoidsLibrary 的 `ArcUtils` 随机弧效果生成器、`TimingUtils` 贝塞尔时间轴生成器与谱面文本虚空化包装为本地网页工具：顶部标签切换三个子页（**ArcRain 生成**、**Timing 生成**、**反序列化**），右侧统一输出完整谱面文本。

## 运行要求 / Requirements

- .NET 10 运行时（含 ASP.NET Core）/ .NET 10 runtime with ASP.NET Core
- 支持的现代浏览器 / Any modern browser

## 启动 / Getting started

Windows 下双击 `VoidsWeb.exe`，或命令行运行 / double-click `VoidsWeb.exe`, or run:

```bash
dotnet VoidsWeb.dll
```

然后浏览器打开 / then open:

```
http://localhost:8801
```

在控制台窗口按 `Ctrl+C` 结束服务 / press `Ctrl+C` in the console to stop.

## 使用说明 / Usage

| 界面类型 | ArcUtils 方法 | 参数映射 / Parameter mapping |
|---|---|---|
| 界内黑线雨 | `RandomArcInternalRain` | (timing, endTiming, 参数1, 参数2, isDesignant) |
| 界外黑线雨 | `RandomArcExternalRain` | (timing, endTiming, 参数1, 参数2, isDesignant) |
| 界外方块雨 | `RandomArcCube` | (timing, endTiming, 参数1, 参数2, 参数3, 参数4, isDesignant) |
| 轨道黑线雨 | `RandomArcLowestRain` | (timing, endTiming, 参数1, 参数2, isDesignant) |

参数含义 / Parameter meaning：

- **参数1 · 步进 Step**（必填 / required）：相邻两个效果之间的毫秒间隔 / gap in ms between effects
- **参数2 · 时长 Duration**（必填 / required）：每条弧持续的毫秒数 / duration of each arc in ms
- **参数3 · 间距 Distance**（可选 / optional，仅方块雨 / cube only）：方块与判定区边缘的距离，默认 0.5
- **参数4 · 大小 Scale**（可选 / optional，仅方块雨 / cube only）：方块大小，默认 0.25

起始时间、终止时间、参数1、参数2 为必填；其余可留空使用默认值 / timing, endTiming, param1, param2 are required; the rest fall back to defaults when left empty.

点击「生成」后，全部弧会序列化为 Arcaea 谱面语句（`arc(...);`）显示在右侧文本框，可用工具栏复制或下载。结果同时临时保存在服务内存中（最近 20 条），状态栏显示的 `id` 可用于事后取回 / after clicking Generate, every arc is serialized as an Arcaea chart statement into the text box; results are also kept in the in-memory store (last 20) and can be fetched by id.

两个子页在「是否为 Designant」下方均提供「启用 TimingGroup」开关：开启后导出的全部语句会整体包进一条 `timinggroup(){ ... };` 组语句（Timing 生成页没有该开关）/ the ArcRain and voidlize pages add a "Use TimingGroup" toggle under Designant; when on, the whole export is wrapped into a single `timinggroup(){ ... };` statement.

### Timing 生成 / Bezier timing series

第二个子页：在起止时间内按「分割数量」生成一串 BPM 沿贝塞尔缓动曲线渐变的 `timing(t,bpm,beats);` 语句 / the second page emits a series of `timing(t,bpm,beats);` statements whose BPM follows a cubic-bezier easing curve.

参数含义 / Parameter meaning：

- **起始时间 Timing / 终止时间 EndTiming**（必填 / required）：时间区间，毫秒 / the time range in ms
- **起始BPM StartBpm / 终止BPM EndBpm**（必填 / required）：BPM 在区间内从前者渐变到后者 / BPM eases from start to end
- **分割数量 Segments**（必填 / required）：区间被均分的段数，共生成 分割数量+1 条语句（含首尾两端）/ the range is split into this many segments, producing segments+1 statements
- **小节数 Beats**（必填 / required）：每条语句的每小节拍数，恒定不变 / beats per bar, constant across the series
- **贝塞尔类型 BezierType**：缓动曲线，控制点同 easings.net 的 CSS cubic-bezier 定义（如 `OutBack` = `cubic-bezier(0.34, 1.56, 0.64, 1)`），默认 `OutBack` / easing curve; control points match easings.net, default `OutBack`

例如起始 20000、终止 30000、起始BPM 20、终止BPM 120、分割数量 4、小节数 3、类型 OutBack，输出 / example output：

```
timing(20000,20.00,3.00);
timing(22500,101.63,3.00);
timing(25000,128.74,3.00);
timing(27500,125.96,3.00);
timing(30000,120.00,3.00);
```

### 反序列化 / Voidlize

第三个子页：把整段谱面文本（`Tap (timing,lane);`、`hold(...);`、`arc(...);` 混合，任意换行，分号可省略末尾一个）粘贴进左侧文本框，勾选是否为 Designant，点击「读取并生成」。服务端按 `;` 切分语句、逐条识别为 Tap/Hold/Arc（未识别的语句直接跳过），对每个物件调用 `ToVoids` 后把全部弧输出到右侧文本框；一条语句都没有识别时，状态栏给出警告 / the server splits on `;`, classifies each statement as Tap/Hold/Arc (unrecognized fragments are skipped), converts every object via `ToVoids` and prints all arcs; an empty result produces a warning.

## API

```bash
# 生成 / generate
POST /api/generate
Content-Type: application/json

{
  "type": "internal-rain | external-rain | cube | lowest-rain",
  "timing": 0, "endTiming": 15000,
  "param1": 1000, "param2": 20,
  "param3": null, "param4": null,
  "isDesignant": false,
  "useTimingGroup": false
}

# 响应 / response: { "id": "...", "method": "...", "count": 16, "text": "arc(...);..." }

# Timing 生成 / bezier timing series（easing 取 BezierType 枚举名，不区分大小写 / case-insensitive enum name）
POST /api/timing
Content-Type: application/json

{
  "timing": 20000, "endTiming": 30000,
  "startBpm": 20, "endBpm": 120,
  "segments": 4, "beats": 3,
  "easing": "OutBack"
}

# 响应 / response: { "id": "...", "method": "timing-bezier", "count": 5, "text": "timing(20000,20.00,3.00);\n..." }

# 虚空化 / voidlize（请求体为整段谱面文本，isDesignant/useTimingGroup 经查询串 / raw chart text body, flags via query string）
POST /api/voidlize?isDesignant=false&useTimingGroup=false
Content-Type: text/plain

(timing,lane); hold(...); arc(...);

# 响应 / response: { "id": "...", "count": 20, "text": "arc(...);...", "warning": null }
# warning 非空 = 未识别出任何语句 / non-null warning = nothing was recognized

# 取回暂存结果 / fetch a stored result
GET /api/results/{id}
```

参数非法（步进 ≤ 0、终止时间早于起始时间、分割数量 ≤ 0、未知贝塞尔类型等）返回 400 与错误消息 / invalid arguments return HTTP 400 with the error message.

## 注意 / Notes

- 服务仅监听本地回环（`localhost:8801`），请勿暴露到公网 / loopback only — do not expose it to the public internet.
- 内存暂存为易失数据，服务重启后清空 / the in-memory store is volatile and cleared on restart.

---
Voids · Arcaea 谱面工具链 / chart toolchain
