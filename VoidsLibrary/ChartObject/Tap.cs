using System.Diagnostics.CodeAnalysis;
using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>地面音符 Tap / A ground tap note，序列化为 <c>(timing,lane);</c>。</summary>
public class Tap : ITap, IParseable<Tap>
{
    /// <summary>为 Tap 生成的虚空轮廓时长（毫秒）/ Duration in ms of the generated void outline.</summary>
    private const int VoidDuration = 20;

    public Tap(int timing, int lane)
    {
        Timing = timing;
        Lane = lane;
    }

    public int Timing { get; set; }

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
    /// 转换为时长 <see cref="VoidDuration"/> 毫秒的矩形虚空轮廓
    /// / Converts to the 4-arc rectangle void outline（见 <see cref="VoidShapes.LaneRectangle"/>）。
    /// </summary>
    public ICollection<IArc> ToVoids(bool isDesignant)
    {
        return VoidShapes.LaneRectangle(Timing, Timing + VoidDuration, Lane, VoidShapes.VoidType(isDesignant));
    }

    /// <summary>深拷贝 / Deep copy.</summary>
    public Tap Clone() => new(Timing, Lane);

    /// <summary>ICloneable 的显式实现，转发到类型安全的 <see cref="Clone"/> / Forwards to the typed Clone.</summary>
    object ICloneable.Clone() => Clone();

    /// <summary>
    /// 反序列化 / Deserializes from an Arcaea chart statement：<c>(timing,lane);</c>，
    /// 与 <see cref="ToString"/> 互为逆操作（round-trip 一致，字段容忍首尾空白）。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null。</exception>
    /// <exception cref="FormatException">文本不是合法的 Tap 语句 / The text is not a valid tap statement。</exception>
    /// <exception cref="ArgumentOutOfRangeException">轨道越界 / The lane is out of range.</exception>
    public static Tap Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var fields = ChartParsing.SplitFields(
            ChartParsing.Strip(text.Trim(), "(", ");", "tap"), 2, 2, "tap");

        return new Tap(
            ChartParsing.ParseInt(fields[0], "timing"),
            ChartParsing.ParseInt(fields[1], "lane"));
    }

    /// <summary>尝试反序列化 / Tries to deserialize；失败时返回 false 而不抛异常 / returns false instead of throwing.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Tap? value)
    {
        return ChartParsing.TryParse(text, Parse, out value);
    }

    /// <summary>序列化为 Arcaea 谱面语句 / Serializes to the Arcaea chart statement.</summary>
    public override string ToString()
    {
        return $"({Timing},{Lane});";
    }
}
