using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>谱面物件的共享校验规则 / Shared validation rules for chart objects.</summary>
internal static class ChartValidation
{
    /// <summary>时间区间是否有效（timing ≤ endTiming）/ Whether the timing range is valid.</summary>
    public static bool IsValidTiming(int timing, int endTiming) => timing <= endTiming;

    /// <summary>轨道索引是否在有效范围 [0, 5] 内 / Whether the lane is within [0, 5].</summary>
    public static bool IsValidLane(int lane) => lane is >= 0 and <= 5;

    /// <summary>时间点是否有效（t ≥ 0）/ Whether the time point is valid (non-negative).</summary>
    public static bool IsValidTimingPoint(int timing) => timing >= 0;

    /// <summary>Bpm/Beats 组合是否有效（bpm ≠ 0 时 beats 不可为 0，否则除零崩溃）/ Whether the pair is valid.</summary>
    public static bool IsValidBpmBeats(float bpm, float beats) => bpm == 0 || beats != 0;

    /// <summary>
    /// 成对写入 Bpm/Beats，保证 bpm ≠ 0 时 beats 必不为 0
    /// / Sets both values atomically so the invariant always holds.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="bpm"/> 非 0 而 <paramref name="beats"/> 为 0。</exception>
    public static void SetBpmBeats(ITimingPoint target, float bpm, float beats)
    {
        if (!IsValidBpmBeats(bpm, beats))
        {
            throw new ArgumentException("Beats must not be 0 when Bpm is not 0.", nameof(beats));
        }

        target.Bpm = bpm;
        target.Beats = beats;
    }

    /// <summary>
    /// 成对写入 Timing/EndTiming，保证不变量 timing ≤ endTiming 在任何状态下都成立
    /// / Sets both values atomically so the invariant always holds.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="timing"/> 大于 <paramref name="endTiming"/>。</exception>
    public static void SetTiming(IDurationalObject target, int timing, int endTiming)
    {
        if (!IsValidTiming(timing, endTiming))
        {
            throw new ArgumentException("Timing must not be greater than EndTiming.", nameof(timing));
        }

        target.Timing = timing;
        target.EndTiming = endTiming;
    }
}
