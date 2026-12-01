using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Ion.Modules.Analysis.Simulation;
using ScottPlot;
using ScottPlot.Plottables;

namespace Ion.Modules.Analysis.Views;

public partial class AnalysisView : UserControl
{
    private const double TargetTemperature = 42;
    private static readonly Color Cyan = Color.FromHex("#63DCF5");
    private static readonly Color Amber = Color.FromHex("#FFC47A");
    private static readonly Color AxisColor = Color.FromHex("#BCC9D8");

    private readonly DispatcherTimer _sampleTimer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromSeconds(1d / AnalysisDemoData.SamplesPerSecond)
    };

    private readonly DataStreamer _channelA;
    private readonly DataStreamer _channelB;
    private bool _playbackEnabled = true;
    private long _nextSample;

    public AnalysisView()
    {
        InitializeComponent();

        ConfigureHistoryPlot();
        ConfigureHeatmapPlot();
        ConfigurePlot(LivePlot.Plot, "Window time (s)", "Amplitude (mV)");
        _channelA = AddChannel("A", Cyan);
        _channelB = AddChannel("B", Amber);
        ConfigureLegend(LivePlot.Plot);

        _sampleTimer.Tick += (_, _) =>
        {
            var (a, b) = AnalysisDemoData.GetSensorSample(_nextSample++);
            _channelA.Add(a);
            _channelB.Add(b);
            ShowLatestSample(a, b);
            LivePlot.Refresh();
        };
        SeedLiveDemo();
    }

    private void ConfigureHistoryPlot()
    {
        Plot plot = HistoryPlot.Plot;
        ConfigurePlot(plot, "Time (s)", "Temperature (°C)");
        var (seconds, temperature) = AnalysisDemoData.CreateTemperatureHistory();

        var measured = plot.Add.Scatter(seconds, temperature, Cyan);
        measured.MarkerSize = 0;
        measured.LineWidth = 2;
        measured.LegendText = "Measured";

        var target = plot.Add.HorizontalLine(TargetTemperature, 1.5f, Amber, LinePattern.Dashed);
        target.LegendText = "Target";
        ConfigureLegend(plot);
        SetHistoryLimits();
    }

    private void ConfigureHeatmapPlot()
    {
        Plot plot = HeatmapPlot.Plot;
        ConfigurePlot(plot, "X (px)", "Y (px)");
        plot.HideGrid();

        var heatmap = plot.Add.Heatmap(AnalysisDemoData.CreateIntensityMap());
        heatmap.Position = new(0, AnalysisDemoData.ImageWidth, 0, AnalysisDemoData.ImageHeight);
        heatmap.Colormap = new ScottPlot.Colormaps.Viridis();
        heatmap.ManualRange = new ScottPlot.Range(0, 1);
        var colorBar = plot.Add.ColorBar(heatmap);
        colorBar.Axis.TickLabelStyle.ForeColor = AxisColor;
        colorBar.Axis.MajorTickStyle.Color = AxisColor;
        colorBar.Axis.MinorTickStyle.Color = AxisColor;
        plot.Axes.SquareUnits();
        SetHeatmapLimits();
    }

    private static void ConfigurePlot(Plot plot, string horizontalLabel, string verticalLabel)
    {
        plot.FigureBackground.Color = Color.FromHex("#151D29");
        plot.DataBackground.Color = Color.FromHex("#111823");
        plot.Grid.MajorLineColor = Color.FromHex("#29374A");
        plot.Axes.Color(AxisColor);
        plot.XLabel(horizontalLabel);
        plot.YLabel(verticalLabel);
    }

    private static void ConfigureLegend(Plot plot)
    {
        var legend = plot.ShowLegend(Alignment.UpperRight);
        legend.BackgroundColor = Color.FromHex("#1F2B3C");
        legend.FontColor = AxisColor;
        legend.OutlineColor = Color.FromHex("#334258");
    }

    private DataStreamer AddChannel(string label, Color color)
    {
        var channel = LivePlot.Plot.Add.DataStreamer(AnalysisDemoData.WindowSamples);
        channel.LegendText = label;
        channel.LineColor = color;
        channel.LineWidth = 2;
        channel.Period = 1d / AnalysisDemoData.SamplesPerSecond;
        channel.ManageAxisLimits = false;
        channel.ViewScrollLeft();
        return channel;
    }

    private void ShowLatestSample(double a, double b) =>
        LatestSample.Text = $"最新采样   A  {a:F2} mV     B  {b:F2} mV";

    private void SetHistoryLimits() => HistoryPlot.Plot.Axes.SetLimits(-1, 61, 35, 44.5);

    private void SetHeatmapLimits() =>
        HeatmapPlot.Plot.Axes.SetLimits(0, AnalysisDemoData.ImageWidth, 0, AnalysisDemoData.ImageHeight);

    private void ResetHistoryView(object sender, RoutedEventArgs e)
    {
        SetHistoryLimits();
        HistoryPlot.Refresh();
    }

    private void ResetHeatmapView(object sender, RoutedEventArgs e)
    {
        SetHeatmapLimits();
        HeatmapPlot.Refresh();
    }

    private void ResetLiveDemo(object sender, RoutedEventArgs e) => SeedLiveDemo();

    private void SeedLiveDemo()
    {
        _channelA.Clear();
        _channelB.Clear();
        (double ChannelA, double ChannelB) latest = default;
        for (int i = 0; i < AnalysisDemoData.WindowSamples; i++)
        {
            latest = AnalysisDemoData.GetSensorSample(i);
            _channelA.Add(latest.ChannelA);
            _channelB.Add(latest.ChannelB);
        }

        _nextSample = AnalysisDemoData.WindowSamples;
        ShowLatestSample(latest.ChannelA, latest.ChannelB);
        LivePlot.Plot.Axes.SetLimits(0, AnalysisDemoData.WindowSeconds, -8, 8);
        LivePlot.Refresh();
    }

    private void TogglePlayback(object sender, RoutedEventArgs e)
    {
        _playbackEnabled = !_playbackEnabled;
        PlaybackButton.Content = _playbackEnabled ? "暂停" : "继续";
        PlaybackStatus.Text = _playbackEnabled ? "采样中" : "已暂停";
        UpdateTimer();
    }

    private void OnLivePlotVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateTimer();

    private void UpdateTimer()
    {
        _sampleTimer.IsEnabled = _playbackEnabled && LivePlot.IsVisible;
    }
}
