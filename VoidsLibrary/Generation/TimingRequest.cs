using VoidsLibrary.Utils;

namespace VoidsLibrary.Generation;

/// <summary>贝塞尔 Timing 生成参数，缓动名忽略大小写 / Timing request with a case-insensitive easing name.</summary>
public sealed record TimingRequest(
    int Timing,
    int EndTiming,
    float StartBpm,
    float EndBpm,
    int Segments,
    float Beats,
    string Easing)
{
    /// <summary>界面初始选项，API 仍须传入缓动名 / Initial UI selection. API requests still require an easing.</summary>
    public const string DefaultEasing = nameof(TimingUtils.BezierType.OutBack);
}
