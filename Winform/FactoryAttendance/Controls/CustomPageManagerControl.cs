using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class CustomPageManagerControl : UserControl
{
    private readonly DataGridView _grid = new();
    private readonly CustomPageRepository _repo = new();
    private readonly Panel _host = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private List<CustomPage> _pages = new();

    public event Action? PagesChanged;

    public CustomPageManagerControl()
    {
        Dock = DockStyle.Fill;
        BuildUi();
        Load += (_, _) => Reload();
    }

    private void BuildUi()
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 360
        };

        var left = new Panel { Dock = DockStyle.Fill };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        var btnNew = MakeBtn("新建页面");
        var btnEdit = MakeBtn("编辑");
        var btnDel = MakeBtn("删除");
        var btnOpen = MakeBtn("打开预览");
        btnNew.Click += (_, _) => Edit(null);
        btnEdit.Click += (_, _) => { if (Selected() is { } p) Edit(p); };
        btnDel.Click += (_, _) => Delete();
        btnOpen.Click += (_, _) => OpenSelected();
        top.Controls.AddRange(new Control[] { btnNew, btnEdit, btnDel, btnOpen });
        UiHelper.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.CellDoubleClick += (_, _) => OpenSelected();
        left.Controls.Add(_grid);
        left.Controls.Add(top);

        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(_host);
        Controls.Add(split);
    }

    private static Button MakeBtn(string t)
    {
        var b = new Button { Text = t, Width = 80, Height = 30, Margin = new Padding(0, 2, 6, 0) };
        UiHelper.StylePrimaryButton(b);
        return b;
    }

    private void Reload()
    {
        _pages = _repo.GetAll();
        _grid.DataSource = _pages.Select(p => new
        {
            p.Id,
            标题 = p.Title,
            功能键 = p.FeatureKey,
            启用 = p.IsEnabled ? "是" : "否",
            创建时间 = p.CreatedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
        PagesChanged?.Invoke();
    }

    private CustomPage? Selected()
    {
        if (_grid.CurrentRow == null) return null;
        var id = Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);
        return _pages.FirstOrDefault(x => x.Id == id);
    }

    private void Edit(CustomPage? existing)
    {
        using var dlg = new Form
        {
            Text = existing == null ? "新建自定义页面" : "编辑自定义页面",
            ClientSize = new Size(460, 360),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false
        };
        var txtTitle = new TextBox { Location = new Point(120, 30), Width = 300 };
        var txtKey = new TextBox { Location = new Point(120, 80), Width = 300 };
        var txtDesc = new TextBox { Location = new Point(120, 130), Width = 300, Height = 60, Multiline = true };
        var cmbFeature = new ComboBox
        {
            Location = new Point(120, 210),
            Width = 300,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbFeature.Items.AddRange(new object[]
        {
            "blank", "attendance_quick", "notice_board", "shift_info", "html_note"
        });
        var txtConfig = new TextBox { Location = new Point(120, 260), Width = 300, Text = "{}" };
        var chk = new CheckBox { Text = "启用", Location = new Point(120, 300), Checked = true };

        dlg.Controls.Add(new Label { Text = "标题", Location = new Point(30, 34), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "功能键", Location = new Point(30, 84), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "描述", Location = new Point(30, 134), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "功能模板", Location = new Point(30, 214), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "配置JSON", Location = new Point(30, 264), AutoSize = true });
        dlg.Controls.AddRange(new Control[] { txtTitle, txtKey, txtDesc, cmbFeature, txtConfig, chk });

        if (existing != null)
        {
            txtTitle.Text = existing.Title;
            txtKey.Text = existing.FeatureKey;
            txtDesc.Text = existing.Description;
            txtConfig.Text = existing.ConfigJson;
            chk.Checked = existing.IsEnabled;
            var idx = cmbFeature.Items.IndexOf(existing.FeatureKey);
            if (idx < 0) idx = cmbFeature.Items.IndexOf(existing.FeatureKey.Split(':')[0]);
            cmbFeature.SelectedIndex = idx >= 0 ? idx : 0;
        }
        else
        {
            cmbFeature.SelectedIndex = 0;
            txtKey.Text = "page_" + DateTime.Now.ToString("HHmmss");
        }

        cmbFeature.SelectedIndexChanged += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtKey.Text) || txtKey.Text.StartsWith("page_"))
                txtKey.Text = cmbFeature.SelectedItem + "_" + DateTime.Now.ToString("HHmmss");
        };

        var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(340, 320), Width = 80 };
        dlg.Controls.Add(btnOk);
        dlg.AcceptButton = btnOk;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var page = existing ?? new CustomPage { CreatedAt = DateTime.Now };
        page.Title = txtTitle.Text.Trim();
        page.FeatureKey = string.IsNullOrWhiteSpace(txtKey.Text) ? cmbFeature.SelectedItem!.ToString()! : txtKey.Text.Trim();
        page.Description = txtDesc.Text.Trim();
        page.ConfigJson = string.IsNullOrWhiteSpace(txtConfig.Text) ? "{}" : txtConfig.Text.Trim();
        page.IsEnabled = chk.Checked;

        // 将模板写入 FeatureKey 前缀便于渲染
        if (!page.FeatureKey.Contains(':'))
            page.FeatureKey = cmbFeature.SelectedItem + ":" + page.FeatureKey;

        if (existing == null)
        {
            _repo.Insert(page);
            LogService.Instance.Write("页面定制", "新建页面", page.Title);
        }
        else
        {
            _repo.Update(page);
            LogService.Instance.Write("页面定制", "编辑页面", page.Title);
        }
        Reload();
    }

    private void Delete()
    {
        var p = Selected();
        if (p == null) return;
        if (UiHelper.Confirm($"删除页面「{p.Title}」？") != DialogResult.Yes) return;
        _repo.Delete(p.Id);
        LogService.Instance.Write("页面定制", "删除页面", p.Title);
        _host.Controls.Clear();
        Reload();
    }

    private void OpenSelected()
    {
        var p = Selected();
        if (p == null) return;
        _host.Controls.Clear();
        var view = CustomPageRenderer.Create(p);
        view.Dock = DockStyle.Fill;
        _host.Controls.Add(view);
        LogService.Instance.Write("页面定制", "打开自定义页面", p.Title);
    }
}

