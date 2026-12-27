using VoidsLibrary.ChartObject;
using VoidsLibrary.Utils;

namespace VoidsLibrary.Generation;

/// <summary>将生成参数或谱面文本转换为完整结果 / Converts generation requests or chart text into chart results.</summary>
public static class ChartGenerator
{
    /// <summary>按类型生成随机弧效果 / Generates the selected random arc effect.</summary>
    public static ChartResult Generate(GenerateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var start = request.Timing;
        var end = request.EndTiming;
        var step = request.Param1;
        var duration = request.Param2;
        var isDesignant = request.IsDesignant;

        var arcs = request.Type switch
        {
            ChartTypes.InternalRain => ArcUtils.RandomArcInternalRain(start, end, step, duration, isDesignant),
            ChartTypes.ExternalRain => ArcUtils.RandomArcExternalRain(start, end, step, duration, isDesignant),
            ChartTypes.LowestRain => ArcUtils.RandomArcLowestRain(start, end, step, duration, isDesignant),
            ChartTypes.Cube => ArcUtils.RandomArcCube(start, end, step, duration,
                request.Param3 ?? ArcUtils.DefaultCubeDistance, request.Param4 ?? ArcUtils.DefaultCubeScale, isDesignant),
            _ => throw new ArgumentException($"未知类型 / unknown type: '{request.Type}'.", nameof(request))
        };

        return CreateArcResult(request.Type, arcs, request.UseTimingGroup);
    }

    /// <summary>生成贝塞尔 Timing 序列 / Generates a Bézier timing series.</summary>
    public static ChartResult GenerateTimings(TimingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<TimingUtils.BezierType>(request.Easing, true, out var easing))
        {
            throw new ArgumentException($"未知贝塞尔类型 / unknown easing: '{request.Easing}'.");
        }

        var timings = TimingUtils.BezierTimings(request.Timing, request.EndTiming, request.StartBpm,
            request.EndBpm, request.Segments, request.Beats, easing);

        return new ChartResult("timing-bezier", timings.Count, TimingUtils.SerializeTimings(timings));
    }

    /// <summary>解析谱面并生成虚空轮廓 / Parses chart text and generates void outlines.</summary>
    public static ChartResult Voidlize(string chartText, bool isDesignant = false, bool useTimingGroup = false)
    {
        var objects = ChartUtils.ParseChart(chartText);
        var arcs = ChartUtils.Voidlize(objects, isDesignant);
        var warning = objects.Count == 0
            ? "未识别出任何 Tap/Hold/Arc 语句 / no Tap/Hold/Arc statements recognized"
            : null;

        return CreateArcResult("voidlize", arcs, useTimingGroup, warning);
    }

    private static ChartResult CreateArcResult(string method, ICollection<IArc> arcs, bool useTimingGroup,
        string? warning = null)
    {
        return new ChartResult(method, arcs.Count, ChartUtils.SerializeArcs(arcs, useTimingGroup), warning);
    }
}
