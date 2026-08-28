using VoidsLibrary.ChartObject;

namespace VoidsLibrary.Interface;

/// <summary>
/// 可转换为虚空表示（一组弧）的谱面物件 / A chart object convertible to its void representation (arcs).
/// </summary>
public interface IVoidable : IChartObject
{
    /// <summary>
    /// 转换为虚空表示 / Converts to the void representation。
    /// <paramref name="isDesignant"/> 为 true 时轮廓弧使用 Designant 类型，否则使用 Void 类型。
    /// </summary>
    public ICollection<IArc> ToVoids(bool isDesignant);
}
