using System.Globalization;
using System.Text;
using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>
/// 弧（Arc，天空音符）/ An arc (sky note)，序列化为 Arcaea 谱面格式的 <c>arc(...);</c> 语句。
/// </summary>
public class Arc : IArc, IParseable<Arc>
{
    /// <summary>弧颜色 / Arc color，序列化为数字 0~3。</summary>
    public enum ArcColor
    {
        /// <summary>蓝 / Blue，"0"。</summary>
        Blue,

        /// <summary>红 / Red，"1"。</summary>
        Red,

        /// <summary>绿 / Green，"2"。</summary>
        Green,

        /// <summary>灰 / Gray，"3"。</summary>
        Gray
    }

    /// <summary>
    /// 缓动类型 / Easing：s=线性 linear、b=贝塞尔 bezier、si=先慢后快 sine-in、so=先快后慢 sine-out，
    /// 组合形式（sisi 等）表示前后两半段分别使用对应缓动。
    /// </summary>
    public enum ArcEasing
    {
        /// <summary>线性 / Linear，"s"。</summary>
        S,

        /// <summary>先慢后快 / Sine-in，"si"。</summary>
        Si,

        /// <summary>先快后慢 / Sine-out，"so"。</summary>
        So,

        /// <summary>贝塞尔 / Bezier，"b"。</summary>
        B,

        /// <summary>前后两半段均为 sine-in / Sine-in on both halves，"sisi"。</summary>
        SiSi,

        /// <summary>前半 sine-in 后半 sine-out / Sine-in then sine-out，"siso"。</summary>
        SiSo,

        /// <summary>前半 sine-out 后半 sine-in / Sine-out then sine-in，"sosi"。</summary>
        SoSi,

        /// <summary>前后两半段均为 sine-out / Sine-out on both halves，"soso"。</summary>
        SoSo
    }

    /// <summary>
    /// 弧类型 / Arc type：<see cref="Void"/> 序列化为 "true"（虚空弧），
    /// <see cref="Solid"/> 序列化为 "false"（实心弧），<see cref="Designant"/> 序列化为 "designant"。
    /// </summary>
    public enum ArcType
    {
        /// <summary>虚空弧 / Void arc，序列化为 "true"。</summary>
        Void,

        /// <summary>实心弧 / Solid arc，序列化为 "false"，可经 <see cref="ToVoids"/> 展开为空心轮廓。</summary>
        Solid,

        /// <summary>Designant 弧，序列化为 "designant"。</summary>
        Designant
    }

    public Arc(int timing, int endTiming, float startX, float endX, float startY, float endY,
        ArcEasing easing = ArcEasing.S, ArcColor color = ArcColor.Blue, ArcType type = ArcType.Void,
        string hitSound = "none", float smoothness = 1, ICollection<int>? arcTaps = null)
    {
        // Timing 与 EndTiming 成对校验写入，维持 Timing ≤ EndTiming 的不变量 / Validated and set as a pair.
        ChartValidation.SetTiming(this, timing, endTiming);

        StartX = startX;
        EndX = endX;
        Easing = easing;
        StartY = startY;
        EndY = endY;
        Color = color;
        Type = type;
        HitSound = hitSound;
        Smoothness = smoothness;

        // 拷贝外部集合，避免与调用方共享引用 / Copy to decouple from the caller's collection.
        ArcTaps = arcTaps is null ? new() : new(arcTaps);
    }

    public int Timing { get; set; }
    public int EndTiming { get; set; }

    public float StartX { get; set; }
    public float EndX { get; set; }

    public ArcEasing Easing { get; set; }

    public float StartY { get; set; }
    public float EndY { get; set; }

    public ArcColor Color { get; set; }
    public string HitSound { get; set; }
    public ArcType Type { get; set; }

    public float Smoothness { get; set; }

    public List<int> ArcTaps { get; set; }

