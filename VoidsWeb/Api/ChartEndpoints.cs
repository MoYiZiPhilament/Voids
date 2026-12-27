using VoidsLibrary.Generation;

namespace VoidsWeb.Api;

/// <summary>谱面请求的 HTTP 绑定和响应 / HTTP binding and responses for chart operations.</summary>
internal static class ChartEndpoints
{
    public static void MapChartEndpoints(this WebApplication app)
    {
        var store = new ResultStore();

        app.MapPost("/api/generate", (GenerateRequest request) =>
            GenerateAndStore(() => ChartGenerator.Generate(request)));
        app.MapPost("/api/timing", (TimingRequest request) =>
            GenerateAndStore(() => ChartGenerator.GenerateTimings(request)));

        app.MapPost("/api/voidlize", async (HttpRequest request, bool isDesignant = false, bool useTimingGroup = false) =>
        {
            using var reader = new StreamReader(request.Body);
            var text = await reader.ReadToEndAsync();
            var result = ChartGenerator.Voidlize(text, isDesignant, useTimingGroup);
            var chart = store.Add(result);

            // 仅首次响应带警告，按编号取回时使用统一格式 / Only the initial response includes the warning.
            return Results.Json(new VoidlizeResponse(chart.Id, chart.Count, chart.Text, result.Warning));
        });

        app.MapGet("/api/results/{id:guid}", (Guid id) =>
        {
            var chart = store.Find(id);
            return chart is not null
                ? Results.Json(chart)
                : Results.NotFound(new ErrorResponse($"未找到结果 / result not found: {id}"));
        });

        IResult GenerateAndStore(Func<ChartResult> generate)
        {
            ChartResult result;
            try
            {
                result = generate();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new ErrorResponse(ex.Message));
            }

            return Results.Json(store.Add(result));
        }
    }
}
