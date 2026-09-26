using System.Collections.Concurrent;
using VoidsLibrary.ChartObject;
using VoidsLibrary.Utils;

namespace VoidsWeb;

/// <summary>
/// VoidsWeb 入口 / Entry point。
/// 在本地 8801 端口启动 Web 服务，把 <see cref="ArcUtils"/> 的四个随机弧效果生成器包装成网页：
/// 左侧填写参数并生成，结果临时保存在内存（有界）中，并整体序列化为文本输出到右侧文本框
/// / Serves the generator UI on localhost:8801; results are kept in a bounded in-memory store
/// and serialized to text as a whole.
/// </summary>
public static class Program
{
    /// <summary>监听地址 / Listen URL（仅本地回环 / loopback only）。</summary>
    private const string ListenUrl = "http://localhost:8801";

    /// <summary>内存暂存的结果条数上限 / Cap of in-memory results.</summary>
    private const int MaxStoredResults = 20;

    /// <summary>网页图标文件（wwwroot 下的相对路径）/ The site icon file (relative to wwwroot).</summary>
    private const string IconFile = "20947.png";

    /// <summary>虚空化结果的暂存方法名 / Method label of voidlized results in the store.</summary>
    private const string VoidlizeMethod = "voidlize";

    /// <summary>Timing 生成结果的暂存方法名 / Method label of bezier-timing results in the store.</summary>
    private const string TimingMethod = "timing-bezier";

    /// <summary>生成结果的内存暂存 / In-memory store of generated results（保留最近若干条 / keeps the most recent）。</summary>
    private static readonly ConcurrentDictionary<Guid, GeneratedChart> Store = new();

    /// <summary>当前版本 / Current version。</summary>
    private const string Version = "1.4.0a";

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // 只监听本地回环，不对外网开放 / Loopback only, never exposed externally.
        builder.WebHost.UseUrls(ListenUrl);

        var app = builder.Build();

        // 网页 / The web UI（读取页面并注入版本号 / read the page and inject the version）。
        app.MapGet("/", async () =>
        {
            var html = await File.ReadAllTextAsync(ResolveWwwrootFile(app, "index.html"));
            return Results.Content(html.Replace("__VERSION__", Version), "text/html; charset=utf-8");
        });

        // 网页图标（页面 <link rel="icon"> 所引用）/ The site icon referenced by the page.
        app.MapGet($"/{IconFile}", () => TypedResults.PhysicalFile(ResolveWwwrootFile(app, IconFile), "image/png"));

        // 生成接口 / Generation API：按类型分发到 ArcUtils 对应方法。
        app.MapPost("/api/generate", (GenerateRequest request) =>
        {
            string method;
            ICollection<IArc> arcs;

            try
            {
                // 参数映射 / Parameter mapping：
                // InternalRain/ExternalRain/LowestRain(timing, endTiming, 参数1, 参数2, isDesignant)，
                // Cube(timing, endTiming, 参数1, 参数2, 参数3, 参数4, isDesignant)。
                (method, arcs) = request.Type switch
                {
                    ChartTypes.InternalRain => (ChartTypes.InternalRain,
                        ArcUtils.RandomArcInternalRain(request.Timing, request.EndTiming, request.Param1,
                            request.Param2, request.IsDesignant)),
                    ChartTypes.ExternalRain => (ChartTypes.ExternalRain,
                        ArcUtils.RandomArcExternalRain(request.Timing, request.EndTiming, request.Param1,
                            request.Param2, request.IsDesignant)),
                    ChartTypes.Cube => (ChartTypes.Cube,
                        ArcUtils.RandomArcCube(request.Timing, request.EndTiming, request.Param1, request.Param2,
                            request.Param3 ?? 0.5f, request.Param4 ?? 0.25f, request.IsDesignant)),
                    ChartTypes.LowestRain => (ChartTypes.LowestRain,
                        ArcUtils.RandomArcLowestRain(request.Timing, request.EndTiming, request.Param1, request.Param2,
                            request.IsDesignant)),
                    _ => throw new ArgumentException($"未知类型 / unknown type: '{request.Type}'.", nameof(request))
                };
            }
            catch (ArgumentException ex)
            {
                // ArcUtils 的参数校验失败（步进非正、区间颠倒、类型未知等）/ Invalid arguments caught by ArcUtils validation.
                return Results.Json(new ErrorResponse(ex.Message), statusCode: 400);
            }

            // 全部转化为字符串（可选包进 TimingGroup）/ Serialize every arc to chart text, optionally wrapped in a timing group.
            var text = ChartUtils.SerializeArcs(arcs, request.UseTimingGroup);

            // 临时存入内存（有界）/ Keep in the bounded in-memory store.
            var chart = new GeneratedChart(Guid.NewGuid(), method, request, arcs.Count, text, DateTimeOffset.Now);
            Store[chart.Id] = chart;
            PruneStore();

            return Results.Json(new GenerateResponse(chart.Id, chart.Method, chart.Count, chart.Text));
        });

