using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>按固定区域格式解析谱面字段 / Parses chart fields using invariant culture.</summary>
internal static class ChartParsing
{
    /// <summary>解析字段数固定的简单语句 / Parses a simple statement with a fixed number of fields.</summary>
    public static string[] ParseFields(string text, string prefix, int count, string kind)
    {
        var content = Strip(text, prefix, ");", kind);
        return SplitFields(content, count, count, kind);
    }

    /// <summary>去掉首尾空白和语句定界符 / Removes outer whitespace and statement delimiters.</summary>
    /// <exception cref="FormatException">前缀或结尾不匹配 / The prefix or suffix does not match.</exception>
    public static string Strip(string text, string prefix, string suffix, string kind)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();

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

    /// <summary>将格式或参数错误转换为解析失败 / Treats format and argument errors as a failed parse.</summary>
    public static bool TryParse<T>(string? text, [NotNullWhen(true)] out T? value) where T : class, IParseable<T>
    {
        if (text is null)
        {
            value = null;
            return false;
        }

        try
        {
            value = T.Parse(text);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            value = null;
            return false;
        }
    }
}
