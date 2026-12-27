using VoidsLibrary.ChartObject;

namespace VoidsLibrary.Utils;

/// <summary>
/// 时间轴控制事件生成器 / Timing event generators：
/// 在起止时间内按分割数量生成一串 BPM 沿三次贝塞尔缓动曲线渐变的 <c>timing(t,bpm,beats);</c> 事件。
/// </summary>
public static class TimingUtils
{
    /// <summary>
    /// 贝塞尔缓动类型 / Bezier easing type：控制点取自 easings.net 的 CSS cubic-bezier 定义，
    /// 例如 <see cref="OutBack"/> = cubic-bezier(0.34, 1.56, 0.64, 1)。
    /// </summary>
    public enum BezierType
    {
        Linear,
        InSine,
        OutSine,
        InOutSine,
        InQuad,
        OutQuad,
        InOutQuad,
        InCubic,
        OutCubic,
        InOutCubic,
        InQuart,
        OutQuart,
        InOutQuart,
        InQuint,
        OutQuint,
        InOutQuint,
        InExpo,
        OutExpo,
        InOutExpo,
        InCirc,
        OutCirc,
        InOutCirc,
        InBack,
        OutBack,
        InOutBack
    }

    /// <summary>
    /// 生成 BPM 沿贝塞尔曲线渐变的时间轴事件序列 / Generates a timing series：
    /// 共 <paramref name="segments"/> + 1 条（含首尾两端），第 i 条位于
    /// <c>t = timing + (endTiming - timing) · i/segments</c>，
    /// BPM = <c>startBpm + (endBpm - startBpm) · ease(i/segments)</c>，beats 恒定。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="segments"/> 非正、<paramref name="endTiming"/> 早于 <paramref name="timing"/>、
    /// <paramref name="timing"/> 为负或 beats 违反 bpm/beats 约束（见 <see cref="TimingPoint"/>）。
    /// </exception>
    public static ICollection<ITimingPoint> BezierTimings(int timing, int endTiming, float startBpm, float endBpm,
        int segments, float beats, BezierType type)
    {
        // 与 ArcUtils.CountArcs 同一套校验语义 / Same validation semantics as ArcUtils.CountArcs.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(segments, 0);
        ArgumentOutOfRangeException.ThrowIfLessThan(endTiming, timing);

        var result = new TimingPoint[segments + 1];

        for (var i = 0; i <= segments; i++)
        {
            var fraction = i / (double)segments;
            var t = (int)Math.Round(timing + (endTiming - timing) * fraction);
            var bpm = startBpm + (endBpm - startBpm) * (float)Evaluate(type, fraction);

            result[i] = new TimingPoint(t, bpm, beats);
        }

        return result;
    }

    /// <summary>保留具体类型的序列化入口 / Preserves the original overload for concrete timing points.</summary>
    public static string SerializeTimings(IEnumerable<TimingPoint> timings)
    {
        return SerializeTimings((IEnumerable<ITimingPoint>)timings);
    }

    /// <summary>将时间轴事件逐行写成谱面文本 / Serializes one timing statement per line.</summary>
    public static string SerializeTimings(IEnumerable<ITimingPoint> timings)
    {
        ArgumentNullException.ThrowIfNull(timings);

        return string.Join('\n', timings.Select(timing => timing.ToString()));
    }

    /// <summary>
    /// 求贝塞尔缓动值 / Evaluates the easing：给定 x（时间进度），解出曲线上 cx(u)=x 的参数 u 后返回 cy(u)。
    /// </summary>
    public static double Evaluate(BezierType type, double x)
    {
        var (x1, y1, x2, y2) = ControlPoints(type);

        // 二分求解 cx(u)=x：这些曲线的 x 分量单调递增，二分收敛稳定 / Bisection on the monotonic x(u).
        var lo = 0.0;
        var hi = 1.0;
        var u = x;

        for (var i = 0; i < 50; i++)
        {
            u = (lo + hi) / 2;
            if (Cubic(u, x1, x2) < x)
            {
                lo = u;
            }
            else
            {
                hi = u;
            }
        }

        return Cubic(u, y1, y2);
    }

    /// <summary>三次贝塞尔分量 / One cubic Bézier component：B(u) = 3u(1-u)²·p1 + 3u²(1-u)·p2 + u³（端点固定为 0 与 1）。</summary>
    private static double Cubic(double u, double p1, double p2)
    {
        var v = 1 - u;
        return 3 * u * v * v * p1 + 3 * u * u * v * p2 + u * u * u;
    }

    /// <summary>缓动类型 → cubic-bezier 控制点 / Maps the easing type to its cubic-bezier control points.</summary>
    /// <exception cref="ArgumentOutOfRangeException">未知的缓动类型 / Unknown easing type.</exception>
    private static (double X1, double Y1, double X2, double Y2) ControlPoints(BezierType type)
    {
        return type switch
        {
            BezierType.Linear => (0.0, 0.0, 1.0, 1.0),
            BezierType.InSine => (0.12, 0.0, 0.39, 0.0),
            BezierType.OutSine => (0.61, 1.0, 0.88, 1.0),
            BezierType.InOutSine => (0.37, 0.0, 0.63, 1.0),
            BezierType.InQuad => (0.11, 0.0, 0.5, 0.0),
            BezierType.OutQuad => (0.5, 1.0, 0.89, 1.0),
            BezierType.InOutQuad => (0.45, 0.0, 0.55, 1.0),
            BezierType.InCubic => (0.32, 0.0, 0.67, 0.0),
            BezierType.OutCubic => (0.33, 1.0, 0.68, 1.0),
            BezierType.InOutCubic => (0.65, 0.0, 0.35, 1.0),
            BezierType.InQuart => (0.5, 0.0, 0.75, 0.0),
            BezierType.OutQuart => (0.25, 1.0, 0.5, 1.0),
            BezierType.InOutQuart => (0.76, 0.0, 0.24, 1.0),
            BezierType.InQuint => (0.64, 0.0, 0.78, 0.0),
            BezierType.OutQuint => (0.22, 1.0, 0.36, 1.0),
            BezierType.InOutQuint => (0.83, 0.0, 0.17, 1.0),
            BezierType.InExpo => (0.7, 0.0, 0.84, 0.0),
            BezierType.OutExpo => (0.16, 1.0, 0.3, 1.0),
            BezierType.InOutExpo => (0.87, 0.0, 0.13, 1.0),
            BezierType.InCirc => (0.55, 0.0, 1.0, 0.45),
            BezierType.OutCirc => (0.0, 0.55, 0.45, 1.0),
            BezierType.InOutCirc => (0.85, 0.0, 0.15, 1.0),
            BezierType.InBack => (0.36, 0.0, 0.66, -0.56),
            BezierType.OutBack => (0.34, 1.56, 0.64, 1.0),
            BezierType.InOutBack => (0.68, -0.6, 0.32, 1.6),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}
