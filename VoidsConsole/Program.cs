using VoidsLibrary.ChartObject;
using VoidsLibrary.Interface;
using VoidsLibrary.Utils;

namespace VoidsConsole;

/// <summary>VoidsLibrary 的手动冒烟测试 / Manual smoke test for VoidsLibrary。</summary>
class Program
{
    static void Main(string[] args)
    {
        // 1. 随机内部雨生成器 / Random internal rain generator.
        var temp = ArcUtils.RandomArcInternalRain(0, 15000, 1000, 20);

        foreach (var arc in temp)
        {
            Console.WriteLine(arc);
        }

        Console.WriteLine();

        // 2. Tap → 矩形虚空轮廓 / Tap converted to its rectangle void outline.
        var tap = new Tap(1000, 2);
        foreach (var arc in tap.ToVoids(isDesignant: false))
        {
            Console.WriteLine(arc);
        }

        Console.WriteLine();

        // 3. 实心弧 → 12 条弧组成的空心轮廓 / Solid arc expanded into its hollow outline.
        var solidArc = new Arc(0, 4000, 0f, 1f, 0.5f, 0.75f, Arc.ArcEasing.Si, type: Arc.ArcType.Solid, arcTaps: [500, 1500]);
        foreach (var arc in solidArc.ToVoids(isDesignant: true))
        {
            Console.WriteLine(arc);
        }

        Console.WriteLine();

        // 4. 随机方块生成器 / Random cube generator（仅验证生成与序列化过程不抛异常）。
        var cubes = ArcUtils.RandomArcCube(0, 3000, 1000, 40);
        foreach (var arc in cubes)
        {
            _ = arc.ToString();
        }
        Console.WriteLine($"RandomArcCube: {cubes.Count} arcs generated, all valid.");

        Console.WriteLine();

        // 5. 反序列化 / Deserialization：Parse/TryParse 与 ToString 互逆（round-trip 一致）。
        var holdText = new Hold(1000, 2000, 2).ToString();
        Console.WriteLine($"Hold round-trip: {holdText} -> {Hold.Parse(holdText)}");
        Console.WriteLine($"Tap round-trip: {tap} -> {Tap.Parse(tap.ToString())}");

        var arcText = "arc(0,4000,0.00,1.00,si,0.50,0.75,0,none,designant,0.50)[arctap(500),arctap(1500)];";
        Console.WriteLine($"Arc round-trip: {arcText} -> {Arc.Parse(arcText)}");

        // 非法输入 / Invalid input：TryParse 返回 false 而不抛异常 / returns false instead of throwing.
        Console.WriteLine($"TryParse invalid lane: {Tap.TryParse("(1000, 9);", out _)}");
        Console.WriteLine($"TryParse bad format: {Arc.TryParse("arc(0,4000)", out _)}");

        // 6. 泛型分发 / Generic dispatch：Parse/TryParse 统一在 IParseable<T> 上后可经泛型调用。
        Console.WriteLine($"IParseable<T> dispatch: {ParseViaInterface<Hold>("hold(3000,4000,5);")}");

        // 6b. 时间轴控制事件 / Timing point：round-trip 一致；负时间戳与 beats=0（bpm≠0）均被拒绝。
        var timing = new TimingPoint(0, 180f, 4f);
        Console.WriteLine($"Timing round-trip: {timing} -> {TimingPoint.Parse(timing.ToString())}");
        Console.WriteLine($"TryParse negative timing: {TimingPoint.TryParse("timing(-1,180.00,4.00);", out _)}");
        Console.WriteLine($"TryParse beats=0 with bpm≠0: {TimingPoint.TryParse("timing(0,180.00,0.00);", out _)}");

        // 6c. 贝塞尔 Timing 序列 / Bezier timing series：与任务示例一致（OutBack，20→120，4 段，3 拍）。
        var bezierTimings = TimingUtils.BezierTimings(20000, 30000, 20f, 120f, 4, 3f, TimingUtils.BezierType.OutBack);
        Console.WriteLine(TimingUtils.SerializeTimings(bezierTimings));

        // 7. 批量谱面文本虚空化 / Batch voidlize：ChartUtils 解析整段文本（未识别语句跳过）再统一转弧。
        var mixed = "(1000,2); hold(1000,2000,3); arc(0,1000,0.00,1.00,s,0.50,0.50,0,none,false); nonsense;";
        var chartObjects = ChartUtils.ParseChart(mixed);
        var voidArcs = ChartUtils.Voidlize(chartObjects, isDesignant: false);
        Console.WriteLine($"ChartUtils: {chartObjects.Count} 条语句被识别 / recognized -> {voidArcs.Count} 条弧 / arcs（4+4+12）");
        foreach (var arc in voidArcs)
        {
            _ = arc.ToString();
        }

        // 8. TimingGroup：成员包进 timinggroup(){...}; / members wrapped into a timing group.
        var group = new TimingGroup([new Tap(1000, 2), new Hold(500, 1500, 3)]);
        Console.WriteLine();
        Console.WriteLine(group);

        // 9. 序列化开关 / Serialize switch：useTimingGroup 决定导出文本是否整体包成一组。
        var wrapped = ChartUtils.SerializeArcs(voidArcs, useTimingGroup: true);
        Console.WriteLine($"SerializeArcs wrapped: starts={wrapped.StartsWith("timinggroup(){")}, ends={wrapped.EndsWith("};")}, lines={wrapped.Split('\n').Length}（1+20+1）");
    }

    /// <summary>经由 IParseable&lt;T&gt; 泛型分发解析 / Parses through the unified IParseable&lt;T&gt; contract.</summary>
    private static T ParseViaInterface<T>(string text) where T : IParseable<T>
    {
        return T.Parse(text);
    }
}
