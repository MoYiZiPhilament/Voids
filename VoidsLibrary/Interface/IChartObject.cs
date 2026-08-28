namespace VoidsLibrary.Interface;

/// <summary>所有谱面物件的基接口 / Base interface of all chart objects.</summary>
public interface IChartObject
{
    /// <summary>时间点（毫秒）/ Timing in milliseconds.</summary>
    public int Timing { get; set; }
}
