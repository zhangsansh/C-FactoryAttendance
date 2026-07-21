using System.Text;
using FactoryAttendance.Helpers;

namespace FactoryAttendance.Data;

public class AppConfig
{
    public string DatabasePath { get; set; } = AppPaths.DefaultDbPath;
    public bool EnableFileLog { get; set; } = true;
    public int FaceMatchThreshold { get; set; } = 70; // 相似度百分比
    public string CompanyName { get; set; } = "工厂打卡系统";

    public static AppConfig Load()
    {
        AppPaths.EnsureDirectories();
        var cfg = new AppConfig();
        if (!File.Exists(AppPaths.ConfigFile))
        {
            cfg.Save();
            return cfg;
        }

        foreach (var line in File.ReadAllLines(AppPaths.ConfigFile, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#') || !line.Contains('='))
                continue;
            var parts = line.Split('=', 2);
            var key = parts[0].Trim();
            var val = parts[1].Trim();
            switch (key)
            {
                case "DatabasePath": cfg.DatabasePath = val; break;
                case "EnableFileLog": cfg.EnableFileLog = val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                case "FaceMatchThreshold":
                    if (int.TryParse(val, out var t)) cfg.FaceMatchThreshold = t;
                    break;
                case "CompanyName": cfg.CompanyName = val; break;
            }
        }
        return cfg;
    }

    public void Save()
    {
        AppPaths.EnsureDirectories();
        var sb = new StringBuilder();
        sb.AppendLine("# Factory Attendance Config");
        sb.AppendLine($"DatabasePath={DatabasePath}");
        sb.AppendLine($"EnableFileLog={EnableFileLog}");
        sb.AppendLine($"FaceMatchThreshold={FaceMatchThreshold}");
        sb.AppendLine($"CompanyName={CompanyName}");
        File.WriteAllText(AppPaths.ConfigFile, sb.ToString(), Encoding.UTF8);
    }
}
