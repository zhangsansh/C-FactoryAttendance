using System.Text;
using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;

namespace FactoryAttendance.Services;

public class LogService
{
    private static readonly Lazy<LogService> Lazy = new(() => new LogService());
    public static LogService Instance => Lazy.Value;

    private readonly LogRepository _repo = new();
    private readonly object _fileLock = new();

    public void Write(string module, string action, string detail = "", User? user = null)
    {
        user ??= AppSession.CurrentUser;
        var now = DateTime.Now;
        var log = new OperationLog
        {
            UserId = user?.Id,
            Username = user?.Username ?? "系统",
            Module = module,
            Action = action,
            Detail = detail,
            CreatedAt = now,
            LogDate = now.ToString("yyyy-MM-dd")
        };

        try { _repo.Insert(log); }
        catch { /* 避免日志失败影响主流程 */ }

        if (DatabaseManager.Instance.Config.EnableFileLog)
            WriteFileLog(log);
    }

    private void WriteFileLog(OperationLog log)
    {
        try
        {
            AppPaths.EnsureDirectories();
            var path = Path.Combine(AppPaths.LogDir, $"log_{log.LogDate}.txt");
            var line = $"[{log.CreatedAt:HH:mm:ss}] [{log.Username}] [{log.Module}] {log.Action} | {log.Detail}{Environment.NewLine}";
            lock (_fileLock)
            {
                File.AppendAllText(path, line, Encoding.UTF8);
            }
        }
        catch { }
    }

    public List<OperationLog> Query(string? logDate = null, string? username = null, string? module = null) =>
        _repo.Query(logDate, username, module);

    public List<string> GetLogDates() => _repo.GetLogDates();
}

public class AuthService
{
    private readonly UserRepository _users = new();

    public (bool ok, string message, User? user) Login(string username, string password)
    {
        var user = _users.GetByUsername(username.Trim());
        if (user == null)
        {
            LogService.Instance.Write("登录", "登录失败", $"用户不存在: {username}", new User { Username = username });
            return (false, "用户名或密码错误", null);
        }
        if (!user.IsActive)
        {
            LogService.Instance.Write("登录", "登录失败", "账号已停用", user);
            return (false, "账号已停用", null);
        }
        if (!SecurityHelper.VerifyPassword(password, user.PasswordHash))
        {
            LogService.Instance.Write("登录", "登录失败", "密码错误", user);
            return (false, "用户名或密码错误", null);
        }

        AppSession.CurrentUser = user;
        LogService.Instance.Write("登录", "账号登录成功", $"角色={user.RoleName}", user);
        return (true, "登录成功", user);
    }

    public (bool ok, string message, User? user) LoginByFace(User matched)
    {
        if (!matched.IsActive)
            return (false, "账号已停用", null);

        AppSession.CurrentUser = matched;
        LogService.Instance.Write("登录", "刷脸登录成功", $"相似度匹配用户={matched.RealName}", matched);
        return (true, "刷脸登录成功", matched);
    }

    public void Logout()
    {
        if (AppSession.CurrentUser != null)
            LogService.Instance.Write("登录", "退出登录", "");
        AppSession.Clear();
    }
}

public class AttendanceService
{
    private readonly AttendanceRepository _repo = new();

    public (bool ok, string message) Punch(User user, PunchType type, ShiftType? shift = null, string remark = "")
    {
        var useShift = shift ?? user.DefaultShift;
        var existing = _repo.GetLatestToday(user.Id, type);
        if (existing != null)
            return (false, $"今日已完成{ (type == PunchType.ClockIn ? "上班" : "下班") }打卡");

        if (type == PunchType.ClockOut)
        {
            var clockIn = _repo.GetLatestToday(user.Id, PunchType.ClockIn);
            if (clockIn == null)
                return (false, "请先完成上班打卡");
        }

        var record = new AttendanceRecord
        {
            UserId = user.Id,
            Shift = useShift,
            PunchType = type,
            PunchTime = DateTime.Now,
            Remark = remark
        };
        _repo.Insert(record);
        LogService.Instance.Write("打卡", record.PunchTypeName,
            $"班次={record.ShiftName}, 时间={record.PunchTime:yyyy-MM-dd HH:mm:ss}", user);
        return (true, $"{record.PunchTypeName}成功 ({record.ShiftName})");
    }

    public List<AttendanceRecord> Query(DateTime? from = null, DateTime? to = null, int? userId = null, ShiftType? shift = null) =>
        _repo.Query(from, to, userId, shift);

    public void Update(AttendanceRecord r)
    {
        _repo.Update(r);
        LogService.Instance.Write("打卡管理", "修改打卡记录", $"Id={r.Id}");
    }

    public void Delete(int id)
    {
        _repo.Delete(id);
        LogService.Instance.Write("打卡管理", "删除打卡记录", $"Id={id}");
    }

    public void Add(AttendanceRecord r)
    {
        _repo.Insert(r);
        LogService.Instance.Write("打卡管理", "新增打卡记录", $"UserId={r.UserId}");
    }
}

public class StatisticsService
{
    private readonly AttendanceRepository _attendance = new();
    private readonly UserRepository _users = new();

    public List<AttendanceStat> GetDailyCounts(DateTime from, DateTime to)
    {
        var records = _attendance.Query(from, to.AddDays(1).AddTicks(-1));
        return records
            .GroupBy(r => r.PunchTime.Date)
            .OrderBy(g => g.Key)
            .Select(g => new AttendanceStat
            {
                Label = g.Key.ToString("MM-dd"),
                Value = g.Count(),
                Category = "每日打卡次数"
            }).ToList();
    }

    public List<AttendanceStat> GetShiftDistribution(DateTime from, DateTime to)
    {
        var records = _attendance.Query(from, to.AddDays(1).AddTicks(-1));
        return records
            .GroupBy(r => r.ShiftName)
            .Select(g => new AttendanceStat
            {
                Label = g.Key,
                Value = g.Count(),
                Category = "班次分布"
            }).ToList();
    }

    public List<AttendanceStat> GetPunchTypeDistribution(DateTime from, DateTime to)
    {
        var records = _attendance.Query(from, to.AddDays(1).AddTicks(-1));
        return records
            .GroupBy(r => r.PunchTypeName)
            .Select(g => new AttendanceStat
            {
                Label = g.Key,
                Value = g.Count(),
                Category = "打卡类型"
            }).ToList();
    }

    public List<AttendanceStat> GetDepartmentAttendance(DateTime from, DateTime to)
    {
        var users = _users.GetAll().ToDictionary(u => u.Id);
        var records = _attendance.Query(from, to.AddDays(1).AddTicks(-1));
        return records
            .GroupBy(r => users.TryGetValue(r.UserId, out var u) ? u.Department : "未知")
            .Select(g => new AttendanceStat
            {
                Label = string.IsNullOrWhiteSpace(g.Key) ? "未分配" : g.Key,
                Value = g.Count(),
                Category = "部门打卡"
            }).ToList();
    }

    public (int totalUsers, int todayPunches, int dayShift, int nightShift) GetDashboard()
    {
        var users = _users.GetAll(true).Count;
        var today = DateTime.Today;
        var records = _attendance.Query(today, today.AddDays(1).AddTicks(-1));
        return (users, records.Count,
            records.Count(r => r.Shift == ShiftType.Day),
            records.Count(r => r.Shift == ShiftType.Night));
    }
}
