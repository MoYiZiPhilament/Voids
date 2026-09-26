using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>时间轴控制事件 Timing 的契约 / Contract of a timing point（语句 <c>timing(t,bpm,beats);</c>）。</summary>
public interface ITimingPoint : IChartObject, ICloneable
{
    /// <summary>该时间段的 BPM（拍/分钟）/ BPM of the segment，决定物件的下落流速与判定间隔。</summary>
    public float Bpm { get; set; }

    /// <summary>每小节对应的四分音符（拍）数量 / Beats per bar，决定小节线的生成间隔。</summary>
    public float Beats { get; set; }
}
