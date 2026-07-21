using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class SettingsPage : UserControl
{
    private readonly TextBox _txtCompany = new() { Width = 360 };
    private readonly NumericUpDown _numThreshold = new() { Minimum = 40, Maximum = 99, Value = 70, Width = 120 };
    private readonly CheckBox _chkFileLog = new() { Text = "启用按日文件日志（Logs/log_yyyy-MM-dd.txt）", AutoSize = true };
    private readonly DataGridView _gridShift = new();
    private readonly ShiftRepository _shiftRepo = new();

    public SettingsPage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        BuildUi();
        Load += (_, _) => LoadData();
    }

    private void BuildUi()
    {
        var title = new Label
        {
            Text = "系统设置",
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            Location = new Point(20, 16),
            AutoSize = true
        };

        Controls.Add(new Label { Text = "公司/工厂名称", Location = new Point(20, 70), AutoSize = true });
        _txtCompany.Location = new Point(160, 66);
        Controls.Add(_txtCompany);

        Controls.Add(new Label { Text = "刷脸相似度阈值(%)", Location = new Point(20, 115), AutoSize = true });
        _numThreshold.Location = new Point(180, 110);
        Controls.Add(_numThreshold);

        _chkFileLog.Location = new Point(20, 160);
        Controls.Add(_chkFileLog);

        var btnSave = new Button { Text = "保存设置", Location = new Point(20, 200), Width = 120, Height = 36 };
        UiHelper.StylePrimaryButton(btnSave);
        btnSave.Click += (_, _) => Save();
        Controls.Add(btnSave);

        Controls.Add(new Label
        {
            Text = "班次设置（白班 / 夜班）",
            Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
            Location = new Point(20, 260),
            AutoSize = true
        });

        UiHelper.StyleGrid(_gridShift);
        _gridShift.Location = new Point(20, 300);
        _gridShift.Size = new Size(700, 160);
        _gridShift.ReadOnly = false;
        Controls.Add(_gridShift);

        var btnSaveShift = new Button { Text = "保存班次", Location = new Point(20, 480), Width = 120, Height = 36 };
        UiHelper.StylePrimaryButton(btnSaveShift);
        btnSaveShift.Click += (_, _) => SaveShifts();
        Controls.Add(btnSaveShift);

        Controls.Add(title);
    }

    private void LoadData()
    {
        var cfg = DatabaseManager.Instance.Config;
        _txtCompany.Text = cfg.CompanyName;
        _numThreshold.Value = cfg.FaceMatchThreshold;
        _chkFileLog.Checked = cfg.EnableFileLog;

        var shifts = _shiftRepo.GetAll();
        _gridShift.DataSource = shifts.Select(s => new ShiftEditRow
        {
            Id = s.Id,
            名称 = s.Name,
            开始 = s.StartTime.ToString(@"hh\:mm"),
            结束 = s.EndTime.ToString(@"hh\:mm"),
            迟到分钟 = s.LateMinutes
        }).ToList();
    }

    private void Save()
    {
        var cfg = DatabaseManager.Instance.Config;
        cfg.CompanyName = _txtCompany.Text.Trim();
        cfg.FaceMatchThreshold = (int)_numThreshold.Value;
        cfg.EnableFileLog = _chkFileLog.Checked;
        cfg.Save();
        LogService.Instance.Write("系统设置", "保存系统配置", $"阈值={cfg.FaceMatchThreshold}");
        UiHelper.Info("设置已保存");
    }

    private void SaveShifts()
    {
        if (_gridShift.DataSource is not List<ShiftEditRow> rows) return;
        var all = _shiftRepo.GetAll().ToDictionary(x => x.Id);
        foreach (var row in rows)
        {
            if (!all.TryGetValue(row.Id, out var s)) continue;
            s.Name = row.名称;
            if (TimeSpan.TryParse(row.开始, out var st)) s.StartTime = st;
            if (TimeSpan.TryParse(row.结束, out var et)) s.EndTime = et;
            s.LateMinutes = row.迟到分钟;
            _shiftRepo.Update(s);
        }
        LogService.Instance.Write("系统设置", "保存班次设置", "");
        UiHelper.Info("班次已保存");
        LoadData();
    }

    private class ShiftEditRow
    {
        public int Id { get; set; }
        public string 名称 { get; set; } = "";
        public string 开始 { get; set; } = "";
        public string 结束 { get; set; } = "";
        public int 迟到分钟 { get; set; }
    }
}
