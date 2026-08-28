using System.Collections.Concurrent;
using System.Reflection;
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

    /// <summary>生成结果的内存暂存 / In-memory store of generated results（保留最近若干条 / keeps the most recent）。</summary>
    private static readonly ConcurrentDictionary<Guid, GeneratedChart> Store = new();

    /// <summary>当前版本 / Current version（取自程序集 InformationalVersion，如 1.0.0a）。</summary>
    private static readonly string Version =
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // 只监听本地回环，不对外网开放 / Loopback only, never exposed externally.
        builder.WebHost.UseUrls(ListenUrl);

        var app = builder.Build();

        // 网页 / The web UI（读取页面并注入版本号 / read the page and inject the version）。
        app.MapGet("/", async () =>
        {
            var html = await File.ReadAllTextAsync(ResolveIndexHtml(app));
            return Results.Content(html.Replace("__VERSION__", Version), "text/html; charset=utf-8");
        });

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
                        ArcUtils.RandomArcInternalRain(request.Timing, request.EndTiming, request.Param1, request.Param2, request.IsDesignant)),
                    ChartTypes.ExternalRain => (ChartTypes.ExternalRain,
                        ArcUtils.RandomArcExternalRain(request.Timing, request.EndTiming, request.Param1, request.Param2, request.IsDesignant)),
                    ChartTypes.Cube => (ChartTypes.Cube,
                        ArcUtils.RandomArcCube(request.Timing, request.EndTiming, request.Param1, request.Param2,
                            request.Param3 ?? 0.5f, request.Param4 ?? 0.25f, request.IsDesignant)),
                    ChartTypes.LowestRain => (ChartTypes.LowestRain,
                        ArcUtils.RandomArcLowestRain(request.Timing, request.EndTiming, request.Param1, request.Param2, request.IsDesignant)),
                    _ => throw new ArgumentException($"未知类型 / unknown type: '{request.Type}'.", nameof(request))
                };
            }
            catch (ArgumentException ex)
            {
                // ArcUtils 的参数校验失败（步进非正、区间颠倒、类型未知等）/ Invalid arguments caught by ArcUtils validation.
                return Results.Json(new ErrorResponse(ex.Message), statusCode: 400);
            }

            // 全部转化为字符串 / Serialize every arc to chart text.
            var text = string.Join('\n', arcs.Select(arc => arc.ToString()));

            // 临时存入内存（有界）/ Keep in the bounded in-memory store.
            var chart = new GeneratedChart(Guid.NewGuid(), method, request, arcs.Count, text, DateTimeOffset.Now);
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
    /// 定位 index.html：优先内容根目录（开发），其次程序输出目录（发布）
    /// / Resolves the page from the content root first, then the output directory.
    /// </summary>
    private static string ResolveIndexHtml(WebApplication app)
    {
        var primary = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html");
        return File.Exists(primary) ? primary : Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html");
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
    string Type, int Timing, int EndTiming, int Param1, int Param2, float? Param3, float? Param4, bool IsDesignant);

/// <summary>生成响应 / Generation response（Text 为全部弧序列化后的完整文本）。</summary>
public sealed record GenerateResponse(Guid Id, string Method, int Count, string Text);

/// <summary>内存暂存的一条生成结果 / A stored generation result.</summary>
public sealed record GeneratedChart(
    Guid Id, string Method, GenerateRequest Request, int Count, string Text, DateTimeOffset CreatedAt);

/// <summary>错误响应 / Error response.</summary>
public sealed record ErrorResponse(string Error);
