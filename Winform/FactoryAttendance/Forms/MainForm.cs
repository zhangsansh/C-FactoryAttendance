using FactoryAttendance.Controls;
using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Forms;

public class MainForm : Form
{
    private readonly Panel _nav = new();
    private readonly Panel _content = new();
    private readonly Label _lblUser = new();
    private readonly Dictionary<string, Func<Control>> _pageFactories = new();
    private readonly Dictionary<string, Control?> _pageCache = new();
    private string? _currentKey;

    public MainForm()
    {
        Text = DatabaseManager.Instance.Config.CompanyName;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 700);
        Font = new Font("Microsoft YaHei UI", 10F);
        BackColor = Color.FromArgb(245, 247, 250);
        BuildShell();
        RegisterPages();
        BuildNav();
        ShowPage("machines");
        FormClosing += (_, _) =>
        {
            LogService.Instance.Write("登录", "关闭主程序", "");
        };
    }

    private void BuildShell()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.FromArgb(21, 101, 192)
        };
        var title = new Label
        {
            Text = DatabaseManager.Instance.Config.CompanyName,
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 16)
        };
        _lblUser.ForeColor = Color.White;
        _lblUser.AutoSize = true;
        _lblUser.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        UpdateUserLabel();
        var btnLogout = new Button
        {
            Text = "退出登录",
            Width = 100,
            Height = 32,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(25, 118, 210)
        };
        btnLogout.FlatAppearance.BorderSize = 0;
        btnLogout.Click += (_, _) =>
        {
            new AuthService().Logout();
            Hide();
            using var login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK)
            {
                _pageCache.Clear();
                _content.Controls.Clear();
                _nav.Controls.Clear();
                UpdateUserLabel();
                RegisterPages();
                BuildNav();
                ShowPage("machines");
                Show();
            }
            else
            {
                Close();
            }
        };
        header.Controls.Add(title);
        header.Controls.Add(_lblUser);
        header.Controls.Add(btnLogout);
        header.Resize += (_, _) =>
        {
            btnLogout.Location = new Point(header.Width - 120, 12);
            _lblUser.Location = new Point(header.Width - 420, 18);
        };

        _nav.Dock = DockStyle.Left;
        _nav.Width = 210;
        _nav.BackColor = Color.FromArgb(33, 33, 33);
        _nav.AutoScroll = true;

        _content.Dock = DockStyle.Fill;
        _content.Padding = new Padding(8);

        Controls.Add(_content);
        Controls.Add(_nav);
        Controls.Add(header);
    }

    private void UpdateUserLabel()
    {
        var u = AppSession.CurrentUser;
        _lblUser.Text = u == null ? "" : $"{u.RealName}（{u.RoleName}） | {u.ShiftName}";
    }

    private void RegisterPages()
    {
        _pageFactories.Clear();
        if (AppSession.HasPermission(Permissions.MachineView))
            _pageFactories["machines"] = () => new MachineManagePage();
        _pageFactories["dashboard"] = () => new DashboardPage();
        if (AppSession.HasPermission(Permissions.AttendanceSelf) || AppSession.HasPermission(Permissions.AttendanceManage))
            _pageFactories["attendance"] = () => new AttendancePage();
        if (AppSession.HasPermission(Permissions.UserManage))
            _pageFactories["users"] = () => new UserManagePage();
        if (AppSession.HasPermission(Permissions.Statistics))
            _pageFactories["stats"] = () => new StatisticsPage();
        if (AppSession.HasPermission(Permissions.LogView))
            _pageFactories["logs"] = () => new LogPage();
        if (AppSession.HasPermission(Permissions.DatabaseManage))
            _pageFactories["database"] = () => new DatabasePage();
        if (AppSession.HasPermission(Permissions.ImportExport))
            _pageFactories["io"] = () => new ImportExportPage();
        if (AppSession.HasPermission(Permissions.PageCustomize))
            _pageFactories["pages"] = () =>
            {
                var c = new CustomPageManagerControl();
                c.PagesChanged += RefreshCustomNav;
                return c;
            };
        if (AppSession.HasPermission(Permissions.Settings))
            _pageFactories["settings"] = () => new SettingsPage();

        // 启用的自定义页面
        foreach (var page in new CustomPageRepository().GetAll().Where(p => p.IsEnabled))
        {
            var key = "custom_" + page.Id;
            var captured = page;
            _pageFactories[key] = () => CustomPageRenderer.Create(captured);
        }
    }

    private void BuildNav()
    {
        _nav.Controls.Clear();
        var items = new List<(string key, string text)>();
        if (_pageFactories.ContainsKey("machines")) items.Add(("machines", "机器管理"));
        items.Add(("dashboard", "工作台 / 打卡"));
        if (_pageFactories.ContainsKey("attendance")) items.Add(("attendance", "打卡记录"));
        if (_pageFactories.ContainsKey("users")) items.Add(("users", "用户管理"));
        if (_pageFactories.ContainsKey("stats")) items.Add(("stats", "数据统计"));
        if (_pageFactories.ContainsKey("logs")) items.Add(("logs", "操作日志"));
        if (_pageFactories.ContainsKey("database")) items.Add(("database", "数据库管理"));
        if (_pageFactories.ContainsKey("io")) items.Add(("io", "导入导出"));
        if (_pageFactories.ContainsKey("pages")) items.Add(("pages", "页面定制"));
        if (_pageFactories.ContainsKey("settings")) items.Add(("settings", "系统设置"));

        foreach (var page in new CustomPageRepository().GetAll().Where(p => p.IsEnabled))
            items.Add(("custom_" + page.Id, "★ " + page.Title));

        int y = 12;
        foreach (var (key, text) in items)
        {
            var btn = new Button
            {
                Text = "  " + text,
                Tag = key,
                Width = 190,
                Height = 42,
                Location = new Point(10, y),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(45, 45, 45),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (_, _) => ShowPage(key);
            _nav.Controls.Add(btn);
            y += 48;
        }
    }

    private void RefreshCustomNav()
    {
        RegisterPages();
        BuildNav();
    }

    private void ShowPage(string key)
    {
        if (!_pageFactories.ContainsKey(key))
            key = _pageFactories.ContainsKey("machines") ? "machines" : "dashboard";

        foreach (Control c in _nav.Controls)
        {
            if (c is Button b)
                b.BackColor = Equals(b.Tag, key) ? Color.FromArgb(25, 118, 210) : Color.FromArgb(45, 45, 45);
        }

        if (!_pageCache.TryGetValue(key, out var page) || page == null || page.IsDisposed)
        {
            page = _pageFactories[key]();
            page.Dock = DockStyle.Fill;
            _pageCache[key] = page;
        }

        _content.Controls.Clear();
        _content.Controls.Add(page);
        _currentKey = key;
        LogService.Instance.Write("系统设置", "打开页面", key);
    }
}
