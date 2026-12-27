namespace VoidsLibrary.ChartObject;

/// <summary>
/// 构建虚空轮廓的共享几何助手 / Shared geometry helpers for building void arc outlines。
/// 坐标系 / Coordinate system：X 为横向，六条轨道的中心位于 -0.75 ~ 1.75（间距 <see cref="LaneWidth"/>）；Y 为高度。
/// </summary>
internal static class VoidShapes
{
    /// <summary>相邻轨道中心的横向间距 / Horizontal distance between adjacent lane centers.</summary>
    public const float LaneWidth = 0.5f;

    /// <summary>轨道物件虚空轮廓的半宽 / Half width of a lane object's void outline.</summary>
    public const float HalfWidth = 0.2f;

    /// <summary>轨道物件虚空轮廓所在的 Y 坐标（地面高度）/ Y of lane object void outlines (ground level).</summary>
    public const float BaseY = -0.2f;

    /// <summary>第一条轨道（lane 0）中心的 X 坐标 / X of the first lane's center.</summary>
    private const float FirstLaneX = -0.75f;

    /// <summary>isDesignant 为 true 时选择 Designant 类型，否则选择 Void 类型 / Selects the outline arc type.</summary>
    public static Arc.ArcType VoidType(bool isDesignant) =>
        isDesignant ? Arc.ArcType.Designant : Arc.ArcType.Void;

    /// <summary>轨道索引 → 轨道中心 X 坐标 / Maps a lane index to the X of its center.</summary>
    private static float LaneToX(int lane) => FirstLaneX + lane * LaneWidth;

    /// <summary>
    /// 构建轨道物件的矩形虚空轮廓 / Builds the rectangle void outline of a lane object：
    /// 2 条纵向长边 + 首尾各 1 条零时长横边，共 4 条弧。
    /// </summary>
    public static Arc[] LaneRectangle(int timing, int endTiming, int lane, Arc.ArcType type)
    {
        var x = LaneToX(lane);

        return
        [
            // 纵向长边 / Longitudinal edges.
            new Arc(timing, endTiming, x - HalfWidth, x - HalfWidth, BaseY, BaseY, type: type),
            new Arc(timing, endTiming, x + HalfWidth, x + HalfWidth, BaseY, BaseY, type: type),
            // 首尾零时长横边，封住轮廓两端 / Instant horizontal edges capping both ends.
            new Arc(timing, timing, x - HalfWidth, x + HalfWidth, BaseY, BaseY, type: type),
            new Arc(endTiming, endTiming, x - HalfWidth, x + HalfWidth, BaseY, BaseY, type: type)
        ];
    }

    /// <summary>构建实心弧的四条纵边和两端封口 / Builds four longitudinal edges and two end caps for a solid arc.</summary>
    public static List<IArc> ArcOutline(IArc source, Arc.ArcType type)
    {
        const float offset = 0.1f;
        var outline = new List<IArc>(12)
        {
            Side(source.StartX - offset, source.EndX - offset, -offset),
            Side(source.StartX + offset, source.EndX + offset, -offset),
            Side(source.StartX, source.EndX, offset),
            Side(source.StartX, source.EndX, -2 * offset)
        };

        AddCap(source.Timing, source.StartX, source.StartY);
        AddCap(source.EndTiming, source.EndX, source.EndY);
        return outline;

        Arc Side(float startX, float endX, float dy)
        {
            return new Arc(source.Timing, source.EndTiming, startX, endX, source.StartY + dy, source.EndY + dy,
                source.Easing, type: type, smoothness: source.Smoothness);
        }

        void AddCap(int timing, float x, float y)
        {
            outline.Add(Edge(x - offset, y + offset));
            outline.Add(Edge(x + offset, y + offset));
            outline.Add(Edge(x - offset, y - 2 * offset));
            outline.Add(Edge(x + offset, y - 2 * offset));

            Arc Edge(float startX, float endY)
            {
                return new Arc(timing, timing, startX, x, y - offset, endY, source.Easing,
                    type: type, smoothness: source.Smoothness);
            }
        }
    }
}
