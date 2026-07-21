using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

/// <summary>
/// 工厂机器管理：列表/增删改、状态变更、保养登记、故障上报与处理。
/// 按钮按当前用户权限显示。
/// </summary>
public class MachineManagePage : UserControl
{
    private readonly MachineService _service = new();
    private readonly DataGridView _grid = new();
    private readonly DataGridView _gridMaint = new();
    private readonly DataGridView _gridFault = new();
    private readonly TextBox _txtKeyword = new() { Width = 140, PlaceholderText = "编号/名称/位置" };
    private readonly ComboBox _cmbWorkshop = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly ComboBox _cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    private readonly Label _lblSummary = new() { AutoSize = true, Font = new Font("Microsoft YaHei UI", 9F) };
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private List<Machine> _machines = new();
    private List<MachineFault> _faults = new();

    public MachineManagePage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);
        BuildUi();
        Load += (_, _) =>
        {
            LoadFilters();
            ReloadMachines();
            ReloadMaintenances();
            ReloadFaults();
        };
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = Color.White, Padding = new Padding(12) };
        header.Controls.Add(new Label
        {
            Text = "工厂机器管理",
            Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
            Location = new Point(12, 8),
            AutoSize = true
        });
        _lblSummary.Location = new Point(12, 42);
        _lblSummary.ForeColor = Color.FromArgb(66, 66, 66);
        header.Controls.Add(_lblSummary);

        var roleTip = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(25, 118, 210),
            Location = new Point(12, 64),
            Text = AppSession.CurrentUser == null
                ? ""
                : Permissions.DescribeRole(AppSession.CurrentUser.Role)
        };
        header.Controls.Add(roleTip);

        var machineTab = new TabPage("设备台账");
        var maintTab = new TabPage("保养记录");
        var faultTab = new TabPage("故障工单");
        machineTab.Controls.Add(BuildMachinePanel());
        maintTab.Controls.Add(BuildMaintPanel());
        faultTab.Controls.Add(BuildFaultPanel());
        _tabs.TabPages.AddRange(new[] { machineTab, maintTab, faultTab });

        Controls.Add(_tabs);
        Controls.Add(header);
    }

    private Control BuildMachinePanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false };

        top.Controls.Add(new Label { Text = "关键词", AutoSize = true, Margin = new Padding(0, 10, 4, 0) });
        top.Controls.Add(_txtKeyword);
        top.Controls.Add(new Label { Text = "车间", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_cmbWorkshop);
        top.Controls.Add(new Label { Text = "状态", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_cmbStatus);

        var btnQuery = MakeBtn("查询", 80);
        var btnAdd = MakeBtn("新增", 80);
        var btnEdit = MakeBtn("编辑", 80);
        var btnDel = MakeBtn("删除", 80);
        var btnStatus = MakeBtn("改状态", 90);
        var btnMaint = MakeBtn("登记保养", 100);
        var btnFault = MakeBtn("上报故障", 100);
        var btnExport = MakeBtn("导出", 80);

        btnQuery.Click += (_, _) => ReloadMachines();
        btnAdd.Click += (_, _) => EditMachine(null);
        btnEdit.Click += (_, _) => { if (SelectedMachine() is { } m) EditMachine(m); };
        btnDel.Click += (_, _) => DeleteMachine();
        btnStatus.Click += (_, _) => ChangeStatus();
        btnMaint.Click += (_, _) => AddMaintenance();
        btnFault.Click += (_, _) => ReportFault();
        btnExport.Click += (_, _) => ExportMachines();

        btnAdd.Visible = AppSession.HasPermission(Permissions.MachineCreate);
        btnEdit.Visible = AppSession.HasPermission(Permissions.MachineEdit);
        btnDel.Visible = AppSession.HasPermission(Permissions.MachineDelete);
        btnStatus.Visible = AppSession.HasPermission(Permissions.MachineStatus);
        btnMaint.Visible = AppSession.HasPermission(Permissions.MachineMaintenance);
        btnFault.Visible = AppSession.HasPermission(Permissions.MachineFaultReport);
        btnExport.Visible = AppSession.HasPermission(Permissions.ImportExport) || AppSession.HasPermission(Permissions.MachineCreate);

        top.Controls.AddRange(new Control[] { btnQuery, btnAdd, btnEdit, btnDel, btnStatus, btnMaint, btnFault, btnExport });

        UiHelper.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.CellDoubleClick += (_, _) =>
        {
            if (AppSession.HasPermission(Permissions.MachineEdit) && SelectedMachine() is { } m)
                EditMachine(m);
        };

        panel.Controls.Add(_grid);
        panel.Controls.Add(top);
        return panel;
    }

    private Control BuildMaintPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
        var btnRefresh = MakeBtn("刷新", 80);
        btnRefresh.Click += (_, _) => ReloadMaintenances();
        top.Controls.Add(btnRefresh);
        UiHelper.StyleGrid(_gridMaint);
        _gridMaint.Dock = DockStyle.Fill;
        panel.Controls.Add(_gridMaint);
        panel.Controls.Add(top);
        return panel;
    }

    private Control BuildFaultPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
        var cmbFaultStatus = new ComboBox
        {
            Name = "cmbFaultStatus",
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 120
        };
        cmbFaultStatus.Items.AddRange(new object[] { "全部", "待处理", "处理中", "已完成" });
        cmbFaultStatus.SelectedIndex = 0;
        var btnRefresh = MakeBtn("查询", 80);
        var btnHandle = MakeBtn("处理工单", 100);
        btnHandle.Visible = AppSession.HasPermission(Permissions.MachineFaultHandle);
        btnRefresh.Click += (_, _) => ReloadFaults(cmbFaultStatus.SelectedItem?.ToString());
        btnHandle.Click += (_, _) => HandleFault();
        top.Controls.Add(new Label { Text = "工单状态", AutoSize = true, Margin = new Padding(0, 10, 6, 0) });
        top.Controls.Add(cmbFaultStatus);
        top.Controls.Add(btnRefresh);
        top.Controls.Add(btnHandle);
        UiHelper.StyleGrid(_gridFault);
        _gridFault.Dock = DockStyle.Fill;
        panel.Controls.Add(_gridFault);
        panel.Controls.Add(top);
        return panel;
    }

    private static Button MakeBtn(string text, int width)
    {
        var b = new Button { Text = text, Width = width, Height = 32, Margin = new Padding(8, 4, 0, 0) };
        UiHelper.StylePrimaryButton(b);
        return b;
    }

    private void LoadFilters()
    {
        _cmbWorkshop.Items.Clear();
        _cmbWorkshop.Items.Add("全部");
        foreach (var w in _service.GetWorkshops())
            _cmbWorkshop.Items.Add(w);
        _cmbWorkshop.SelectedIndex = 0;

        _cmbStatus.Items.Clear();
        _cmbStatus.Items.AddRange(new object[] { "全部", "运行中", "空闲", "保养中", "故障", "停用" });
        _cmbStatus.SelectedIndex = 0;
    }

    private void ReloadMachines()
    {
        MachineStatus? status = _cmbStatus.SelectedIndex switch
        {
            1 => MachineStatus.Running,
            2 => MachineStatus.Idle,
            3 => MachineStatus.Maintenance,
            4 => MachineStatus.Fault,
            5 => MachineStatus.Offline,
            _ => null
        };
        var workshop = _cmbWorkshop.SelectedItem?.ToString();
        _machines = _service.Query(_txtKeyword.Text, workshop, status);
        _grid.DataSource = _machines.Select(m => new
        {
            m.Id,
            编号 = m.Code,
            名称 = m.Name,
            车间 = m.Workshop,
            类型 = m.MachineType,
            位置 = m.Location,
            状态 = m.StatusName,
            厂商 = m.Manufacturer,
            最近保养 = m.LastMaintenanceAt?.ToString("yyyy-MM-dd") ?? "-",
            备注 = m.Remark
        }).ToList();

        var counts = _service.GetStatusCounts();
        _lblSummary.Text = "设备概览：" + string.Join("  |  ",
            counts.Select(kv => $"{kv.Key} {kv.Value} 台")) + $"  |  当前列表 {_machines.Count} 台";
        LogService.Instance.Write("机器管理", "查询设备台账", $"条数={_machines.Count}");
    }

    private void ReloadMaintenances()
    {
        var list = _service.GetMaintenances();
        _gridMaint.DataSource = list.Select(x => new
        {
            x.Id,
            机器编号 = x.MachineCode,
            机器名称 = x.MachineName,
            保养人 = x.Maintainer,
            内容 = x.Content,
            时间 = x.MaintainedAt.ToString("yyyy-MM-dd HH:mm"),
            费用 = x.Cost,
            备注 = x.Remark
        }).ToList();
    }

    private void ReloadFaults(string? status = null)
    {
        _faults = _service.GetFaults(status);
        _gridFault.DataSource = _faults.Select(f => new
        {
            f.Id,
            机器编号 = f.MachineCode,
            机器名称 = f.MachineName,
            上报人 = f.ReporterName,
            描述 = f.Description,
            严重度 = f.Severity,
            状态 = f.Status,
            处理人 = f.Handler,
            处理结果 = f.HandleResult,
            上报时间 = f.ReportedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
    }

    private Machine? SelectedMachine()
    {
        if (_grid.CurrentRow == null) return null;
        var id = Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);
        return _machines.FirstOrDefault(x => x.Id == id) ?? _service.GetById(id);
    }

    private void EditMachine(Machine? existing)
    {
        if (existing == null && !AppSession.HasPermission(Permissions.MachineCreate)) return;
        if (existing != null && !AppSession.HasPermission(Permissions.MachineEdit)) return;

        using var dlg = new Form
        {
            Text = existing == null ? "新增机器" : "编辑机器",
            ClientSize = new Size(460, 480),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };

        string[] labels = ["编号", "名称", "车间", "类型", "位置", "厂商", "备注"];
        var boxes = new TextBox[7];
        for (int i = 0; i < 7; i++)
        {
            dlg.Controls.Add(new Label { Text = labels[i], Location = new Point(30, 20 + i * 42), AutoSize = true });
            boxes[i] = new TextBox { Location = new Point(100, 16 + i * 42), Width = 320 };
            dlg.Controls.Add(boxes[i]);
        }

        dlg.Controls.Add(new Label { Text = "状态", Location = new Point(30, 320), AutoSize = true });
        var cmbStatus = new ComboBox
        {
            Location = new Point(100, 316),
            Width = 320,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbStatus.Items.AddRange(new object[] { "运行中", "空闲", "保养中", "故障", "停用" });
        dlg.Controls.Add(cmbStatus);

        dlg.Controls.Add(new Label { Text = "购置日期", Location = new Point(30, 365), AutoSize = true });
        var dtPurchase = new DateTimePicker
        {
            Location = new Point(100, 360),
            Width = 320,
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Checked = false
        };
        dlg.Controls.Add(dtPurchase);

        if (existing != null)
        {
            boxes[0].Text = existing.Code;
            boxes[1].Text = existing.Name;
            boxes[2].Text = existing.Workshop;
            boxes[3].Text = existing.MachineType;
            boxes[4].Text = existing.Location;
            boxes[5].Text = existing.Manufacturer;
            boxes[6].Text = existing.Remark;
            cmbStatus.SelectedIndex = (int)existing.Status - 1;
            if (existing.PurchaseDate.HasValue)
            {
                dtPurchase.Checked = true;
                dtPurchase.Value = existing.PurchaseDate.Value;
            }
            // 非超级管理员改状态需 MachineStatus；编辑时主管可改基础信息
            if (!AppSession.HasPermission(Permissions.MachineStatus))
                cmbStatus.Enabled = false;
        }
        else
        {
            cmbStatus.SelectedIndex = 1; // 空闲
        }

        var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(250, 420), Width = 80 };
        var btnCancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(340, 420), Width = 80 };
        dlg.Controls.AddRange(new Control[] { btnOk, btnCancel });
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var machine = existing ?? new Machine();
        machine.Code = boxes[0].Text.Trim();
        machine.Name = boxes[1].Text.Trim();
        machine.Workshop = boxes[2].Text.Trim();
        machine.MachineType = boxes[3].Text.Trim();
        machine.Location = boxes[4].Text.Trim();
        machine.Manufacturer = boxes[5].Text.Trim();
        machine.Remark = boxes[6].Text.Trim();
        machine.Status = (MachineStatus)(cmbStatus.SelectedIndex + 1);
        machine.PurchaseDate = dtPurchase.Checked ? dtPurchase.Value.Date : null;

        var result = existing == null ? _service.Create(machine) : _service.Update(machine);
        if (result.ok)
        {
            UiHelper.Info(result.message);
            LoadFilters();
            ReloadMachines();
        }
        else UiHelper.Warn(result.message);
    }

    private void DeleteMachine()
    {
        var m = SelectedMachine();
        if (m == null) return;
        if (UiHelper.Confirm($"确认删除机器 {m.Code} {m.Name}？") != DialogResult.Yes) return;
        var (ok, msg) = _service.Delete(m.Id);
        if (ok) { UiHelper.Info(msg); ReloadMachines(); }
        else UiHelper.Warn(msg);
    }

    private void ChangeStatus()
    {
        var m = SelectedMachine();
        if (m == null) return;
        using var dlg = new Form
        {
            Text = $"变更状态 - {m.Code}",
            ClientSize = new Size(320, 140),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };
        var cmb = new ComboBox
        {
            Location = new Point(40, 30),
            Width = 240,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmb.Items.AddRange(new object[] { "运行中", "空闲", "保养中", "故障", "停用" });
        cmb.SelectedIndex = (int)m.Status - 1;
        var btnOk = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(120, 80), Width = 80 };
        dlg.Controls.AddRange(new Control[] { cmb, btnOk });
        dlg.AcceptButton = btnOk;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var (ok, msg) = _service.ChangeStatus(m.Id, (MachineStatus)(cmb.SelectedIndex + 1));
        if (ok) { UiHelper.Info(msg); ReloadMachines(); }
        else UiHelper.Warn(msg);
    }

    private void AddMaintenance()
    {
        var m = SelectedMachine();
        if (m == null)
        {
            UiHelper.Warn("请先选择一台机器");
            return;
        }
        using var dlg = new Form
        {
            Text = $"登记保养 - {m.Code}",
            ClientSize = new Size(420, 300),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };
        var txtPerson = new TextBox { Location = new Point(100, 30), Width = 280, Text = AppSession.CurrentUser?.RealName ?? "" };
        var txtContent = new TextBox { Location = new Point(100, 80), Width = 280, Height = 80, Multiline = true };
        var numCost = new NumericUpDown { Location = new Point(100, 180), Width = 280, Maximum = 999999, DecimalPlaces = 2 };
        var txtRemark = new TextBox { Location = new Point(100, 230), Width = 280 };
        dlg.Controls.Add(new Label { Text = "保养人", Location = new Point(30, 34), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "内容", Location = new Point(30, 84), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "费用", Location = new Point(30, 184), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "备注", Location = new Point(30, 234), AutoSize = true });
        dlg.Controls.AddRange(new Control[] { txtPerson, txtContent, numCost, txtRemark });
        var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(300, 260), Width = 80 };
        dlg.Controls.Add(btnOk);
        dlg.AcceptButton = btnOk;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (string.IsNullOrWhiteSpace(txtContent.Text))
        {
            UiHelper.Warn("请填写保养内容");
            return;
        }
        var (ok, msg) = _service.AddMaintenance(new MachineMaintenance
        {
            MachineId = m.Id,
            Maintainer = txtPerson.Text.Trim(),
            Content = txtContent.Text.Trim(),
            Cost = numCost.Value,
            Remark = txtRemark.Text.Trim(),
            MaintainedAt = DateTime.Now
        });
        if (ok)
        {
            UiHelper.Info(msg);
            ReloadMachines();
            ReloadMaintenances();
            _tabs.SelectedIndex = 1;
        }
        else UiHelper.Warn(msg);
    }

    private void ReportFault()
    {
        var m = SelectedMachine();
        if (m == null)
        {
            UiHelper.Warn("请先选择一台机器");
            return;
        }
        using var dlg = new Form
        {
            Text = $"上报故障 - {m.Code}",
            ClientSize = new Size(420, 240),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };
        var txtDesc = new TextBox { Location = new Point(100, 30), Width = 280, Height = 100, Multiline = true };
        var cmbSev = new ComboBox
        {
            Location = new Point(100, 150),
            Width = 280,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbSev.Items.AddRange(new object[] { "一般", "紧急", "严重" });
        cmbSev.SelectedIndex = 0;
        dlg.Controls.Add(new Label { Text = "故障描述", Location = new Point(30, 34), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "严重度", Location = new Point(30, 154), AutoSize = true });
        dlg.Controls.AddRange(new Control[] { txtDesc, cmbSev });
        var btnOk = new Button { Text = "提交", DialogResult = DialogResult.OK, Location = new Point(300, 190), Width = 80 };
        dlg.Controls.Add(btnOk);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (string.IsNullOrWhiteSpace(txtDesc.Text))
        {
            UiHelper.Warn("请填写故障描述");
            return;
        }
        var (ok, msg) = _service.ReportFault(new MachineFault
        {
            MachineId = m.Id,
            Description = txtDesc.Text.Trim(),
            Severity = cmbSev.SelectedItem!.ToString()!
        });
        if (ok)
        {
            UiHelper.Info(msg);
            ReloadMachines();
            ReloadFaults();
            _tabs.SelectedIndex = 2;
        }
        else UiHelper.Warn(msg);
    }

    private void HandleFault()
    {
        if (_gridFault.CurrentRow == null) return;
        var id = Convert.ToInt32(_gridFault.CurrentRow.Cells["Id"].Value);
        var fault = _faults.FirstOrDefault(f => f.Id == id);
        if (fault == null) return;

        using var dlg = new Form
        {
            Text = $"处理工单 #{fault.Id} - {fault.MachineCode}",
            ClientSize = new Size(440, 280),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };
        var cmbStatus = new ComboBox
        {
            Location = new Point(110, 30),
            Width = 280,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbStatus.Items.AddRange(new object[] { "待处理", "处理中", "已完成" });
        cmbStatus.SelectedItem = fault.Status;
        var txtHandler = new TextBox
        {
            Location = new Point(110, 80),
            Width = 280,
            Text = string.IsNullOrWhiteSpace(fault.Handler) ? AppSession.CurrentUser?.RealName ?? "" : fault.Handler
        };
        var txtResult = new TextBox
        {
            Location = new Point(110, 130),
            Width = 280,
            Height = 80,
            Multiline = true,
            Text = fault.HandleResult
        };
        dlg.Controls.Add(new Label { Text = "状态", Location = new Point(30, 34), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "处理人", Location = new Point(30, 84), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "处理结果", Location = new Point(30, 134), AutoSize = true });
        dlg.Controls.AddRange(new Control[] { cmbStatus, txtHandler, txtResult });
        var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(310, 230), Width = 80 };
        dlg.Controls.Add(btnOk);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        fault.Status = cmbStatus.SelectedItem!.ToString()!;
        fault.Handler = txtHandler.Text.Trim();
        fault.HandleResult = txtResult.Text.Trim();
        var (ok, msg) = _service.HandleFault(fault);
        if (ok)
        {
            UiHelper.Info(msg);
            ReloadFaults();
            ReloadMachines();
        }
        else UiHelper.Warn(msg);
    }

    private void ExportMachines()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "Excel|*.xlsx",
            FileName = $"机器台账_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;
        try
        {
            new ExportImportService().ExportMachinesToExcel(sfd.FileName, _machines);
            UiHelper.Info("导出成功");
        }
        catch (Exception ex)
        {
            UiHelper.Error(ex.Message);
        }
    }
}
