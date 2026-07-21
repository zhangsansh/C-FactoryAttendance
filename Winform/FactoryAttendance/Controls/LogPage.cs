using FactoryAttendance.Helpers;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class LogPage : UserControl
{
    private readonly DataGridView _grid = new();
    private readonly ComboBox _cmbDate = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly TextBox _txtUser = new() { Width = 120, PlaceholderText = "用户名" };
    private readonly ComboBox _cmbModule = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };

    public LogPage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        BuildUi();
        Load += (_, _) =>
        {
            LoadDates();
            Reload();
        };
    }

    private void BuildUi()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "日志日期", AutoSize = true, Margin = new Padding(0, 10, 6, 0) });
        top.Controls.Add(_cmbDate);
        top.Controls.Add(new Label { Text = "用户", AutoSize = true, Margin = new Padding(10, 10, 6, 0) });
        top.Controls.Add(_txtUser);
        top.Controls.Add(new Label { Text = "模块", AutoSize = true, Margin = new Padding(10, 10, 6, 0) });
        _cmbModule.Items.AddRange(new object[] { "全部", "登录", "打卡", "打卡管理", "用户管理", "机器管理", "数据统计", "导入导出", "数据库", "人脸", "页面定制", "系统设置" });
        _cmbModule.SelectedIndex = 0;
        top.Controls.Add(_cmbModule);

        var btnQuery = new Button { Text = "查询", Width = 80, Height = 32, Margin = new Padding(10, 4, 0, 0) };
        var btnExport = new Button { Text = "导出", Width = 80, Height = 32, Margin = new Padding(8, 4, 0, 0) };
        var btnOpenFolder = new Button { Text = "打开日志目录", Width = 120, Height = 32, Margin = new Padding(8, 4, 0, 0) };
        UiHelper.StylePrimaryButton(btnQuery);
        UiHelper.StylePrimaryButton(btnExport);
        UiHelper.StyleSecondaryButton(btnOpenFolder);
        btnQuery.Click += (_, _) => Reload();
        btnExport.Click += (_, _) =>
        {
            using var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"操作日志_{DateTime.Now:yyyyMMdd}.xlsx" };
            if (sfd.ShowDialog() != DialogResult.OK) return;
            var date = _cmbDate.SelectedItem?.ToString();
            if (date == "全部") date = null;
            new ExportImportService().ExportLogsToExcel(sfd.FileName, date);
            UiHelper.Info("导出成功");
        };
        btnOpenFolder.Click += (_, _) =>
        {
            AppPaths.EnsureDirectories();
            System.Diagnostics.Process.Start("explorer.exe", AppPaths.LogDir);
            LogService.Instance.Write("系统设置", "打开日志目录", AppPaths.LogDir);
        };
        top.Controls.AddRange(new Control[] { btnQuery, btnExport, btnOpenFolder });

        var tip = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            Text = "  提示：日志按天划分（数据库 LogDate + 文件 log_yyyy-MM-dd.txt），每次操作都会记录操作用户与时间。",
            ForeColor = Color.DimGray
        };

        UiHelper.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(tip);
        Controls.Add(top);
    }

    private void LoadDates()
    {
        _cmbDate.Items.Clear();
        _cmbDate.Items.Add("全部");
        foreach (var d in LogService.Instance.GetLogDates())
            _cmbDate.Items.Add(d);
        if (_cmbDate.Items.Count == 1)
            _cmbDate.Items.Add(DateTime.Today.ToString("yyyy-MM-dd"));
        _cmbDate.SelectedIndex = Math.Min(1, _cmbDate.Items.Count - 1);
    }

    private void Reload()
    {
        var date = _cmbDate.SelectedItem?.ToString();
        if (date == "全部") date = null;
        var module = _cmbModule.SelectedItem?.ToString();
        if (module == "全部") module = null;
        var logs = LogService.Instance.Query(date, _txtUser.Text.Trim(), module);
        _grid.DataSource = logs.Select(l => new
        {
            日期 = l.LogDate,
            时间 = l.CreatedAt.ToString("HH:mm:ss"),
            用户 = l.Username,
            模块 = l.Module,
            操作 = l.Action,
            详情 = l.Detail
        }).ToList();
    }
}
