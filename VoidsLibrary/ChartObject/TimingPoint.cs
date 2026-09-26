using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>
/// 时间轴控制事件 Timing / A timing point，序列化为 <c>timing(t,bpm,beats);</c>。
/// 每个 Timing 事件均会在时间点 t 处生成一条小节线；bpm 决定下落流速与判定间隔，beats 决定小节线间隔。
/// （类名不能也叫 Timing：C# 不允许成员与封闭类型同名（CS0542），而 <see cref="IChartObject.Timing"/> 是必备属性。）
/// </summary>
public class TimingPoint : ITimingPoint, IParseable<TimingPoint>
{
    public TimingPoint(int timing, float bpm, float beats)
    {
        Timing = timing;

        // Bpm 与 Beats 成对校验写入：bpm ≠ 0 时 beats 不可为 0 / Validated and set as a pair.
        ChartValidation.SetBpmBeats(this, bpm, beats);
    }

    public int Timing
    {
        get;
        set
        {
            // 时间戳必须非负，越界直接抛异常 / The timestamp must be non-negative; throws otherwise.
            if (!ChartValidation.IsValidTimingPoint(value))
            {
                throw new ArgumentOutOfRangeException(nameof(Timing), value, "Timing must be greater than or equal to 0.");
            }

            field = value;
        }
    }


    public float Bpm { get; set; }
    public float Beats { get; set; }

    /// <summary>深拷贝 / Deep copy.</summary>
    public TimingPoint Clone() => new(Timing, Bpm, Beats);

    /// <summary>ICloneable 的显式实现，转发到类型安全的 <see cref="Clone"/> / Forwards to the typed Clone.</summary>
    object ICloneable.Clone() => Clone();

    /// <summary>
    /// 反序列化 / Deserializes from an Arcaea chart statement：<c>timing(t,bpm,beats);</c>，
    /// 与 <see cref="ToString"/> 互为逆操作（round-trip 一致，字段容忍首尾空白）。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null。</exception>
    /// <exception cref="FormatException">文本不是合法的 timing 语句 / The text is not a valid timing statement。</exception>
    /// <exception cref="ArgumentOutOfRangeException">时间戳为负 / The timestamp is negative.</exception>
    /// <exception cref="ArgumentException">bpm ≠ 0 时 beats 为 0 / Beats is 0 while Bpm is not。</exception>
    public static TimingPoint Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var fields = ChartParsing.SplitFields(
            ChartParsing.Strip(text.Trim(), "timing(", ");", "timing"), 3, 3, "timing");

        return new TimingPoint(
            ChartParsing.ParseInt(fields[0], "timing"),
            ChartParsing.ParseFloat(fields[1], "bpm"),
            ChartParsing.ParseFloat(fields[2], "beats"));
    }

    /// <summary>尝试反序列化 / Tries to deserialize；失败时返回 false 而不抛异常 / returns false instead of throwing.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out TimingPoint? value)
    {
        return ChartParsing.TryParse(text, Parse, out value);
    }

    /// <summary>序列化为 Arcaea 谱面语句 / Serializes to the Arcaea chart statement <c>timing(t,bpm,beats);</c>。</summary>
    public override string ToString()
    {
        return $"timing({Timing},{Format(Bpm)},{Format(Beats)});";
    }

    /// <summary>两位小数、不变文化的浮点格式化 / Formats with two decimals, invariant culture.</summary>
    private static string Format(float value) => value.ToString("F2", CultureInfo.InvariantCulture);
}
