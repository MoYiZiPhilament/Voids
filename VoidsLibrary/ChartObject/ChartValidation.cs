using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>谱面物件的共享校验规则 / Shared validation rules for chart objects.</summary>
internal static class ChartValidation
{
    /// <summary>时间区间是否有效（timing ≤ endTiming）/ Whether the timing range is valid.</summary>
    public static bool IsValidTiming(int timing, int endTiming) => timing <= endTiming;

    /// <summary>轨道索引是否在有效范围 [0, 5] 内 / Whether the lane is within [0, 5].</summary>
    public static bool IsValidLane(int lane) => lane is >= 0 and <= 5;

    /// <summary>校验并返回可写入的轨道索引 / Validates and returns the lane index for assignment.</summary>
    public static int ValidateLane(int lane)
    {
        if (!IsValidLane(lane))
        {
            throw new ArgumentOutOfRangeException(nameof(ILaneObject.Lane), lane, "Lane must be between 0 and 5.");
        }

        return lane;
    }

    /// <summary>时间点是否有效（t ≥ 0）/ Whether the time point is valid (non-negative).</summary>
    public static bool IsValidTimingPoint(int timing) => timing >= 0;

    /// <summary>Bpm/Beats 组合是否有效（bpm ≠ 0 时 beats 不可为 0，否则除零崩溃）/ Whether the pair is valid.</summary>
    public static bool IsValidBpmBeats(float bpm, float beats) => bpm == 0 || beats != 0;

    /// <summary>校验后依次写入 BPM 和拍数 / Validates the pair before assigning BPM and beats.</summary>
    /// <exception cref="ArgumentException">BPM 非零时拍数为零 / Beats is zero for a nonzero BPM.</exception>
    public static void SetBpmBeats(ITimingPoint target, float bpm, float beats)
    {
        if (!IsValidBpmBeats(bpm, beats))
        {
            throw new ArgumentException("Beats must not be 0 when Bpm is not 0.", nameof(beats));
        }

        target.Bpm = bpm;
        target.Beats = beats;
    }

    /// <summary>校验后依次写入起止时间 / Validates the range before assigning both times.</summary>
    /// <exception cref="ArgumentException">时间区间颠倒 / The start time exceeds the end time.</exception>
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