    /// <summary>
    /// 转换为虚空表示 / Converts to its void representation。
    /// 非 Solid 弧原样返回自身副本；Solid 弧展开为由 12 条弧构成的空心轮廓
    /// （4 条纵向边 + 首尾两端各 4 条零时长封口弧）。
    /// </summary>
    public ICollection<IArc> ToVoids(bool isDesignant)
    {
        if (Type != ArcType.Solid)
        {
            return [Clone()];
        }

        const float offset = 0.1f;
        var type = VoidShapes.VoidType(isDesignant);

        var result = new List<IArc>(12)
        {
            // 纵向轮廓弧：在原弧四周偏移出空心外壳 / Longitudinal outline arcs offset around the original.
            new Arc(Timing, EndTiming, StartX - offset, EndX - offset, StartY - offset, EndY - offset, Easing, type: type, smoothness: Smoothness),
            new Arc(Timing, EndTiming, StartX + offset, EndX + offset, StartY - offset, EndY - offset, Easing, type: type, smoothness: Smoothness),
            new Arc(Timing, EndTiming, StartX, EndX, StartY + offset, EndY + offset, Easing, type: type, smoothness: Smoothness),
            new Arc(Timing, EndTiming, StartX, EndX, StartY - 2 * offset, EndY - 2 * offset, Easing, type: type, smoothness: Smoothness)
        };

        // 首尾两端各补 4 条零时长封口弧 / Instant cap arcs close both ends of the outline.
        AddCaps(Timing);
        AddCaps(EndTiming);

        return result;

        // 局部函数替代 new[]{...} 循环，避免临时数组分配 / Local function, no temp array allocation.
        void AddCaps(int capTiming)
        {
            result.Add(new Arc(capTiming, capTiming, StartX - offset, EndX, StartY - offset, EndY + offset, Easing, type: type, smoothness: Smoothness));
            result.Add(new Arc(capTiming, capTiming, StartX + offset, EndX, StartY - offset, EndY + offset, Easing, type: type, smoothness: Smoothness));
            result.Add(new Arc(capTiming, capTiming, StartX - offset, EndX, StartY - offset, EndY - 2 * offset, Easing, type: type, smoothness: Smoothness));
            result.Add(new Arc(capTiming, capTiming, StartX + offset, EndX, StartY - offset, EndY - 2 * offset, Easing, type: type, smoothness: Smoothness));
        }
    }

    /// <summary>深拷贝（<see cref="ArcTaps"/> 列表亦会复制）/ Deep copy, including the ArcTaps list.</summary>
    public Arc Clone()
    {
        return new Arc(Timing, EndTiming, StartX, EndX, StartY, EndY, Easing, Color, Type, HitSound, Smoothness, ArcTaps);
    }

    /// <summary>ICloneable 的显式实现，转发到类型安全的 <see cref="Clone"/> / Forwards to the typed Clone.</summary>
    object ICloneable.Clone() => Clone();

    /// <summary>
    /// 反序列化 / Deserializes from an Arcaea chart statement of the form
    /// <c>arc(timing,endTiming,startX,endX,easing,startY,endY,color,hitSound,type[,smoothness])[arctap(...),...];</c>，
    /// 与 <see cref="ToString"/> 互为逆操作（round-trip 一致；smoothness 与弧点块可省略，
    /// 字段容忍首尾空白，easing 与 type 不区分大小写）。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null。</exception>
    /// <exception cref="FormatException">文本不是合法的 arc 语句 / The text is not a valid arc statement。</exception>
    /// <exception cref="ArgumentException">timing 大于 endTiming。</exception>
    public static Arc Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var body = ChartParsing.Strip(text.Trim(), "arc(", ";", "arc");

        // 分离主参数与尾部弧点块 / Separate the main arguments from the trailing arctap block.
        var close = body.IndexOf(')');
        if (close < 0)
        {
            throw new FormatException("An arc statement is missing its closing ')'.");
        }

        var fields = ChartParsing.SplitFields(body[..close], 10, 11, "arc");

