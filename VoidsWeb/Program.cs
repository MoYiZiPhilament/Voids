using System.Reflection;
using VoidsWeb.Api;

namespace VoidsWeb;

/// <summary>本机 Web 服务入口 / Entry point for the loopback web server.</summary>
public static class Program
{
    private const string ListenUrl = "http://localhost:8801";
    private static readonly string Version = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls(ListenUrl);

        var app = builder.Build();
        app.MapChartPage(Version);
        app.MapChartEndpoints();

        app.Logger.LogInformation("VoidsWeb 已启动 / listening on {Url}", ListenUrl);
        app.Run();
    }
}
