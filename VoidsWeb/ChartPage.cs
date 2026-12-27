using System.Globalization;
using VoidsLibrary.Generation;
using VoidsLibrary.Utils;

namespace VoidsWeb;

/// <summary>生成器页面和图标 / Generator page and icon.</summary>
internal static class ChartPage
{
    private const string IconFile = "20947.png";

    public static void MapChartPage(this WebApplication app, string version)
    {
        var easingOptions = string.Concat(Enum.GetNames<TimingUtils.BezierType>().Select(name =>
            name == TimingRequest.DefaultEasing ? $"<option selected>{name}</option>" : $"<option>{name}</option>"));

        app.MapGet("/", async () =>
        {
            var html = await File.ReadAllTextAsync(ResolveWwwrootFile(app, "index.html"));
            var page = html.Replace("__VERSION__", version)
                .Replace("__EASING_OPTIONS__", easingOptions)
                .Replace("__CUBE_DISTANCE__", ArcUtils.DefaultCubeDistance.ToString(CultureInfo.InvariantCulture))
                .Replace("__CUBE_SCALE__", ArcUtils.DefaultCubeScale.ToString(CultureInfo.InvariantCulture));

            return Results.Content(page, "text/html; charset=utf-8");
        });

        app.MapGet($"/{IconFile}", () => TypedResults.PhysicalFile(ResolveWwwrootFile(app, IconFile), "image/png"));
    }

    /// <summary>先查内容根目录，再查程序输出目录 / Checks the content root before the output directory.</summary>
    private static string ResolveWwwrootFile(WebApplication app, string fileName)
    {
        var primary = Path.Combine(app.Environment.ContentRootPath, "wwwroot", fileName);
        return File.Exists(primary) ? primary : Path.Combine(AppContext.BaseDirectory, "wwwroot", fileName);
    }
}
