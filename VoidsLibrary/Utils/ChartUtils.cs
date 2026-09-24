using VoidsLibrary.ChartObject;
using VoidsLibrary.Interface;

namespace VoidsLibrary.Utils;

/// <summary>
/// 谱面文本的批量工具 / Batch utilities for chart text：
/// 把整段谱面语句解析为物件集合，并统一转换为虚空弧 / parse whole chart statements into objects and voidlize them.
/// </summary>
public static class ChartUtils
{
    /// <summary>
    /// 解析谱面文本 / Parses chart text into chart objects：
    /// 以 ';' 切分语句，逐条尝试识别为 Tap、Hold 或 Arc，未识别的语句直接跳过
    /// / splits on ';' into statements, tries each as Tap/Hold/Arc in turn, silently skips unrecognized ones。
    /// 语句片段可省略结尾的分号（切分时已补回）/ the trailing semicolon may be omitted in the input。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null。</exception>
    public static ICollection<IVoidable> ParseChart(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var result = new List<IVoidable>();

        foreach (var part in text.Split(';'))
        {
            // 分号只是切分符，Parse 要求语句以其结尾 / ';' is only the delimiter; Parse methods expect it back.
            var statement = part.Trim() + ';';

            if (Tap.TryParse(statement, out var tap))
            {
                result.Add(tap);
            }
            else if (Hold.TryParse(statement, out var hold))
            {
                result.Add(hold);
            }
            else if (Arc.TryParse(statement, out var arc))
            {
                result.Add(arc);
            }
        }

        return result;
    }

    /// <summary>
    /// 虚空化 / Voidlizes chart objects：对每个物件调用 <see cref="IVoidable.ToVoids"/> 并汇总全部弧
    /// / calls ToVoids on every object and collects all resulting arcs。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="objects"/> 为 null。</exception>
    public static ICollection<IArc> Voidlize(IEnumerable<IVoidable> objects, bool isDesignant)
    {
        ArgumentNullException.ThrowIfNull(objects);

        var result = new List<IArc>();

        foreach (var obj in objects)
        {
            result.AddRange(obj.ToVoids(isDesignant));
        }

        return result;
    }

    /// <summary>
    /// 序列化弧集合为谱面文本 / Serializes arcs into chart text：
    /// 默认每行一条弧语句；<paramref name="useTimingGroup"/> 为 true 时整体包进一条
    /// <c>timinggroup(){...};</c> 语句 / when true the whole output is wrapped in a single timing group。
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="arcs"/> 为 null。</exception>
    public static string SerializeArcs(IEnumerable<IArc> arcs, bool useTimingGroup)
    {
        ArgumentNullException.ThrowIfNull(arcs);

        return !useTimingGroup
            ? string.Join('\n', arcs.Select(arc => arc.ToString()))
            : new TimingGroup(arcs).ToString();
    }
}
