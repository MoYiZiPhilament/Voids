using VoidsLibrary.ChartObject;
using VoidsLibrary.Utils;

namespace VoidsApplication;

/// <summary>类型选择框的取值 / Values of the type selector（与 VoidsWeb 的 ChartTypes 一一对应）。</summary>
public static class ChartTypes
{
    /// <summary>界内黑线雨 / Internal rain.</summary>
    public const string InternalRain = "internal-rain";

    /// <summary>界外黑线雨 / External rain.</summary>
    public const string ExternalRain = "external-rain";

    /// <summary>界外方块雨 / Cubes.</summary>
    public const string Cube = "cube";

    /// <summary>轨道黑线雨 / Lowest rain.</summary>
    public const string LowestRain = "lowest-rain";
}

/// <summary>生成请求 / Generation request（type 取 <see cref="ChartTypes"/> 常量之一）。</summary>
public sealed record GenerateRequest(
    string Type,
    int Timing,
    int EndTiming,
    int Param1,
    int Param2,
    float? Param3,
    float? Param4,
    bool IsDesignant,
    bool UseTimingGroup);

/// <summary>Timing 生成请求 / Timing generation request（Easing 取 <see cref="VoidsLibrary.Utils.TimingUtils.BezierType"/> 的枚举名，不区分大小写）。</summary>
public sealed record TimingRequest(
    int Timing,
    int EndTiming,
    float StartBpm,
    float EndBpm,
    int Segments,
    float Beats,
    string Easing);

/// <summary>生成响应 / Generation response（Text 为全部弧序列化后的完整文本）。</summary>
public sealed record GenerateResponse(Guid Id, string Method, int Count, string Text);

/// <summary>虚空化响应 / Voidlize response（<see cref="Warning"/> 非空表示未识别出任何语句）。</summary>
public sealed record VoidlizeResponse(Guid Id, int Count, string Text, string? Warning);

/// <summary>内存暂存的一条结果 / A stored result（<see cref="Request"/> 为 null 表示虚空化的结果）。</summary>
public sealed record GeneratedChart(
    Guid Id,
    string Method,
    GenerateRequest? Request,
    int Count,
    string Text,
    DateTimeOffset CreatedAt);

/// <summary>
/// VoidsWeb 三个端点的进程内等价物 / In-process counterpart of the VoidsWeb endpoints：
/// 生成走 <see cref="ArcUtils"/>、虚空化走 <see cref="ChartUtils"/>，
/// 结果同样有界暂存（最近 <see cref="MaxStoredResults"/> 条，可按 id 取回）。
/// 所有方法只在 UI 线程调用，故用普通 List 即可 / called on the UI thread only, a plain list suffices。
/// </summary>
public static class ChartDispatch
{
    /// <summary>内存暂存的结果条数上限 / Cap of in-memory results.</summary>
    private const int MaxStoredResults = 20;

    /// <summary>虚空化结果的暂存方法名 / Method label of voidlized results.</summary>
    private const string VoidlizeMethod = "voidlize";

    /// <summary>Timing 生成结果的暂存方法名 / Method label of bezier-timing results.</summary>
    private const string TimingMethod = "timing-bezier";

    /// <summary>生成结果的内存暂存 / In-memory store of results.</summary>
    private static readonly List<GeneratedChart> Store = [];

