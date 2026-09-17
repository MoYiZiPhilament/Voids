using System.Diagnostics.CodeAnalysis;

namespace VoidsLibrary.Interface;

/// <summary>
/// 谱面物件的谱面文本反序列化契约 / Contract for deserializing chart objects from chart text：
/// 以静态抽象成员声明 Parse/TryParse，由具体物件经 CRTP 模式实现（如 Tap : IParseable&lt;Tap&gt;），
/// 使解析可以泛型分发（where T : IParseable&lt;T&gt;）。
/// 不挂在 IChartObject 上，因为单一解析签名无法适配所有类型；
/// 类型参数只能是具体类而非 ITap 等契约接口（C# 不允许接口作为此类 TSelf 类型参数，CS8920）。
/// </summary>
/// <typeparam name="T">实现该契约的类型自身 / The implementing type itself.</typeparam>
public interface IParseable<T> where T : IParseable<T>
{
    /// <summary>从谱面文本反序列化 / Deserializes from chart text.</summary>
    public static abstract T Parse(string text);

    /// <summary>尝试反序列化 / Tries to deserialize；失败时返回 false 而不抛异常 / returns false instead of throwing.</summary>
    public static abstract bool TryParse(string? text, [NotNullWhen(true)] out T? value);
}
