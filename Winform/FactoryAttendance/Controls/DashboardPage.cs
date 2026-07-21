using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class DashboardPage : UserControl
{
    private readonly Label _lblUsers = new();
    private readonly Label _lblToday = new();
    private readonly Label _lblDay = new();
    private readonly Label _lblNight = new();
    private readonly StatisticsService _stats = new();
    private readonly AttendanceService _attendance = new();

    public DashboardPage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);
        Padding = new Padding(20);
        BuildUi();
        Load += (_, _) => RefreshData();
    }

    private void BuildUi()
    {
        var title = new Label
        {
            Text = "工作台",
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 10)
        };

        var cards = new FlowLayoutPanel
        {
            Location = new Point(20, 55),
            Size = new Size(900, 120),
            WrapContents = false
        };
        cards.Controls.Add(MakeCard("在职人数", _lblUsers, Color.FromArgb(25, 118, 210)));
        cards.Controls.Add(MakeCard("今日打卡", _lblToday, Color.FromArgb(56, 142, 60)));
        cards.Controls.Add(MakeCard("白班打卡", _lblDay, Color.FromArgb(245, 124, 0)));
        cards.Controls.Add(MakeCard("夜班打卡", _lblNight, Color.FromArgb(94, 53, 177)));

        var punchPanel = new Panel
        {
            Location = new Point(20, 190),
            Size = new Size(500, 160),
            BackColor = Color.White
        };
        var lblPunch = new Label
        {
            Text = "快速打卡",
            Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
            Location = new Point(16, 12),
            AutoSize = true
        };
        var cmbShift = new ComboBox
        {
            Location = new Point(16, 50),
            Width = 160,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbShift.Items.AddRange(new object[] { "白班", "夜班" });
        cmbShift.SelectedIndex = AppSession.CurrentUser?.DefaultShift == ShiftType.Night ? 1 : 0;

        var btnIn = new Button { Text = "上班打卡", Location = new Point(16, 100), Width = 140, Height = 40 };
        var btnOut = new Button { Text = "下班打卡", Location = new Point(170, 100), Width = 140, Height = 40 };
        UiHelper.StylePrimaryButton(btnIn);
        UiHelper.StyleSecondaryButton(btnOut);
        btnIn.Click += (_, _) => DoPunch(PunchType.ClockIn, cmbShift.SelectedIndex == 0 ? ShiftType.Day : ShiftType.Night);
        btnOut.Click += (_, _) => DoPunch(PunchType.ClockOut, cmbShift.SelectedIndex == 0 ? ShiftType.Day : ShiftType.Night);

        punchPanel.Controls.AddRange(new Control[] { lblPunch, cmbShift, btnIn, btnOut });

        var info = new Label
        {
            Location = new Point(540, 190),
            Size = new Size(380, 160),
            BackColor = Color.White,
            Padding = new Padding(16),
            Text = AppSession.CurrentUser == null ? "" :
                $"当前用户：{AppSession.CurrentUser.RealName}\n账号：{AppSession.CurrentUser.Username}\n角色：{AppSession.CurrentUser.RoleName}\n部门：{AppSession.CurrentUser.Department}\n默认班次：{AppSession.CurrentUser.ShiftName}"
        };

        Controls.AddRange(new Control[] { title, cards, punchPanel, info });
    }

    private static Panel MakeCard(string title, Label valueLabel, Color color)
    {
        var p = new Panel
        {
            Width = 200,
            Height = 100,
            Margin = new Padding(0, 0, 16, 0),
            BackColor = color
        };
        var t = new Label
        {
            Text = title,
            ForeColor = Color.White,
            Location = new Point(14, 14),
            AutoSize = true
        };
        valueLabel.ForeColor = Color.White;
        valueLabel.Font = new Font("Microsoft YaHei UI", 22F, FontStyle.Bold);
        valueLabel.Location = new Point(14, 45);
        valueLabel.AutoSize = true;
        valueLabel.Text = "0";
        p.Controls.Add(t);
        p.Controls.Add(valueLabel);
        return p;
    }

    private void DoPunch(PunchType type, ShiftType shift)
    {
        if (AppSession.CurrentUser == null) return;
        var (ok, msg) = _attendance.Punch(AppSession.CurrentUser, type, shift);
        if (ok) UiHelper.Info(msg); else UiHelper.Warn(msg);
        RefreshData();
    }

    public void RefreshData()
    {
        var d = _stats.GetDashboard();
        _lblUsers.Text = d.totalUsers.ToString();
        _lblToday.Text = d.todayPunches.ToString();
        _lblDay.Text = d.dayShift.ToString();
        _lblNight.Text = d.nightShift.ToString();
    }
}
