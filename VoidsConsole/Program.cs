using VoidsLibrary.ChartObject;
using VoidsLibrary.Generation;
using VoidsLibrary.Interface;
using VoidsLibrary.Utils;

namespace VoidsConsole;

/// <summary>核心库示例与生成结果检查 / Library examples and generation smoke checks.</summary>
internal static class Program
{
    private static void Main()
    {
        PrintArcs(ArcUtils.RandomArcInternalRain(0, 15000, 1000, 20));

        var tap = new Tap(1000, 2);
        PrintArcs(tap.ToVoids(isDesignant: false));

        var solidArc = new Arc(0, 4000, 0f, 1f, 0.5f, 0.75f, Arc.ArcEasing.Si,
            type: Arc.ArcType.Solid, arcTaps: [500, 1500]);
        PrintArcs(solidArc.ToVoids(isDesignant: true));

        CheckCubes();
        Console.WriteLine();
        ShowParsing(tap);
        CheckTimings();
        CheckVoidlize();
    }

    private static void PrintArcs(IEnumerable<IArc> arcs)
    {
        foreach (var arc in arcs)
        {
            Console.WriteLine(arc);
        }

        Console.WriteLine();
    }

    private static void CheckCubes()
    {
        var request = new GenerateRequest(ChartTypes.Cube, 0, 3000, 1000, 40, null, null, false, false);
        var cubes = ChartGenerator.Generate(request);
        var arcs = cubes.Text.Split('\n').Select(Arc.Parse).ToArray();
        Check(cubes.Count == 32 && arcs.Length == 32, "Cube / count");
        // 半高 0.125 在两位小数的谱面中会舍入 / A half-height of 0.125 is rounded in two-decimal chart text.
        Check(arcs.All(arc => (arc.StartX is -1f or 2f) &&
            MathF.Round(MathF.Abs(arc.EndY - arc.StartY), 2) is 0.12f or 0.13f), "Cube / defaults");

        var zero = ChartGenerator.Generate(request with { Param3 = 0, Param4 = 0, IsDesignant = true });
        Check(zero.Count == 32 && zero.Text.Split('\n').Select(Arc.Parse).All(arc =>
            arc.Type == Arc.ArcType.Designant && (arc.StartX is -0.5f or 1.5f) && arc.StartY == arc.EndY), "Cube / zero");
        Console.WriteLine($"RandomArcCube: {cubes.Count} arcs generated, all valid.");
    }

    private static void ShowParsing(Tap tap)
    {
        var holdText = new Hold(1000, 2000, 2).ToString();
        Console.WriteLine($"Hold round-trip: {holdText} -> {Hold.Parse(holdText)}");
        Console.WriteLine($"Tap round-trip: {tap} -> {Tap.Parse(tap.ToString())}");

        var arcText = "arc(0,4000,0.00,1.00,si,0.50,0.75,0,none,designant,0.50)[arctap(500),arctap(1500)];";
        Console.WriteLine($"Arc round-trip: {arcText} -> {Arc.Parse(arcText)}");

        Console.WriteLine($"TryParse invalid lane: {Tap.TryParse("(1000, 9);", out _)}");
        Console.WriteLine($"TryParse bad format: {Arc.TryParse("arc(0,4000)", out _)}");

        Console.WriteLine($"IParseable<T> dispatch: {ParseViaInterface<Hold>("hold(3000,4000,5);")}");

        var timing = new TimingPoint(0, 180f, 4f);
        Console.WriteLine($"Timing round-trip: {timing} -> {TimingPoint.Parse(timing.ToString())}");
        Console.WriteLine($"TryParse negative timing: {TimingPoint.TryParse("timing(-1,180.00,4.00);", out _)}");
        Console.WriteLine($"TryParse beats=0 with bpm≠0: {TimingPoint.TryParse("timing(0,180.00,0.00);", out _)}");
    }

    private static void CheckTimings()
    {
        var request = new TimingRequest(20000, 30000, 20f, 120f, 4, 3f, TimingRequest.DefaultEasing);
        var timings = ChartGenerator.GenerateTimings(request);
        var lines = timings.Text.Split('\n');
        Check(timings.Count == 5 && lines.Length == 5 && lines[2] == "timing(25000,128.74,3.00);", "Timing / OutBack");
        Console.WriteLine(timings.Text);
    }

    private static void CheckVoidlize()
    {
        var mixed = "(1000,2); hold(1000,2000,3); arc(0,1000,0.00,1.00,s,0.50,0.50,0,none,false); nonsense;";
        var chartObjects = ChartUtils.ParseChart(mixed);
        var voidArcs = ChartUtils.Voidlize(chartObjects, isDesignant: false);
        Check(chartObjects.Count == 3 && voidArcs.Count == 20, "Tap + Hold + Arc");
        Console.WriteLine($"ChartUtils: {chartObjects.Count} 条语句被识别 / recognized -> {voidArcs.Count} 条弧 / arcs（4+4+12）");

        var group = new TimingGroup([new Tap(1000, 2), new Hold(500, 1500, 3)]);
        Console.WriteLine();
        Console.WriteLine(group);

        var wrapped = ChartUtils.SerializeArcs(voidArcs, useTimingGroup: true);
        var lines = wrapped.Split('\n');
        var starts = lines[0] == "timinggroup(){";
        var ends = lines[^1] == "};";
        var result = ChartGenerator.Voidlize(mixed, isDesignant: false, useTimingGroup: true);
        Check(starts && ends && lines.Length == 22 && result.Text == wrapped &&
              result.Count == voidArcs.Count && result.Warning is null, "Voidlize / TimingGroup");
        Check(ChartGenerator.Voidlize("nonsense;").Warning is not null, "Voidlize / warning");
        Console.WriteLine($"SerializeArcs wrapped: starts={starts}, ends={ends}, lines={lines.Length}（1+20+1）");
    }

    private static void Check(bool passed, string name)
    {
        if (!passed)
        {
            throw new InvalidOperationException($"生成检查失败 / generation check failed: {name}");
        }
    }

    /// <summary>经由 IParseable&lt;T&gt; 泛型分发解析 / Parses through the unified IParseable&lt;T&gt; contract.</summary>
    private static T ParseViaInterface<T>(string text) where T : IParseable<T>
    {
        return T.Parse(text);
    }
}
