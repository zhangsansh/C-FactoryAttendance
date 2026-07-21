using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class AttendancePage : UserControl
{
    private readonly DataGridView _grid = new();
    private readonly DateTimePicker _from = new() { Value = DateTime.Today.AddDays(-7), Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _to = new() { Value = DateTime.Today, Format = DateTimePickerFormat.Short };
    private readonly ComboBox _cmbShift = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    private readonly AttendanceService _service = new();
    private List<AttendanceRecord> _data = new();

    public AttendancePage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        BuildUi();
        Load += (_, _) => Reload();
    }

    private void BuildUi()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(8), WrapContents = false };
        top.Controls.Add(new Label { Text = "从", AutoSize = true, Margin = new Padding(0, 10, 4, 0) });
        top.Controls.Add(_from);
        top.Controls.Add(new Label { Text = "到", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_to);
        _cmbShift.Items.AddRange(new object[] { "全部", "白班", "夜班" });
        _cmbShift.SelectedIndex = 0;
        top.Controls.Add(new Label { Text = "班次", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_cmbShift);

        var btnQuery = MakeBtn("查询");
        var btnAdd = MakeBtn("新增");
        var btnEdit = MakeBtn("编辑");
        var btnDel = MakeBtn("删除");
        var btnExport = MakeBtn("导出Excel");
        btnQuery.Click += (_, _) => Reload();
        btnAdd.Click += (_, _) => Edit(null);
        btnEdit.Click += (_, _) => { if (Selected() is { } r) Edit(r); };
        btnDel.Click += (_, _) => Delete();
        btnExport.Click += (_, _) => Export();
        top.Controls.AddRange(new Control[] { btnQuery, btnAdd, btnEdit, btnDel, btnExport });

        // 权限：普通员工只能看自己
        if (!AppSession.HasPermission(Permissions.AttendanceManage))
        {
            btnAdd.Visible = btnEdit.Visible = btnDel.Visible = false;
        }

        UiHelper.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(top);
    }

    private static Button MakeBtn(string text)
    {
        var b = new Button { Text = text, Width = 90, Height = 32, Margin = new Padding(8, 4, 0, 0) };
        UiHelper.StylePrimaryButton(b);
        return b;
    }

    private void Reload()
    {
        ShiftType? shift = _cmbShift.SelectedIndex switch
        {
            1 => ShiftType.Day,
            2 => ShiftType.Night,
            _ => null
        };
        int? userId = null;
        if (!AppSession.HasPermission(Permissions.AttendanceManage) && AppSession.CurrentUser != null)
            userId = AppSession.CurrentUser.Id;

        _data = _service.Query(_from.Value.Date, _to.Value.Date.AddDays(1).AddTicks(-1), userId, shift);
        _grid.DataSource = _data.Select(r => new
        {
            r.Id,
            用户名 = r.Username,
            姓名 = r.RealName,
            班次 = r.ShiftName,
            类型 = r.PunchTypeName,
            时间 = r.PunchTime.ToString("yyyy-MM-dd HH:mm:ss"),
            备注 = r.Remark
        }).ToList();
        LogService.Instance.Write("打卡管理", "查询打卡记录", $"条数={_data.Count}");
    }

    private AttendanceRecord? Selected()
    {
        if (_grid.CurrentRow == null) return null;
        var id = Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);
        return _data.FirstOrDefault(x => x.Id == id);
    }

    private void Edit(AttendanceRecord? existing)
    {
        var users = new UserRepository().GetAll(true);
        using var dlg = new Form
        {
            Text = existing == null ? "新增打卡" : "编辑打卡",
            ClientSize = new Size(400, 300),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };
        var cmbUser = new ComboBox { Location = new Point(100, 30), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var u in users) cmbUser.Items.Add(u);
        cmbUser.DisplayMember = "RealName";
        var cmbShift = new ComboBox { Location = new Point(100, 80), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbShift.Items.AddRange(new object[] { "白班", "夜班" });
        var cmbType = new ComboBox { Location = new Point(100, 130), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbType.Items.AddRange(new object[] { "上班打卡", "下班打卡" });
        var dt = new DateTimePicker { Location = new Point(100, 180), Width = 240, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm:ss", ShowUpDown = true };
        var txtRemark = new TextBox { Location = new Point(100, 230), Width = 240 };

        dlg.Controls.Add(new Label { Text = "员工", Location = new Point(30, 34), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "班次", Location = new Point(30, 84), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "类型", Location = new Point(30, 134), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "时间", Location = new Point(30, 184), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "备注", Location = new Point(30, 234), AutoSize = true });
        dlg.Controls.AddRange(new Control[] { cmbUser, cmbShift, cmbType, dt, txtRemark });

        if (existing != null)
        {
            cmbUser.SelectedItem = users.FirstOrDefault(u => u.Id == existing.UserId) ?? users.FirstOrDefault();
            cmbShift.SelectedIndex = existing.Shift == ShiftType.Day ? 0 : 1;
            cmbType.SelectedIndex = existing.PunchType == PunchType.ClockIn ? 0 : 1;
            dt.Value = existing.PunchTime;
            txtRemark.Text = existing.Remark;
        }
        else
        {
            if (cmbUser.Items.Count > 0) cmbUser.SelectedIndex = 0;
            cmbShift.SelectedIndex = 0;
            cmbType.SelectedIndex = 0;
            dt.Value = DateTime.Now;
        }

        var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(200, 260), Width = 70 };
        dlg.Controls.Add(btnOk);
        dlg.AcceptButton = btnOk;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (cmbUser.SelectedItem is not User user) return;

        var record = existing ?? new AttendanceRecord();
        record.UserId = user.Id;
        record.Shift = cmbShift.SelectedIndex == 0 ? ShiftType.Day : ShiftType.Night;
        record.PunchType = cmbType.SelectedIndex == 0 ? PunchType.ClockIn : PunchType.ClockOut;
        record.PunchTime = dt.Value;
        record.Remark = txtRemark.Text.Trim();
        if (existing == null) _service.Add(record); else _service.Update(record);
        Reload();
    }

    private void Delete()
    {
        var r = Selected();
        if (r == null) return;
        if (UiHelper.Confirm("确认删除该打卡记录？") != DialogResult.Yes) return;
        _service.Delete(r.Id);
        Reload();
    }

    private void Export()
    {
        using var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"打卡记录_{DateTime.Now:yyyyMMddHHmmss}.xlsx" };
        if (sfd.ShowDialog() != DialogResult.OK) return;
        new ExportImportService().ExportAttendanceToExcel(sfd.FileName, _from.Value.Date, _to.Value.Date.AddDays(1).AddTicks(-1));
        UiHelper.Info("导出成功");
    }
}