        return new Arc(
            ChartParsing.ParseInt(fields[0], "timing"),
            ChartParsing.ParseInt(fields[1], "endTiming"),
            ChartParsing.ParseFloat(fields[2], "startX"),
            ChartParsing.ParseFloat(fields[3], "endX"),
            ChartParsing.ParseFloat(fields[5], "startY"),
            ChartParsing.ParseFloat(fields[6], "endY"),
            ParseEasing(fields[4]),
            ParseColor(fields[7]),
            ParseType(fields[9]),
            fields[8].Trim(),
            fields.Length == 11 ? ChartParsing.ParseFloat(fields[10], "smoothness") : 1f,
            ParseArctaps(body[(close + 1)..]));
    }

    /// <summary>尝试反序列化 / Tries to deserialize；失败时返回 false 而不抛异常 / returns false instead of throwing.</summary>
    public static bool TryParse(string? text, out Arc? value)
    {
        return ChartParsing.TryParse(text, Parse, out value);
    }

    /// <summary>序列化为 Arcaea 谱面语句 / Serializes to the Arcaea chart statement <c>arc(...);</c>。</summary>
    public override string ToString()
    {
        // 预分配容量，避免 StringBuilder 内部扩容 / Pre-sized to avoid internal growth.
        var sb = new StringBuilder(96);

        sb.Append("arc(")
            .Append(Timing).Append(',')
            .Append(EndTiming).Append(',')
            .Append(Format(StartX)).Append(',')
            .Append(Format(EndX)).Append(',')
            .Append(FormatEasing(Easing)).Append(',')
            .Append(Format(StartY)).Append(',')
            .Append(Format(EndY)).Append(',')
            .Append(FormatColor(Color)).Append(',')
            .Append(HitSound).Append(',')
            .Append(FormatType(Type));

        if (Smoothness != 1f)
        {
            sb.Append(',').Append(Format(Smoothness));
        }

        sb.Append(')');

        if (ArcTaps.Count <= 0) return sb.Append(';').ToString();

        sb.Append('[').Append("arctap(").Append(ArcTaps[0]).Append(')');

        for (var i = 1; i < ArcTaps.Count; i++)
        {
            sb.Append(",arctap(").Append(ArcTaps[i]).Append(')');
        }

        sb.Append(']');

        return sb.Append(';').ToString();
    }

    /// <summary>两位小数、不变文化的浮点格式化 / Formats with two decimals, invariant culture.</summary>
    private static string Format(float value) => value.ToString("F2", CultureInfo.InvariantCulture);

    // 枚举 → 谱面文本的映射改为静态方法，不依赖实例状态 / Static: no instance state needed.
    private static string FormatEasing(ArcEasing easing) => easing switch
    {
        ArcEasing.S => "s",
        ArcEasing.Si => "si",
        ArcEasing.So => "so",
        ArcEasing.B => "b",
        ArcEasing.SiSi => "sisi",
        ArcEasing.SiSo => "siso",
        ArcEasing.SoSi => "sosi",
        ArcEasing.SoSo => "soso",
        _ => throw new ArgumentOutOfRangeException(nameof(easing), easing, null)
    };

    private static string FormatColor(ArcColor color) => color switch
    {
        ArcColor.Blue => "0",
        ArcColor.Red => "1",
        ArcColor.Green => "2",
        ArcColor.Gray => "3",
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    private static string FormatType(ArcType type) => type switch
    {
        ArcType.Void => "true",
        ArcType.Solid => "false",
        ArcType.Designant => "designant",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    // 以下为序列化的反向映射：谱面文本 → 枚举/集合 / Reverse mappings of the serialization above.

    /// <summary>easing 文本 → 枚举（不区分大小写）/ Parses the easing text (case-insensitive)。</summary>
    /// <exception cref="FormatException">未知的缓动名 / Unknown easing name.</exception>
    private static ArcEasing ParseEasing(string field)
    {
        return field.Trim().ToLowerInvariant() switch
        {
            "s" => ArcEasing.S,
            "si" => ArcEasing.Si,
            "so" => ArcEasing.So,
            "b" => ArcEasing.B,
            "sisi" => ArcEasing.SiSi,
            "siso" => ArcEasing.SiSo,
            "sosi" => ArcEasing.SoSi,
            "soso" => ArcEasing.SoSo,
            _ => throw new FormatException($"Unknown easing: '{field.Trim()}'.")
        };
    }

    /// <summary>颜色编号（0~3）→ 枚举 / Parses the color index (0~3)。</summary>
    /// <exception cref="FormatException">未知的颜色编号 / Unknown color index.</exception>
    private static ArcColor ParseColor(string field)
    {
        return ChartParsing.ParseInt(field, "color") switch
        {
            0 => ArcColor.Blue,
            1 => ArcColor.Red,
            2 => ArcColor.Green,
            3 => ArcColor.Gray,
            _ => throw new FormatException($"Unknown color: '{field.Trim()}'.")
        };
    }

    /// <summary>类型文本（true/false/designant，不区分大小写）→ 枚举 / Parses the type text (case-insensitive)。</summary>
    /// <exception cref="FormatException">未知的弧类型 / Unknown arc type.</exception>
    private static ArcType ParseType(string field)
    {
        return field.Trim().ToLowerInvariant() switch
        {
            "true" => ArcType.Void,
            "false" => ArcType.Solid,
            "designant" => ArcType.Designant,
            _ => throw new FormatException($"Unknown arc type: '{field.Trim()}'.")
        };
    }

    /// <summary>
    /// 解析尾部弧点块 / Parses the trailing arctap block：形如 <c>[arctap(t),arctap(t)...]</c>，整体可省略。
    /// </summary>
    /// <exception cref="FormatException">弧点块格式不合法 / Malformed arctap block.</exception>
    private static List<int>? ParseArctaps(string rest)
    {
        rest = rest.Trim();

        if (rest.Length == 0)
        {
            return null;
        }

        if (!rest.StartsWith('[') || !rest.EndsWith(']'))
        {
            throw new FormatException($"Unexpected content after the arc arguments: '{rest}'.");
        }

        var items = rest[1..^1];

        if (items.Length == 0)
        {
            return [];
        }

        var taps = new List<int>();
        foreach (var item in items.Split(','))
        {
            var token = item.Trim();

            if (!token.StartsWith("arctap(", StringComparison.Ordinal) || !token.EndsWith(')'))
            {
                throw new FormatException($"Invalid arctap: '{item}'.");
            }

            taps.Add(ChartParsing.ParseInt(token["arctap(".Length..^1], "arctap timing"));
        }

        return taps;
    }
}
