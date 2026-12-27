namespace VoidsWeb.Api;

/// <summary>生成和取回结果的响应 / Response for generation and result retrieval.</summary>
public sealed record GenerateResponse(Guid Id, string Method, int Count, string Text);

/// <summary>虚空化响应 / Voidlize response.</summary>
public sealed record VoidlizeResponse(Guid Id, int Count, string Text, string? Warning);

/// <summary>错误响应 / Error response.</summary>
public sealed record ErrorResponse(string Error);
