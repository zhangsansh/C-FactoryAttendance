using FactoryAttendance.Data;
using FactoryAttendance.Forms;
using FactoryAttendance.Helpers;
using FactoryAttendance.Services;

namespace FactoryAttendance;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            try { LogService.Instance.Write("系统设置", "未处理异常", e.Exception.Message); } catch { }
            MessageBox.Show(e.Exception.Message, "程序错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        AppPaths.EnsureDirectories();
        _ = DatabaseManager.Instance; // 初始化数据库与种子数据

        using var login = new LoginForm();
        if (login.ShowDialog() != DialogResult.OK)
            return;

        Application.Run(new MainForm());
    }
}
