using VoidsLibrary.ChartObject;

namespace VoidsLibrary.Utils;

/// <summary>
/// 随机弧效果生成器 / Randomized arc-effect generators，
/// 用于批量生成雨（rain）、方块（cube）等装饰性虚空弧效果。
/// 所有时间参数均为毫秒 / All timing parameters are in milliseconds。
/// </summary>
public static class ArcUtils
{
    /// <summary>每个方块的弧数（左右两侧各 4 条）/ Arcs per cube (four per side).</summary>
    private const int ArcsPerCube = 8;

    /// <summary>
    /// 内部雨 / Internal rain：在判定区内（x ∈ [-0.5, 1.5]、y ∈ [0, 1]）生成随机竖直短弧。
    /// </summary>
    public static ICollection<IArc> RandomArcInternalRain(int start, int end, int step, int duration,
        bool isDesignant = false)
    {
        var count = CountArcs(start, end, step);
        var type = VoidShapes.VoidType(isDesignant);

        var result = new Arc[count];

        for (var i = 0; i < count; i++)
        {
            var x = NextFloat(-0.5f, 1.5f);
            var y = NextFloat(0f, 1f);
            var timing = RandomTiming(start, step, i, duration);

            result[i] = new Arc(timing, timing + duration, x, x, y, y, type: type);
        }

        return result;
    }

    /// <summary>
    /// 外部雨 / External rain：在判定区两侧各生成一条随机竖直短弧
    /// （左侧 x ∈ [-3.5, -0.5]，右侧 x ∈ [1.5, 4.5]，y ∈ [-3.5, 2.5]）。
    /// </summary>
    public static ICollection<IArc> RandomArcExternalRain(int start, int end, int step, int duration,
        bool isDesignant = false)
    {
        var count = CountArcs(start, end, step);
        var type = VoidShapes.VoidType(isDesignant);

        var result = new Arc[count * 2];

        for (var i = 0; i < count; i++)
        {
            var leftTiming = RandomTiming(start, step, i, duration);
            var leftX = NextFloat(-3.5f, -0.5f);
            var leftY = NextFloat(-3.5f, 2.5f);
            result[i] = new Arc(leftTiming, leftTiming + duration, leftX, leftX, leftY, leftY, type: type);

            var rightTiming = RandomTiming(start, step, i, duration);
            var rightX = NextFloat(1.5f, 4.5f);
            var rightY = NextFloat(-3.5f, 2.5f);
            result[i + count] = new Arc(rightTiming, rightTiming + duration, rightX, rightX, rightY, rightY, type: type);
        }

        return result;
    }

    /// <summary>
    /// 方块 / Cubes：在判定区两侧各生成一个菱形轮廓（左右各 4 条弧拼成上下两个三角），
    /// 距判定区边缘 <paramref name="distance"/>，大小由 <paramref name="scale"/> 控制，
    /// 整体持续 <paramref name="duration"/> 毫秒。
    /// </summary>
    public static ICollection<IArc> RandomArcCube(int start, int end, int step, int duration, float distance = 0.5f,
        float scale = 0.25f, bool isDesignant = false)
    {
        var count = CountArcs(start, end, step);
        var type = VoidShapes.VoidType(isDesignant);
        var halfScale = scale / 2f;
        var halfDuration = duration / 2;
        var leftX = -0.5f - distance;
        var rightX = 1.5f + distance;

        // 栈上分配两侧坐标，避免循环内每次 new[] 产生 GC 分配 / Stack-allocated, no per-iteration array allocation.
        Span<float> sides = [leftX, rightX];

        var result = new Arc[count * ArcsPerCube];

        for (var i = 0; i < count; i++)
        {
            var index = i * ArcsPerCube;

            foreach (var x in sides)
            {
                // 两侧各自独立随机高度与起始时间 / Each side rolls its own height and start timing.
                var y = NextFloat(0f, 1.5f);
                var startTime = RandomTiming(start, step, i, duration);
                var midTime = startTime + halfDuration;
                var endTime = startTime + duration;

                // 上/下半个菱形：先伸出再收回 / Upper and lower half of the rhombus, out and back.
                result[index++] = new Arc(startTime, midTime, x, x, y, y + halfScale, type: type);
                result[index++] = new Arc(midTime, endTime, x, x, y + halfScale, y, type: type);
                result[index++] = new Arc(startTime, midTime, x, x, y, y - halfScale, type: type);
                result[index++] = new Arc(midTime, endTime, x, x, y - halfScale, y, type: type);
            }
        }

        return result;
    }

    /// <summary>底部雨 / Lowest rain：在判定区内（x ∈ [-0.5, 1.5]）的地面高度（BaseY）生成随机竖直短弧。</summary>
    public static ICollection<IArc> RandomArcLowestRain(int start, int end, int step, int duration,
        bool isDesignant = false)
    {
        var count = CountArcs(start, end, step);
        var type = VoidShapes.VoidType(isDesignant);

        var result = new Arc[count];

        for (var i = 0; i < count; i++)
        {
            var x = NextFloat(-0.5f, 1.5f);
            var timing = RandomTiming(start, step, i, duration);

            result[i] = new Arc(timing, timing + duration, x, x, VoidShapes.BaseY, VoidShapes.BaseY, type: type);
        }

        return result;
    }

    /// <summary>校验参数并计算槽位数 / Validates arguments and returns the slot count：[start, end] 按 step 步进共可放置多少个。</summary>
    private static int CountArcs(int start, int end, int step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(step, 0);
        ArgumentOutOfRangeException.ThrowIfLessThan(end, start);

        return (end - start) / step + 1;
    }

    /// <summary>在第 index 个步进槽位内随机偏移，得到起始时间 / Start timing randomly offset within the i-th slot.</summary>
    private static int RandomTiming(int start, int step, int index, int duration)
    {
        return start + index * step + Random.Shared.Next(0, duration);
    }

    /// <summary>生成 [min, max) 内、精度 0.01 的随机浮点数 / Random float in [min, max) with 0.01 precision.</summary>
    private static float NextFloat(float min, float max)
    {
        return Random.Shared.Next((int)MathF.Round(min * 100f), (int)MathF.Round(max * 100f)) / 100f;
    }
}
