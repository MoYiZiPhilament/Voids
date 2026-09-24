using System.Text;
using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>
/// 时间点分组 / A timing group：序列化为 <c>timinggroup(){</c>、
/// 每行两条缩进空格的一个成员语句、结尾 <c>};</c> 的组语句
/// / a container serialized as <c>timinggroup(){ ... };</c> with one indented member per line。
/// </summary>
public class TimingGroup : ITimingGroup
{
    public TimingGroup()
    {
        Objects = new List<IChartObject>();
    }

    public TimingGroup(IEnumerable<IChartObject> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);

        // 拷贝外部集合，避免与调用方共享引用 / Copy to decouple from the caller's collection.
        Objects = new List<IChartObject>(objects);
    }

    public ICollection<IChartObject> Objects { get; set; }

    /// <summary>序列化为组语句 / Serializes to the <c>timinggroup(){...};</c> statement.</summary>
    public override string ToString()
    {
        var sb = new StringBuilder(16);

        sb.Append("timinggroup(){");

        foreach (var obj in Objects)
        {
            sb.Append('\n').Append("  ").Append(obj);
        }

        sb.Append("\n};");
        return sb.ToString();
    }
}
