using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>
/// 弧（天空音符）的契约 / Arc (sky note) contract：
/// 在有时长物件的基础上补充弧的几何与外观属性。
/// </summary>
public interface IArc : IVoidable, ICloneable, IDurationalObject
{
    /// <summary>起点 X 坐标 / X of the arc start.</summary>
    public float StartX { get; set; }

    /// <summary>终点 X 坐标 / X of the arc end.</summary>
    public float EndX { get; set; }

    /// <summary>缓动类型 / Easing.</summary>
    public Arc.ArcEasing Easing { get; set; }

    /// <summary>起点 Y 坐标（高度）/ Y of the arc start.</summary>
    public float StartY { get; set; }

    /// <summary>终点 Y 坐标（高度）/ Y of the arc end.</summary>
    public float EndY { get; set; }

    /// <summary>颜色 / Color.</summary>
    public Arc.ArcColor Color { get; set; }

    /// <summary>命中音效名 / Hit sound name.</summary>
    public string HitSound { get; set; }

    /// <summary>弧类型 / Arc type（Void/Solid/Designant）。</summary>
    public Arc.ArcType Type { get; set; }

    /// <summary>平滑度 / Smoothness，仅当 ≠ 1 时才序列化。</summary>
    public float Smoothness { get; set; }

    /// <summary>弧点（ArcTap）时间点集合 / Timings of the arctaps attached to this arc.</summary>
    public List<int> ArcTaps { get; set; }
}
