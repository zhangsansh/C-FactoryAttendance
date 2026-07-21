using System.Security.Cryptography;
using System.Text;

namespace FactoryAttendance.Helpers;

public static class SecurityHelper
{
    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("FactoryAttendance|" + password));
        return Convert.ToHexString(bytes);
    }

    public static bool VerifyPassword(string password, string hash) =>
        string.Equals(HashPassword(password), hash, StringComparison.OrdinalIgnoreCase);
}

public static class AppPaths
{
    public static string AppRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FactoryAttendance");

    public static string DataDir => Path.Combine(AppRoot, "Data");
    public static string AvatarDir => Path.Combine(AppRoot, "Avatars");
    public static string FaceDir => Path.Combine(AppRoot, "Faces");
    public static string LogDir => Path.Combine(AppRoot, "Logs");
    public static string ExportDir => Path.Combine(AppRoot, "Exports");
    public static string ConfigFile => Path.Combine(AppRoot, "config.ini");
    public static string DefaultDbPath => Path.Combine(DataDir, "factory_attendance.db");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(AvatarDir);
        Directory.CreateDirectory(FaceDir);
        Directory.CreateDirectory(LogDir);
        Directory.CreateDirectory(ExportDir);
    }
}

public static class AppSession
{
    public static Models.User? CurrentUser { get; set; }
    public static bool IsLoggedIn => CurrentUser != null;

    public static bool HasPermission(string permission) =>
        CurrentUser != null && Models.Permissions.Has(CurrentUser.Role, permission);

    public static void Clear() => CurrentUser = null;
}

public static class UiHelper
{
    public static void StylePrimaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.BackColor = Color.FromArgb(25, 118, 210);
        btn.ForeColor = Color.White;
        btn.FlatAppearance.BorderSize = 0;
        btn.Cursor = Cursors.Hand;
        btn.Height = Math.Max(btn.Height, 36);
    }

    public static void StyleSecondaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.BackColor = Color.FromArgb(66, 66, 66);
        btn.ForeColor = Color.White;
        btn.FlatAppearance.BorderSize = 0;
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowHeadersVisible = false;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(33, 33, 33);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        grid.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 247, 250);
    }

    public static DialogResult Confirm(string message, string title = "确认") =>
        MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question);

    public static void Info(string message, string title = "提示") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Warn(string message, string title = "警告") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void Error(string message, string title = "错误") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
}
