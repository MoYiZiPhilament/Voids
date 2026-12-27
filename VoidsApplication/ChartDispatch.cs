using System.Diagnostics.CodeAnalysis;
using VoidsLibrary.Generation;

namespace VoidsApplication;

/// <summary>桌面端在 UI 线程直接调用核心库，并按生成顺序暂存结果 / In-process generation and history on the UI thread.</summary>
public static class ChartDispatch
{
    private const int MaxStoredResults = 20;
    private static readonly List<GeneratedChart> Store = [];

    public static GeneratedChart Generate(GenerateRequest request)
    {
        return StoreResult(ChartGenerator.Generate(request), request);
    }

    public static GeneratedChart GenerateTimings(TimingRequest request)
    {
        return StoreResult(ChartGenerator.GenerateTimings(request));
    }

    public static GeneratedChart Voidlize(string chartText, bool isDesignant, bool useTimingGroup = false)
    {
        return StoreResult(ChartGenerator.Voidlize(chartText, isDesignant, useTimingGroup));
    }

    public static bool TryGetResult(Guid id, [NotNullWhen(true)] out GeneratedChart? chart)
    {
        chart = Store.Find(entry => entry.Id == id);
        return chart is not null;
    }

    private static GeneratedChart StoreResult(ChartResult result, GenerateRequest? request = null)
    {
        var chart = new GeneratedChart(Guid.NewGuid(), result.Method, request, result.Count, result.Text,
            DateTimeOffset.Now, result.Warning);

        Store.Add(chart);
        if (Store.Count > MaxStoredResults)
        {
            Store.RemoveAt(0);
        }

        return chart;
    }
}

/// <summary>桌面端暂存的谱面，只有 ArcRain 保留生成请求 / Desktop history entry with the request for ArcRain only.</summary>
public sealed record GeneratedChart(
    Guid Id,
    string Method,
    GenerateRequest? Request,
    int Count,
    string Text,
    DateTimeOffset CreatedAt,
    string? Warning = null);
