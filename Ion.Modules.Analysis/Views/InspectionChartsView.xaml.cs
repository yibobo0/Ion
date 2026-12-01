using System.Windows.Controls;
using Ion.Modules.Analysis.Simulation;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace Ion.Modules.Analysis.Views;

public partial class InspectionChartsView : UserControl
{
    private static readonly SKColor TextColor = SKColor.Parse("#BCC9D8");
    private static readonly SKColor TooltipColor = SKColor.Parse("#263347");

    public InspectionChartsView()
    {
        InitializeComponent();

        VolumeChart.XAxes =
        [
            new Axis
            {
                Labels = [.. InspectionDemoData.Stations],
                MinStep = 1,
                LabelsPaint = new SolidColorPaint(TextColor),
            }
        ];
        VolumeChart.YAxes =
        [
            new Axis
            {
                MinLimit = 0,
                MinStep = 1,
                LabelsPaint = new SolidColorPaint(TextColor),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#29374A")),
            }
        ];
        VolumeChart.LegendTextPaint = new SolidColorPaint(TextColor);
        VolumeChart.TooltipTextPaint = new SolidColorPaint(TextColor);
        VolumeChart.TooltipBackgroundPaint = new SolidColorPaint(TooltipColor);
        DefectChart.LegendTextPaint = new SolidColorPaint(TextColor);
        DefectChart.TooltipTextPaint = new SolidColorPaint(TextColor);
        DefectChart.TooltipBackgroundPaint = new SolidColorPaint(TooltipColor);

        ShiftPicker.SelectionChanged += (_, _) => ShowShift();
        ShowShift();
    }

    private void ShowShift()
    {
        var counts = ShiftPicker.SelectedIndex == 1 ? InspectionDemoData.NightShift : InspectionDemoData.DayShift;
        int passed = counts.Sum(count => count.Passed);
        int surface = counts.Sum(count => count.Surface);
        int size = counts.Sum(count => count.Size);
        int position = counts.Sum(count => count.Position);
        int defects = surface + size + position;
        int total = passed + defects;

        VolumeSummary.Text = $"共检测 {total:N0} 件  ·  合格率 {(double)passed / total:P1}";
        DefectSummary.Text = $"共 {defects:N0} 件异常  ·  表面 / 尺寸 / 定位";

        VolumeChart.Series =
        [
            new StackedColumnSeries<int>
            {
                Name = "Passed",
                Values = counts.Select(count => count.Passed).ToArray(),
                Fill = new SolidColorPaint(SKColor.Parse("#54BCD8")),
                MaxBarWidth = 62,
            },
            new StackedColumnSeries<int>
            {
                Name = "Defects",
                Values = counts.Select(count => count.Defects).ToArray(),
                Fill = new SolidColorPaint(SKColor.Parse("#F5AC72")),
                MaxBarWidth = 62,
            }
        ];
        DefectChart.Series =
        [
            CreateSlice("Surface", surface, "#F5AC72"),
            CreateSlice("Size", size, "#A298F6"),
            CreateSlice("Position", position, "#58CABA"),
        ];
    }

    private static PieSeries<int> CreateSlice(string name, int count, string color) => new()
    {
        Name = name,
        Values = [count],
        InnerRadius = 52,
        Fill = new SolidColorPaint(SKColor.Parse(color)),
    };
}
