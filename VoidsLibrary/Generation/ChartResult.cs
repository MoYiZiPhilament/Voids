namespace VoidsLibrary.Generation;

/// <summary>序列化后的谱面，条数不含分组首尾 / Serialized chart with a count excluding group delimiters.</summary>
public sealed record ChartResult(string Method, int Count, string Text, string? Warning = null);
