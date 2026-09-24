using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>
/// 时间点分组容器契约 / Contract of a timing-group container：
/// 把若干谱面物件包进一条 <c>timinggroup(){...};</c> 语句。
/// 其本身没有时间点与轨道，故不是 <see cref="IChartObject"/>/<see cref="IVoidable"/>，仅作分组与序列化之用。
/// </summary>
public interface ITimingGroup
{
    /// <summary>组内谱面物件 / The chart objects inside the group.</summary>
    public ICollection<IChartObject> Objects { get; set; }
}
