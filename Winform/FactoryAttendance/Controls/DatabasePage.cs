using System.Data;
using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class DatabasePage : UserControl
{
    private readonly TextBox _txtPath = new() { Width = 480 };
    private readonly TextBox _txtSql = new() { Multiline = true, ScrollBars = ScrollBars.Both, Height = 120, Dock = DockStyle.Top };
    private readonly DataGridView _grid = new();
    private DataTable? _currentTable;
    private readonly ExportImportService _io = new();

    public DatabasePage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        BuildUi();
        Load += (_, _) =>
        {
            _txtPath.Text = DatabaseManager.Instance.Config.DatabasePath;
        };
    }

    private void BuildUi()
    {
        var connPanel = new Panel { Dock = DockStyle.Top, Height = 90, Padding = new Padding(12) };
        connPanel.Controls.Add(new Label { Text = "SQLite 数据库路径", AutoSize = true, Location = new Point(12, 12) });
        _txtPath.Location = new Point(12, 40);
        connPanel.Controls.Add(_txtPath);
        var btnBrowse = MakeBtn("浏览", 110, 40);
        var btnConnect = MakeBtn("连接/应用", 220, 40);
        var btnTest = MakeBtn("测试连接", 330, 40);
        btnBrowse.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "SQLite|*.db;*.sqlite;*.sqlite3|所有文件|*.*" };
            if (ofd.ShowDialog() == DialogResult.OK) _txtPath.Text = ofd.FileName;
        };
        btnConnect.Click += (_, _) =>
        {
            try
            {
                DatabaseManager.Instance.SetDatabasePath(_txtPath.Text.Trim());
                LogService.Instance.Write("数据库", "切换数据库路径", _txtPath.Text);
                UiHelper.Info("数据库路径已更新并完成初始化");
            }
            catch (Exception ex) { UiHelper.Error(ex.Message); }
        };
        btnTest.Click += (_, _) =>
        {
            try
            {
                using var conn = DatabaseManager.Instance.CreateConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table'";
                using var reader = cmd.ExecuteReader();
                var tables = new List<string>();
                while (reader.Read()) tables.Add(reader.GetString(0));
                LogService.Instance.Write("数据库", "测试连接成功", string.Join(",", tables));
                UiHelper.Info("连接成功，表：" + string.Join(", ", tables));
            }
            catch (Exception ex) { UiHelper.Error("连接失败: " + ex.Message); }
        };
        connPanel.Controls.AddRange(new Control[] { btnBrowse, btnConnect, btnTest });

        var sqlPanel = new Panel { Dock = DockStyle.Top, Height = 180, Padding = new Padding(12) };
        sqlPanel.Controls.Add(new Label { Text = "SQL（查询/增删改）", Dock = DockStyle.Top, Height = 24 });
        _txtSql.Text = "SELECT * FROM Users LIMIT 100;";
        sqlPanel.Controls.Add(_txtSql);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40 };
        var btnQuery = MakeFlowBtn("执行查询");
        var btnExec = MakeFlowBtn("执行非查询");
        var btnUsers = MakeFlowBtn("用户表");
        var btnAtt = MakeFlowBtn("打卡表");
        var btnLogs = MakeFlowBtn("日志表");
        var btnExport = MakeFlowBtn("导出表格");
        var btnImport = MakeFlowBtn("导入表格预览");
        btnQuery.Click += (_, _) => RunQuery();
        btnExec.Click += (_, _) => RunNonQuery();
        btnUsers.Click += (_, _) => { _txtSql.Text = "SELECT * FROM Users;"; RunQuery(); };
        btnAtt.Click += (_, _) => { _txtSql.Text = "SELECT * FROM AttendanceRecords ORDER BY Id DESC LIMIT 200;"; RunQuery(); };
        btnLogs.Click += (_, _) => { _txtSql.Text = "SELECT * FROM OperationLogs ORDER BY Id DESC LIMIT 200;"; RunQuery(); };
        btnExport.Click += (_, _) => ExportGrid();
        btnImport.Click += (_, _) => ImportPreview();
        bar.Controls.AddRange(new Control[] { btnQuery, btnExec, btnUsers, btnAtt, btnLogs, btnExport, btnImport });
        sqlPanel.Controls.Add(bar);

        UiHelper.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = false;

        Controls.Add(_grid);
        Controls.Add(sqlPanel);
        Controls.Add(connPanel);
    }

    private Button MakeBtn(string text, int x, int y)
    {
        var b = new Button { Text = text, Width = 100, Height = 32, Location = new Point(x, y) };
        UiHelper.StylePrimaryButton(b);
        return b;
    }

    private static Button MakeFlowBtn(string text)
    {
        var b = new Button { Text = text, Width = 110, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        UiHelper.StylePrimaryButton(b);
        return b;
    }

    private void RunQuery()
    {
        try
        {
            _currentTable = _io.QueryTable(_txtSql.Text);
            _grid.DataSource = _currentTable;
            UiHelper.Info($"查询完成，共 {_currentTable.Rows.Count} 行");
        }
        catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void RunNonQuery()
    {
        if (UiHelper.Confirm("确认执行非查询 SQL？此操作可能修改数据。") != DialogResult.Yes) return;
        try
        {
            var n = _io.ExecuteNonQuery(_txtSql.Text);
            UiHelper.Info($"执行成功，影响 {n} 行");
        }
        catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void ExportGrid()
    {
        if (_currentTable == null || _currentTable.Rows.Count == 0)
        {
            UiHelper.Warn("没有可导出的数据，请先查询");
            return;
        }
        using var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"数据表_{DateTime.Now:yyyyMMddHHmmss}.xlsx" };
        if (sfd.ShowDialog() != DialogResult.OK) return;
        _io.ExportDataTable(_currentTable, sfd.FileName);
        UiHelper.Info("导出成功");
    }

    private void ImportPreview()
    {
        using var ofd = new OpenFileDialog { Filter = "Excel|*.xlsx" };
        if (ofd.ShowDialog() != DialogResult.OK) return;
        try
        {
            _currentTable = _io.ImportDataTable(ofd.FileName);
            _grid.DataSource = _currentTable;
            UiHelper.Info($"已导入预览 {_currentTable.Rows.Count} 行（仅预览，未写入数据库）");
        }
        catch (Exception ex) { UiHelper.Error(ex.Message); }
    }
}
