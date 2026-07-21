using FactoryAttendance.Helpers;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class StatisticsPage : UserControl
{
    private readonly DateTimePicker _from = new() { Value = DateTime.Today.AddDays(-14), Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _to = new() { Value = DateTime.Today, Format = DateTimePickerFormat.Short };
    private readonly ScottPlot.WinForms.FormsPlot _plotDaily = new();
    private readonly ScottPlot.WinForms.FormsPlot _plotShift = new();
    private readonly ScottPlot.WinForms.FormsPlot _plotDept = new();
    private readonly StatisticsService _stats = new();

    public StatisticsPage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        BuildUi();
        Load += (_, _) => RefreshCharts();
    }

    private void BuildUi()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "统计区间", AutoSize = true, Margin = new Padding(0, 10, 8, 0) });
        top.Controls.Add(_from);
        top.Controls.Add(new Label { Text = "~", AutoSize = true, Margin = new Padding(4, 10, 4, 0) });
        top.Controls.Add(_to);
        var btn = new Button { Text = "刷新图表", Width = 100, Height = 32, Margin = new Padding(12, 4, 0, 0) };
        UiHelper.StylePrimaryButton(btn);
        btn.Click += (_, _) => RefreshCharts();
        top.Controls.Add(btn);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(8)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        _plotDaily.Dock = DockStyle.Fill;
        _plotShift.Dock = DockStyle.Fill;
        _plotDept.Dock = DockStyle.Fill;

        layout.Controls.Add(_plotDaily, 0, 0);
        layout.SetRowSpan(_plotDaily, 1);
        layout.Controls.Add(_plotShift, 1, 0);
        layout.Controls.Add(_plotDept, 0, 1);
        layout.SetColumnSpan(_plotDept, 2);

        Controls.Add(layout);
        Controls.Add(top);
    }

    private void RefreshCharts()
    {
        var from = _from.Value.Date;
        var to = _to.Value.Date;
        var daily = _stats.GetDailyCounts(from, to);
        var shift = _stats.GetShiftDistribution(from, to);
        var dept = _stats.GetDepartmentAttendance(from, to);

        _plotDaily.Plot.Clear();
        if (daily.Count > 0)
        {
            var bars = _plotDaily.Plot.Add.Bars(
                Enumerable.Range(0, daily.Count).Select(i => (double)i).ToArray(),
                daily.Select(d => d.Value).ToArray());
            _plotDaily.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
                Enumerable.Range(0, daily.Count).Select(i => (double)i).ToArray(),
                daily.Select(d => d.Label).ToArray());
            bars.Color = ScottPlot.Color.FromHex("#1976D2");
        }
        _plotDaily.Plot.Title("每日打卡次数");
        _plotDaily.Plot.Axes.AutoScale();
        _plotDaily.Refresh();

        _plotShift.Plot.Clear();
        if (shift.Count > 0)
        {
            var slices = shift.Select(s => new ScottPlot.PieSlice
            {
                Value = s.Value,
                Label = $"{s.Label} ({s.Value})",
                FillColor = s.Label.Contains("夜") ? ScottPlot.Color.FromHex("#5E35B1") : ScottPlot.Color.FromHex("#FB8C00")
            }).ToList();
            var pie = _plotShift.Plot.Add.Pie(slices);
            pie.DonutFraction = 0.45;
        }
        _plotShift.Plot.Title("白班/夜班分布");
        _plotShift.Plot.Axes.AutoScale();
        _plotShift.Refresh();

        _plotDept.Plot.Clear();
        if (dept.Count > 0)
        {
            var bars = _plotDept.Plot.Add.Bars(
                Enumerable.Range(0, dept.Count).Select(i => (double)i).ToArray(),
                dept.Select(d => d.Value).ToArray());
            _plotDept.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
                Enumerable.Range(0, dept.Count).Select(i => (double)i).ToArray(),
                dept.Select(d => d.Label).ToArray());
            bars.Color = ScottPlot.Color.FromHex("#388E3C");
        }
        _plotDept.Plot.Title("部门打卡统计");
        _plotDept.Plot.Axes.AutoScale();
        _plotDept.Refresh();

        LogService.Instance.Write("数据统计", "刷新统计图表", $"{from:yyyy-MM-dd} ~ {to:yyyy-MM-dd}");
    }
}
