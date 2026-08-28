using VoidsLibrary.ChartObject;

namespace VoidsLibrary.Interface;

/// <summary>
/// 有时长的谱面物件，从 <see cref="IChartObject.Timing"/> 持续到 <see cref="EndTiming"/>
/// / A chart object spanning from Timing to EndTiming.
/// </summary>
public interface IDurationalObject : IChartObject
{
    /// <summary>结束时间（毫秒）/ End timing in ms，恒满足 Timing ≤ EndTiming。</summary>
    public int EndTiming { get; set; }

    /// <summary>校验时间区间是否有效（timing ≤ endTiming）/ Whether the timing range is valid.</summary>
    public bool IsValidTiming(int timing, int endTiming) => ChartValidation.IsValidTiming(timing, endTiming);
}
