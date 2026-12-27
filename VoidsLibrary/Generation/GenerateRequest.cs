namespace VoidsLibrary.Generation;

/// <summary>ArcRain 生成参数 / Parameters for an ArcRain effect.</summary>
/// <param name="Type">效果标识 / Effect identifier from <see cref="ChartTypes"/>.</param>
/// <param name="Timing">起始时间（毫秒）/ Start time in milliseconds.</param>
/// <param name="EndTiming">结束时间（毫秒）/ End time in milliseconds.</param>
/// <param name="Param1">步进（毫秒）/ Step in milliseconds.</param>
/// <param name="Param2">时长（毫秒）/ Duration in milliseconds.</param>
/// <param name="Param3">方块间距，留空使用默认值 / Optional cube distance.</param>
/// <param name="Param4">方块大小，留空使用默认值 / Optional cube scale.</param>
/// <param name="IsDesignant">是否生成 Designant 弧 / Whether to generate Designant arcs.</param>
/// <param name="UseTimingGroup">是否整体分组 / Whether to wrap the output in a timing group.</param>
public sealed record GenerateRequest(
    string Type,
    int Timing,
    int EndTiming,
    int Param1,
    int Param2,
    float? Param3,
    float? Param4,
    bool IsDesignant,
    bool UseTimingGroup);
