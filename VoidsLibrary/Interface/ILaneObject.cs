using VoidsLibrary.ChartObject;

namespace VoidsLibrary.Interface;

/// <summary>放置在六条轨道之一上的谱面物件 / A chart object placed on one of the six lanes.</summary>
public interface ILaneObject : IChartObject
{
    /// <summary>所在轨道索引 / Lane index，有效范围 [0, 5]。</summary>
    public int Lane { get; set; }

    /// <summary>校验轨道索引是否在有效范围 [0, 5] / Checks whether the lane is within [0, 5].</summary>
    public bool IsValidLane(int lane) => ChartValidation.IsValidLane(lane);
}
