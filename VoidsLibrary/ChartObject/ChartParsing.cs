using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace VoidsLibrary.ChartObject;

/// <summary>
/// 反序列化共享的文本解析助手 / Shared text-parsing helpers for deserialization。
/// 统一使用不变文化，字段容忍首尾空白 / Invariant culture throughout; fields tolerate surrounding whitespace。
/// </summary>
internal static class ChartParsing
{
    /// <summary>
    /// 剥离前缀与结尾定界符，返回中间内容 / Strips the prefix and suffix delimiters, returns the content between them。
    /// </summary>
    /// <exception cref="FormatException">前缀或结尾不匹配 / The prefix or suffix does not match.</exception>
    public static string Strip(string text, string prefix, string suffix, string kind)
    {
        if (!text.StartsWith(prefix, StringComparison.Ordinal) || !text.EndsWith(suffix, StringComparison.Ordinal))
        {
            throw new FormatException($"Expected a {kind} statement of the form '{prefix}...{suffix}'.");
        }

        return text[prefix.Length..^suffix.Length];
    }

    /// <summary>按逗号切分并校验字段数 / Splits by comma, enforcing the field count.</summary>
    /// <exception cref="FormatException">字段数不符 / Unexpected field count.</exception>
    public static string[] SplitFields(string content, int minCount, int maxCount, string kind)
    {
        var fields = content.Split(',');

        if (fields.Length < minCount || fields.Length > maxCount)
        {
            throw new FormatException($"A {kind} statement expects {minCount}~{maxCount} fields, got {fields.Length}.");
        }

        return fields;
    }

    /// <summary>解析整数字段 / Parses an integer field。</summary>
    /// <exception cref="FormatException">不是合法整数 / Not a valid integer.</exception>
    public static int ParseInt(string field, string name)
    {
        return !int.TryParse(field.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? throw new FormatException($"Invalid {name}: '{field.Trim()}'.")
            : value;
    }

    /// <summary>解析浮点字段 / Parses a float field。</summary>
    /// <exception cref="FormatException">不是合法浮点数 / Not a valid float.</exception>
    public static float ParseFloat(string field, string name)
    {
        return !float.TryParse(field.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? throw new FormatException($"Invalid {name}: '{field.Trim()}'.")
            : value;
    }

    /// <summary>
    /// 把 Parse 包装成 TryParse 风格 / Wraps a parse delegate into a TryParse-style method：
    /// 任何 <see cref="FormatException"/> 或 <see cref="ArgumentException"/>（含越界）都转为 false。
    /// </summary>
    public static bool TryParse<T>(string? text, Func<string, T> parse, [NotNullWhen(true)] out T? value) where T : class
    {
        try
        {
            value = parse(text!);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            value = null;
            return false;
        }
    }
}