    /// <summary>
    /// 生成接口等价物 / Equivalent of POST /api/generate：按类型分发到 ArcUtils 对应方法。
    /// 参数非法时抛 <see cref="ArgumentException"/>（对应网页版返回 400）/ throws on invalid arguments。
    /// </summary>
    public static GenerateResponse Generate(GenerateRequest request)
    {
        string method;
        ICollection<IArc> arcs;

        // 参数映射与 VoidsWeb 完全一致 / Parameter mapping identical to VoidsWeb.
        (method, arcs) = request.Type switch
        {
            ChartTypes.InternalRain => (ChartTypes.InternalRain,
                ArcUtils.RandomArcInternalRain(request.Timing, request.EndTiming, request.Param1, request.Param2,
                    request.IsDesignant)),
            ChartTypes.ExternalRain => (ChartTypes.ExternalRain,
                ArcUtils.RandomArcExternalRain(request.Timing, request.EndTiming, request.Param1, request.Param2,
                    request.IsDesignant)),
            ChartTypes.Cube => (ChartTypes.Cube,
                ArcUtils.RandomArcCube(request.Timing, request.EndTiming, request.Param1, request.Param2,
                    request.Param3 ?? 0.5f, request.Param4 ?? 0.25f, request.IsDesignant)),
            ChartTypes.LowestRain => (ChartTypes.LowestRain,
                ArcUtils.RandomArcLowestRain(request.Timing, request.EndTiming, request.Param1, request.Param2,
                    request.IsDesignant)),
            _ => throw new ArgumentException($"未知类型 / unknown type: '{request.Type}'.", nameof(request)),
        };

        var chart = StoreResult(method, request, ChartUtils.SerializeArcs(arcs, request.UseTimingGroup), arcs.Count);
        return new GenerateResponse(chart.Id, chart.Method, chart.Count, chart.Text);
    }

    /// <summary>
    /// 虚空化接口等价物 / Equivalent of POST /api/voidlize：
    /// 整段谱面文本按 ';' 识别为 Tap/Hold/Arc 后统一 ToVoids。
    /// </summary>
    public static VoidlizeResponse Voidlize(string chartText, bool isDesignant, bool useTimingGroup = false)
    {
        var objects = ChartUtils.ParseChart(chartText);
        var arcs = ChartUtils.Voidlize(objects, isDesignant);

        // 一条语句都没识别出来时给出警告 / a warning when not a single statement was recognized.
        var warning = objects.Count == 0
            ? "未识别出任何 Tap/Hold/Arc 语句 / no Tap/Hold/Arc statements recognized"
            : null;

        var chart = StoreResult(VoidlizeMethod, null, ChartUtils.SerializeArcs(arcs, useTimingGroup), arcs.Count);
        return new VoidlizeResponse(chart.Id, chart.Count, chart.Text, warning);
    }

    /// <summary>
    /// Timing 生成接口等价物 / Equivalent of POST /api/timing：
    /// 起止时间内按分割数量生成 BPM 沿贝塞尔曲线渐变的 timing 语句序列。
    /// 参数非法时抛 <see cref="ArgumentException"/>（对应网页版返回 400）/ throws on invalid arguments。
    /// </summary>
    public static GenerateResponse GenerateTimings(TimingRequest request)
    {
        if (!Enum.TryParse<TimingUtils.BezierType>(request.Easing, true, out var easing))
        {
            throw new ArgumentException($"未知贝塞尔类型 / unknown easing: '{request.Easing}'.", nameof(request));
        }

        var timings = TimingUtils.BezierTimings(request.Timing, request.EndTiming, request.StartBpm,
            request.EndBpm, request.Segments, request.Beats, easing);

        var chart = StoreResult(TimingMethod, null, TimingUtils.SerializeTimings(timings), timings.Count);
        return new GenerateResponse(chart.Id, chart.Method, chart.Count, chart.Text);
    }

    /// <summary>按编号取回暂存结果 / Equivalent of GET /api/results/{id}.</summary>
    public static bool TryGetResult(Guid id, out GeneratedChart? chart)
    {
        chart = Store.Find(entry => entry.Id == id);
        return chart is not null;
    }

    /// <summary>暂存并淘汰超限 / Store and evict beyond the cap.</summary>
    private static GeneratedChart StoreResult(string method, GenerateRequest? request, string text, int count)
    {
        var chart = new GeneratedChart(Guid.NewGuid(), method, request, count, text, DateTimeOffset.Now);

        Store.Add(chart);
        while (Store.Count > MaxStoredResults)
        {
            Store.RemoveAt(0);
        }

        return chart;
    }
}
