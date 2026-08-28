# VoidsWeb

**版本 / Version：1.0.0a**

谱面虚空弧生成器 · Web 版 / Void arc generator, web edition —— 把 VoidsLibrary 的 `ArcUtils` 随机弧效果生成器包装为本地网页工具：左侧填写参数，右侧一键生成并输出完整谱面文本。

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
  "isDesignant": false
}

# 响应 / response: { "id": "...", "method": "...", "count": 16, "text": "arc(...);..." }

# 取回暂存结果 / fetch a stored result
GET /api/results/{id}
```

参数非法（步进 ≤ 0、终止时间早于起始时间等）返回 400 与错误消息 / invalid arguments return HTTP 400 with the error message.

## 注意 / Notes

- 服务仅监听本地回环（`localhost:8801`），请勿暴露到公网 / loopback only — do not expose it to the public internet.
- 内存暂存为易失数据，服务重启后清空 / the in-memory store is volatile and cleared on restart.

---
Voids · Arcaea 谱面工具链 / chart toolchain