public static class CustomPageRenderer
{
    public static Control Create(CustomPage page)
    {
        var template = page.FeatureKey.Split(':')[0];
        return template switch
        {
            "attendance_quick" => BuildQuickAttendance(page),
            "notice_board" => BuildNotice(page),
            "shift_info" => BuildShiftInfo(page),
            "html_note" => BuildNote(page),
            _ => BuildBlank(page)
        };
    }

    private static Control BuildBlank(CustomPage page)
    {
        var p = new Panel { BackColor = Color.White, Padding = new Padding(20) };
        p.Controls.Add(new Label
        {
            Text = page.Title,
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 20)
        });
        p.Controls.Add(new Label
        {
            Text = string.IsNullOrWhiteSpace(page.Description) ? "空白自定义页面，可在配置中扩展功能。" : page.Description,
            Location = new Point(20, 70),
            AutoSize = true,
            MaximumSize = new Size(600, 0)
        });
        return p;
    }

    private static Control BuildQuickAttendance(CustomPage page)
    {
        var host = new Panel { Padding = new Padding(16) };
        host.Controls.Add(new Label
        {
            Text = page.Title + " - 快捷打卡",
            Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 16)
        });
        var dash = new DashboardPage { Location = new Point(0, 50), Size = new Size(800, 400) };
        host.Controls.Add(dash);
        return host;
    }

    private static Control BuildNotice(CustomPage page)
    {
        var p = new Panel { Padding = new Padding(20) };
        p.Controls.Add(new Label
        {
            Text = page.Title,
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 20)
        });
        var box = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Location = new Point(20, 70),
            Size = new Size(560, 280),
            Text = string.IsNullOrWhiteSpace(page.Description)
                ? "请在此发布车间通知、安全须知等内容。"
                : page.Description
        };
        p.Controls.Add(box);
        return p;
    }

    private static Control BuildShiftInfo(CustomPage page)
    {
        var p = new Panel { Padding = new Padding(20) };
        p.Controls.Add(new Label
        {
            Text = page.Title,
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 20)
        });
        var shifts = new ShiftRepository().GetAll();
        var y = 70;
        foreach (var s in shifts)
        {
            p.Controls.Add(new Label
            {
                Text = $"{s.Name}: {s.StartTime:hh\\:mm} - {s.EndTime:hh\\:mm}  （迟到阈值 {s.LateMinutes} 分钟）",
                Location = new Point(20, y),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 11F)
            });
            y += 40;
        }
        return p;
    }

    private static Control BuildNote(CustomPage page)
    {
        var p = new Panel { Padding = new Padding(20) };
        p.Controls.Add(new Label
        {
            Text = page.Title,
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 20)
        });
        p.Controls.Add(new Label
        {
            Text = page.ConfigJson,
            Location = new Point(20, 70),
            AutoSize = true,
            MaximumSize = new Size(640, 0)
        });
        return p;
    }
}
