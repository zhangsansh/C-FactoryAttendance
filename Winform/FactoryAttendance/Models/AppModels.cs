namespace FactoryAttendance.Models;

public enum UserRole
{
    Admin = 1,
    Manager = 2,
    Employee = 3
}

public enum ShiftType
{
    Day = 1,   // 白班
    Night = 2  // 夜班
}

public enum PunchType
{
    ClockIn = 1,
    ClockOut = 2
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string RealName { get; set; } = "";
    public string EmployeeNo { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Employee;
    public ShiftType DefaultShift { get; set; } = ShiftType.Day;
    public string? AvatarPath { get; set; }
    public string? FaceFeaturePath { get; set; }
    public bool IsActive { get; set; } = true;
    public string Department { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string RoleName => Role switch
    {
        UserRole.Admin => "超级管理员",
        UserRole.Manager => "车间主管",
        _ => "普通员工"
    };
    public string ShiftName => DefaultShift == ShiftType.Day ? "白班" : "夜班";
}

public class AttendanceRecord
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public string RealName { get; set; } = "";
    public ShiftType Shift { get; set; }
    public PunchType PunchType { get; set; }
    public DateTime PunchTime { get; set; }
    public string Remark { get; set; } = "";
    public string ShiftName => Shift == ShiftType.Day ? "白班" : "夜班";
    public string PunchTypeName => PunchType == PunchType.ClockIn ? "上班打卡" : "下班打卡";
}

public class OperationLog
{
    public long Id { get; set; }
    public int? UserId { get; set; }
    public string Username { get; set; } = "";
    public string Action { get; set; } = "";
    public string Module { get; set; } = "";
    public string Detail { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string LogDate { get; set; } = ""; // yyyy-MM-dd，按时间划分
}

public class ShiftSetting
{
    public int Id { get; set; }
    public ShiftType Shift { get; set; }
    public string Name { get; set; } = "";
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int LateMinutes { get; set; } = 15;
}

public class CustomPage
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string FeatureKey { get; set; } = "";
    public string ConfigJson { get; set; } = "{}";
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class AttendanceStat
{
    public string Label { get; set; } = "";
    public double Value { get; set; }
    public string Category { get; set; } = "";
}

public enum MachineStatus
{
    Running = 1,      // 运行中
    Idle = 2,         // 空闲
    Maintenance = 3,  // 保养中
    Fault = 4,        // 故障
    Offline = 5       // 停用
}

public class Machine
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Workshop { get; set; } = "";
    public string MachineType { get; set; } = "";
    public string Location { get; set; } = "";
    public MachineStatus Status { get; set; } = MachineStatus.Idle;
    public string Manufacturer { get; set; } = "";
    public DateTime? PurchaseDate { get; set; }
    public DateTime? LastMaintenanceAt { get; set; }
    public string Remark { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string StatusName => Status switch
    {
        MachineStatus.Running => "运行中",
        MachineStatus.Idle => "空闲",
        MachineStatus.Maintenance => "保养中",
        MachineStatus.Fault => "故障",
        MachineStatus.Offline => "停用",
        _ => "未知"
    };
}

public class MachineMaintenance
{
    public int Id { get; set; }
    public int MachineId { get; set; }
    public string MachineCode { get; set; } = "";
    public string MachineName { get; set; } = "";
    public string Maintainer { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime MaintainedAt { get; set; } = DateTime.Now;
    public decimal Cost { get; set; }
    public string Remark { get; set; } = "";
}

public class MachineFault
{
    public int Id { get; set; }
    public int MachineId { get; set; }
    public string MachineCode { get; set; } = "";
    public string MachineName { get; set; } = "";
    public int ReporterId { get; set; }
    public string ReporterName { get; set; } = "";
    public string Description { get; set; } = "";
    public string Severity { get; set; } = "一般"; // 一般/紧急/严重
    public string Status { get; set; } = "待处理"; // 待处理/处理中/已完成
    public string Handler { get; set; } = "";
    public string HandleResult { get; set; } = "";
    public DateTime ReportedAt { get; set; } = DateTime.Now;
    public DateTime? HandledAt { get; set; }
}

public static class Permissions
{
    public const string UserManage = "UserManage";
    public const string AttendanceManage = "AttendanceManage";
    public const string AttendanceSelf = "AttendanceSelf";
    public const string Statistics = "Statistics";
    public const string LogView = "LogView";
    public const string DatabaseManage = "DatabaseManage";
    public const string ImportExport = "ImportExport";
    public const string PageCustomize = "PageCustomize";
    public const string Settings = "Settings";

    // 机器管理权限
    public const string MachineView = "MachineView";
    public const string MachineCreate = "MachineCreate";
    public const string MachineEdit = "MachineEdit";
    public const string MachineDelete = "MachineDelete";
    public const string MachineStatus = "MachineStatus";
    public const string MachineMaintenance = "MachineMaintenance";
    public const string MachineFaultReport = "MachineFaultReport";
    public const string MachineFaultHandle = "MachineFaultHandle";

    /// <summary>
    /// 超级管理员拥有全部权限；车间主管与普通员工权限递降。
    /// </summary>
    public static IReadOnlyList<string> ForRole(UserRole role) => role switch
    {
        UserRole.Admin => AllPermissions,
        UserRole.Manager => new[]
        {
            MachineView, MachineEdit, MachineStatus, MachineMaintenance,
            MachineFaultReport, MachineFaultHandle,
            AttendanceManage, AttendanceSelf, Statistics, LogView, ImportExport
        },
        _ => new[]
        {
            MachineView, MachineFaultReport, AttendanceSelf
        }
    };

    public static readonly string[] AllPermissions =
    [
        UserManage, AttendanceManage, AttendanceSelf, Statistics, LogView,
        DatabaseManage, ImportExport, PageCustomize, Settings,
        MachineView, MachineCreate, MachineEdit, MachineDelete,
        MachineStatus, MachineMaintenance, MachineFaultReport, MachineFaultHandle
    ];

    public static bool Has(UserRole role, string permission) =>
        role == UserRole.Admin || ForRole(role).Contains(permission);

    public static string DescribeRole(UserRole role) => role switch
    {
        UserRole.Admin => "超级管理员：开放全部功能（用户/机器/数据库/设置等）",
        UserRole.Manager => "车间主管：可查看/编辑机器、变更状态、保养与处理故障，不可删机器与改系统",
        _ => "普通员工：可查看机器、上报故障、本人打卡"
    };
}
