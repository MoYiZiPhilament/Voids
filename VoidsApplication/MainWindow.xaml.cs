using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using VoidsLibrary.Generation;
using VoidsLibrary.Utils;

namespace VoidsApplication;

/// <summary>处理三个生成页面的输入和共享输出 / Handles input and shared output for the three generator pages.</summary>
public partial class MainWindow : Window
{
    /// <summary>显示构建时写入的产品版本 / Displays the product version supplied at build time.</summary>
    private static readonly string Version = typeof(MainWindow).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public MainWindow()
    {
        InitializeComponent();

        Title = $"Voids 谱面生成器 / Voids Chart Generator v{Version}";
        VersionText.Text = $"Voids Chart Generator v{Version}";

        TpEasingBox.ItemsSource = Enum.GetNames<TimingUtils.BezierType>();
        TpEasingBox.SelectedItem = TimingRequest.DefaultEasing;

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

        if (CardExternal.IsChecked == true)
        {
            return ChartTypes.ExternalRain;
        }

        return IsCube ? ChartTypes.Cube : ChartTypes.LowestRain;
    }

    /// <summary>读取 ArcRain 表单并生成弧 / Generates arcs from the ArcRain form.</summary>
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

        ShowResult(() => ChartDispatch.Generate(request), "条弧");
    }

    /// <summary>读取 Timing 表单并生成变速序列 / Generates a timing series from the Timing form.</summary>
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
            TpEasingBox.SelectedItem as string ?? TimingRequest.DefaultEasing);

        ShowResult(() => ChartDispatch.GenerateTimings(request), "条 timing");
    }

    /// <summary>将输入的谱面虚空化 / Converts the input chart to void outlines.</summary>
    private void Voidlize_Click(object sender, RoutedEventArgs e)
    {
        ShowResult(() => ChartDispatch.Voidlize(ChartInputBox.Text, ParseDesignantCheck.IsChecked == true,
            ParseTimingGroupCheck.IsChecked == true), "条弧");
    }

    private void ShowResult(Func<GeneratedChart> generate, string unit)
    {
        GeneratedChart chart;
        try
        {
            chart = generate();
        }
        catch (ArgumentException ex)
        {
            SetStatus($"生成失败 / invalid: {ex.Message}", StatusKind.Err);
            return;
        }

        OutputBox.Text = chart.Text;
        if (chart.Warning is not null)
        {
            SetStatus($"警告 / warning: {chart.Warning}", StatusKind.Warn);
        }
        else
        {
            SetStatus($"{chart.Method} · {chart.Count} {unit} · 已暂存 id {chart.Id}", StatusKind.Ok);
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
        return IsCube && TryFloat(box, out var value) ? value : null;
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
