using System.Diagnostics.CodeAnalysis;
using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>地面长条 Hold / A ground hold note，序列化为 <c>hold(timing,endTiming,lane);</c>。</summary>
public class Hold : IHold, IParseable<Hold>
{
    public Hold(int timing, int endTiming, int lane)
    {
        // Timing 与 EndTiming 成对校验写入，维持 Timing ≤ EndTiming 的不变量 / Validated and set as a pair.
        ChartValidation.SetTiming(this, timing, endTiming);
        Lane = lane;
    }

    public int Timing { get; set; }
    public int EndTiming { get; set; }

    public int Lane
    {
        get;
        set
        {
            // 轨道越界直接抛异常，保证 Lane 始终有效 / Throws on out-of-range lanes.
            if (!ChartValidation.IsValidLane(value))
            {
                throw new ArgumentOutOfRangeException(nameof(Lane), value, "Lane must be between 0 and 5.");
            }

            field = value;
        }
    }

    /// <summary>
    /// 转换为覆盖 Hold 全时长的矩形虚空轮廓
    /// / Converts to the 4-arc rectangle void outline spanning the whole hold（见 <see cref="VoidShapes.LaneRectangle"/>）。
    /// </summary>
    public ICollection<IArc> ToVoids(bool isDesignant)
    {
        return VoidShapes.LaneRectangle(Timing, EndTiming, Lane, VoidShapes.VoidType(isDesignant));
    }

    /// <summary>深拷贝 / Deep copy.</summary>
    public Hold Clone() => new(Timing, EndTiming, Lane);

    /// <summary>ICloneable 的显式实现，转发到类型安全的 <see cref="Clone"/> / Forwards to the typed Clone.</summary>
    object ICloneable.Clone() => Clone();

    /// <summary>
    /// 反序列化 / Deserializes from an Arcaea chart statement：<c>hold(timing,endTiming,lane);</c>，
    /// 与 <see cref="ToString"/> 互为逆操作（round-trip 一致，字段容忍首尾空白）。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null。</exception>
    /// <exception cref="FormatException">文本不是合法的 Hold 语句 / The text is not a valid hold statement。</exception>
    /// <exception cref="ArgumentException">timing 大于 endTiming。</exception>
    /// <exception cref="ArgumentOutOfRangeException">轨道越界 / The lane is out of range.</exception>
    public static Hold Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var fields = ChartParsing.SplitFields(
            ChartParsing.Strip(text.Trim(), "hold(", ");", "hold"), 3, 3, "hold");

        return new Hold(
            ChartParsing.ParseInt(fields[0], "timing"),
            ChartParsing.ParseInt(fields[1], "endTiming"),
            ChartParsing.ParseInt(fields[2], "lane"));
    }

    /// <summary>尝试反序列化 / Tries to deserialize；失败时返回 false 而不抛异常 / returns false instead of throwing.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Hold? value)
    {
        return ChartParsing.TryParse(text, Parse, out value);
    }

    /// <summary>序列化为 Arcaea 谱面语句 / Serializes to the Arcaea chart statement.</summary>
    public override string ToString()
    {
        return $"hold({Timing},{EndTiming},{Lane});";
    }
}