        // 反序列化（虚空化）接口 / Voidlize API：请求体为整段谱面文本（text/plain），Designant 与 TimingGroup 经查询串传入
        // / the body is the whole chart text (text/plain); isDesignant and useTimingGroup come from the query string.
        app.MapPost("/api/voidlize",
            async (HttpRequest request, bool isDesignant = false, bool useTimingGroup = false) =>
            {
                using var bodyReader = new StreamReader(request.Body);
                var chartText = await bodyReader.ReadToEndAsync();

                var objects = ChartUtils.ParseChart(chartText);
                var arcs = ChartUtils.Voidlize(objects, isDesignant);
                var text = ChartUtils.SerializeArcs(arcs, useTimingGroup);

                // 一条语句都没识别出来时给出警告 / a warning when not a single statement was recognized.
                var warning = objects.Count == 0
                    ? "未识别出任何 Tap/Hold/Arc 语句 / no Tap/Hold/Arc statements recognized"
                    : null;

                var chart = new GeneratedChart(Guid.NewGuid(), VoidlizeMethod, null, arcs.Count, text,
                    DateTimeOffset.Now);
                Store[chart.Id] = chart;
                PruneStore();

                return Results.Json(new VoidlizeResponse(chart.Id, chart.Count, chart.Text, warning));
            });

        // Timing 生成接口 / Timing API：起止时间内按分割数量生成 BPM 沿贝塞尔曲线渐变的 timing 语句序列。
        app.MapPost("/api/timing", (TimingRequest request) =>
        {
            if (!Enum.TryParse<TimingUtils.BezierType>(request.Easing, true, out var easing))
            {
                return Results.Json(new ErrorResponse($"未知贝塞尔类型 / unknown easing: '{request.Easing}'."),
                    statusCode: 400);
            }

            ICollection<TimingPoint> timings;
            try
            {
                timings = TimingUtils.BezierTimings(request.Timing, request.EndTiming, request.StartBpm,
                    request.EndBpm, request.Segments, request.Beats, easing);
            }
            catch (ArgumentException ex)
            {
                // 库的参数校验失败（分割数量非正、区间颠倒等）/ Invalid arguments caught by library validation.
                return Results.Json(new ErrorResponse(ex.Message), statusCode: 400);
            }

            var text = TimingUtils.SerializeTimings(timings);

            // 临时存入内存（有界）/ Keep in the bounded in-memory store.
            var chart = new GeneratedChart(Guid.NewGuid(), TimingMethod, null, timings.Count, text,
                DateTimeOffset.Now);
            Store[chart.Id] = chart;
            PruneStore();

            return Results.Json(new GenerateResponse(chart.Id, chart.Method, chart.Count, chart.Text));
        });

        // 按编号取回暂存结果 / Fetch a stored result by id.
        app.MapGet("/api/results/{id:guid}", (Guid id) =>
        {
            return Store.TryGetValue(id, out var chart)
                ? Results.Json(new GenerateResponse(chart.Id, chart.Method, chart.Count, chart.Text))
                : Results.Json(new ErrorResponse($"未找到结果 / result not found: {id}"), statusCode: 404);
        });

        app.Logger.LogInformation("VoidsWeb 已启动 / listening on {Url}", ListenUrl);
        app.Run();
    }

    /// <summary>
    /// 定位 wwwroot 下的文件：优先内容根目录（开发），其次程序输出目录（发布）
    /// / Resolves a file under wwwroot from the content root first, then the output directory.
    /// </summary>
    private static string ResolveWwwrootFile(WebApplication app, string fileName)
    {
        var primary = Path.Combine(app.Environment.ContentRootPath, "wwwroot", fileName);
        return File.Exists(primary) ? primary : Path.Combine(AppContext.BaseDirectory, "wwwroot", fileName);
    }

    /// <summary>超出上限时淘汰最旧结果 / Evicts the oldest results beyond the cap.</summary>
    private static void PruneStore()
    {
        while (Store.Count > MaxStoredResults)
        {
            var oldest = Store.OrderBy(entry => entry.Value.CreatedAt).First();
            Store.TryRemove(oldest.Key, out _);
        }
    }
}

/// <summary>类型选择框的取值 / Values of the type selector（与网页下拉一一对应）。</summary>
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

/// <summary>内存暂存的一条生成结果 / A stored generation result（<see cref="Request"/> 为 null 表示虚空化的结果 / a null Request marks a voidlized result）。</summary>
public sealed record GeneratedChart(
    Guid Id,
    string Method,
    GenerateRequest? Request,
    int Count,
    string Text,
    DateTimeOffset CreatedAt);

/// <summary>错误响应 / Error response.</summary>
public sealed record ErrorResponse(string Error);

/// <summary>虚空化响应 / Voidlize response（<see cref="Warning"/> 非空表示未识别出任何语句 / non-null means nothing was recognized）。</summary>
public sealed record VoidlizeResponse(Guid Id, int Count, string Text, string? Warning);
