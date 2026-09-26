using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using VoidsLibrary.Utils;

namespace VoidsApplication;

/// <summary>
/// 主窗口：VoidsWeb 页面的桌面等价物 / Desktop twin of the VoidsWeb page——
/// 顶部标签切换「ArcRain 生成」与「反序列化」两个子页，右侧共享结果框；
/// 不经 HTTP，直接进程内调用 <see cref="ChartDispatch"/> / calls the library in-process。
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>当前版本 / Current version（与 VoidsWeb 一致）。</summary>
    private const string Version = "1.4.0a";

    public MainWindow()
    {
        InitializeComponent();

        Title = $"Voids 谱面生成器 / Voids Chart Generator v{Version}";
        VersionText.Text = $"Voids Chart Generator v{Version}";

        // 贝塞尔类型选项与库中 BezierType 枚举一一对应 / Easing options mirror TimingUtils.BezierType.
        foreach (var name in Enum.GetNames<TimingUtils.BezierType>())
        {
            TpEasingBox.Items.Add(name);
        }
        TpEasingBox.SelectedItem = nameof(TimingUtils.BezierType.OutBack);

        SyncParamFields();
    }

    // 标签切换 / Tab switching.
    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        // XAML 解析期首个 Checked 早于字段生成 / fires during parse before fields exist.
        if (PageRain is null || PageTiming is null || PageParse is null)
        {
            return;
        }

        PageRain.Visibility = TabRain.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageTiming.Visibility = TabTiming.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageParse.Visibility = TabParse.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    // 参数3/4 只有界外方块雨会用到：其他类型禁用 / Params 3/4 only apply to cube.
    private bool IsCube => CardCube.IsChecked == true;

    private void Type_Changed(object sender, RoutedEventArgs e)
    {
        if (Param3Field is null)
        {
            return;
        }

        SyncParamFields();
    }

    private void SyncParamFields()
    {
        Param3Field.IsEnabled = IsCube;
        Param4Field.IsEnabled = IsCube;
    }

    private string SelectedType()
    {
        if (CardInternal.IsChecked == true)
        {
            return ChartTypes.InternalRain;
        }

        return CardExternal.IsChecked == true
            ? ChartTypes.ExternalRain
            : CardCube.IsChecked == true
                ? ChartTypes.Cube
                : ChartTypes.LowestRain;
    }

    /// <summary>生成：等价于网页版 POST /api/generate，参数校验失败显示为红色状态 / Generate.</summary>
    private void Generate_Click(object sender, RoutedEventArgs e)
    {
        if (!TryInt(TimingBox, out var timing) || !TryInt(EndTimingBox, out var endTiming) ||
            !TryInt(Param1Box, out var step) || !TryInt(Param2Box, out var duration))
        {
            SetStatus("必填参数缺失或不是整数 / required fields missing or not integers", StatusKind.Err);
            return;
        }

        var request = new GenerateRequest(SelectedType(), timing, endTiming, step, duration,
            CubeParam(Param3Box), CubeParam(Param4Box), DesignantCheck.IsChecked == true,
            TimingGroupCheck.IsChecked == true);

        try
        {
            var response = ChartDispatch.Generate(request);
            OutputBox.Text = response.Text;
            SetStatus($"{response.Method} · {response.Count} 条弧 · 已暂存 id {response.Id}", StatusKind.Ok);
        }
        catch (ArgumentException ex)
        {
            // 与网页版 HTTP 400 对应 / the desktop equivalent of the web's HTTP 400.
            SetStatus($"生成失败 / invalid: {ex.Message}", StatusKind.Err);
        }
    }

    /// <summary>Timing 生成：等价于网页版 POST /api/timing，参数校验失败显示为红色状态 / Bezier timing series.</summary>
    private void Timing_Click(object sender, RoutedEventArgs e)
    {
        if (!TryInt(TpTimingBox, out var timing) || !TryInt(TpEndTimingBox, out var endTiming) ||
            !TryFloat(TpStartBpmBox, out var startBpm) || !TryFloat(TpEndBpmBox, out var endBpm) ||
            !TryInt(TpSegmentsBox, out var segments) || !TryFloat(TpBeatsBox, out var beats))
        {
            SetStatus("必填参数缺失或不是数字 / required fields missing or not numeric", StatusKind.Err);
            return;
        }

        var request = new TimingRequest(timing, endTiming, startBpm, endBpm, segments, beats,
            TpEasingBox.SelectedItem as string ?? nameof(TimingUtils.BezierType.OutBack));

        try
        {
            var response = ChartDispatch.GenerateTimings(request);
            OutputBox.Text = response.Text;
            SetStatus($"{response.Method} · {response.Count} 条 timing · 已暂存 id {response.Id}", StatusKind.Ok);
        }
        catch (ArgumentException ex)
        {
            // 与网页版 HTTP 400 对应 / the desktop equivalent of the web's HTTP 400.
            SetStatus($"生成失败 / invalid: {ex.Message}", StatusKind.Err);
        }
    }

    /// <summary>反序列化（虚空化）：等价于网页版 POST /api/voidlize / Voidlize.</summary>
    private void Voidlize_Click(object sender, RoutedEventArgs e)
    {
        var response = ChartDispatch.Voidlize(ChartInputBox.Text, ParseDesignantCheck.IsChecked == true,
            ParseTimingGroupCheck.IsChecked == true);
        OutputBox.Text = response.Text;

        if (response.Warning is not null)
        {
            SetStatus($"警告 / warning: {response.Warning}", StatusKind.Warn);
        }
        else
        {
            SetStatus($"voidlize · {response.Count} 条弧 · 已暂存 id {response.Id}", StatusKind.Ok);
        }
    }

    // 工具栏 / Toolbar.
    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(OutputBox.Text);
            SetStatus("已复制到剪贴板 / copied", StatusKind.Ok);
        }
        catch
        {
            SetStatus("复制失败 / copy failed", StatusKind.Err);
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        OutputBox.Clear();
        SetStatus("已清空 / cleared");
    }

    /// <summary>下载：网页版为浏览器下载，桌面版用保存对话框 / Download via SaveFileDialog.</summary>
    private void Download_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "文本文件 / Text (*.txt)|*.txt|所有文件 / All files (*.*)|*.*",
            FileName = $"voids-arcs-{DateTimeOffset.Now.ToUnixTimeMilliseconds()}.txt",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        File.WriteAllText(dialog.FileName, OutputBox.Text);
        SetStatus($"已保存 / saved: {dialog.FileName}", StatusKind.Ok);
    }

    // 输入解析 / Input parsing（留空或非法的可选参数回退为 null 即库默认值 / blank or invalid optional params fall back to library defaults）.
    private static bool TryInt(TextBox box, out int value)
    {
        return int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryFloat(TextBox box, out float value)
    {
        return float.TryParse(box.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private float? CubeParam(TextBox box)
    {
        var raw = box.Text.Trim();

        return IsCube && raw.Length > 0 &&
               float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    private enum StatusKind
    {
        Muted,
        Ok,
        Warn,
        Err,
    }

    private void SetStatus(string text, StatusKind kind = StatusKind.Muted)
    {
        StatusText.Text = text;
        StatusText.Foreground = (System.Windows.Media.Brush)FindResource(kind switch
        {
            StatusKind.Ok => "OkBrush",
            StatusKind.Warn => "WarnBrush",
            StatusKind.Err => "DangerBrush",
            _ => "MutedBrush",
        });
    }
}
