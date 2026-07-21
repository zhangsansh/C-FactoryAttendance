using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class ImportExportPage : UserControl
{
    private readonly ExportImportService _io = new();

    public ImportExportPage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);
        BuildUi();
    }

    private void BuildUi()
    {
        var title = new Label
        {
            Text = "数据导入 / 导出 / 备份",
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 20)
        };
        Controls.Add(title);

        AddActionCard(60, "导出用户表", "导出全部用户信息到 Excel", () =>
        {
            using var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "用户表.xlsx" };
            if (sfd.ShowDialog() != DialogResult.OK) return;
            _io.ExportUsersToExcel(sfd.FileName);
            UiHelper.Info("导出成功");
        });

        AddActionCard(150, "导出打卡记录", "按最近30天导出打卡记录", () =>
        {
            using var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "打卡记录.xlsx" };
            if (sfd.ShowDialog() != DialogResult.OK) return;
            _io.ExportAttendanceToExcel(sfd.FileName, DateTime.Today.AddDays(-30), DateTime.Now);
            UiHelper.Info("导出成功");
        });

        AddActionCard(240, "导入打卡记录", "从 Excel 导入打卡数据（按用户名匹配）", () =>
        {
            using var ofd = new OpenFileDialog { Filter = "Excel|*.xlsx" };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            var n = _io.ImportAttendanceFromExcel(ofd.FileName);
            UiHelper.Info($"成功导入 {n} 条");
        });

        AddActionCard(330, "备份数据库", "复制当前 SQLite 数据库文件", () =>
        {
            using var sfd = new SaveFileDialog { Filter = "SQLite|*.db", FileName = $"backup_{DateTime.Now:yyyyMMddHHmmss}.db" };
            if (sfd.ShowDialog() != DialogResult.OK) return;
            DatabaseManager.Instance.BackupDatabase(sfd.FileName);
            LogService.Instance.Write("导入导出", "备份数据库", sfd.FileName);
            UiHelper.Info("备份成功");
        });

        AddActionCard(420, "还原数据库", "从备份文件恢复（会覆盖当前库）", () =>
        {
            using var ofd = new OpenFileDialog { Filter = "SQLite|*.db;*.sqlite" };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            if (UiHelper.Confirm("确认还原？当前数据将被覆盖。") != DialogResult.Yes) return;
            DatabaseManager.Instance.RestoreDatabase(ofd.FileName);
            LogService.Instance.Write("导入导出", "还原数据库", ofd.FileName);
            UiHelper.Info("还原成功，建议重新登录");
        });
    }

    private void AddActionCard(int y, string title, string desc, Action action)
    {
        var p = new Panel
        {
            Location = new Point(24, y),
            Size = new Size(720, 75),
            BackColor = Color.White
        };
        p.Controls.Add(new Label
        {
            Text = title,
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
            Location = new Point(16, 12),
            AutoSize = true
        });
        p.Controls.Add(new Label
        {
            Text = desc,
            ForeColor = Color.DimGray,
            Location = new Point(16, 40),
            AutoSize = true
        });
        var btn = new Button { Text = "执行", Location = new Point(600, 20), Width = 90, Height = 36 };
        UiHelper.StylePrimaryButton(btn);
        btn.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { UiHelper.Error(ex.Message); }
        };
        p.Controls.Add(btn);
        Controls.Add(p);
    }
}
