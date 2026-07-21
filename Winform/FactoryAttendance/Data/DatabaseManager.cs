using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using Microsoft.Data.Sqlite;

namespace FactoryAttendance.Data;

public class DatabaseManager
{
    private static DatabaseManager? _instance;
    public static DatabaseManager Instance => _instance ??= new DatabaseManager();

    public AppConfig Config { get; private set; }
    public string ConnectionString => $"Data Source={Config.DatabasePath}";

    private DatabaseManager()
    {
        Config = AppConfig.Load();
        AppPaths.EnsureDirectories();
        EnsureDatabase();
    }

    public void ReloadConfig()
    {
        Config = AppConfig.Load();
        EnsureDatabase();
    }

    public void SetDatabasePath(string path)
    {
        Config.DatabasePath = path;
        Config.Save();
        EnsureDatabase();
    }

    public SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        return conn;
    }

    public void EnsureDatabase()
    {
        var dir = Path.GetDirectoryName(Config.DatabasePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    RealName TEXT NOT NULL,
    EmployeeNo TEXT NOT NULL UNIQUE,
    Role INTEGER NOT NULL DEFAULT 3,
    DefaultShift INTEGER NOT NULL DEFAULT 1,
    AvatarPath TEXT,
    FaceFeaturePath TEXT,
    IsActive INTEGER NOT NULL DEFAULT 1,
    Department TEXT DEFAULT '',
    CreatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS AttendanceRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    Shift INTEGER NOT NULL,
    PunchType INTEGER NOT NULL,
    PunchTime TEXT NOT NULL,
    Remark TEXT DEFAULT '',
    FOREIGN KEY(UserId) REFERENCES Users(Id)
);

CREATE TABLE IF NOT EXISTS OperationLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER,
    Username TEXT NOT NULL,
    Action TEXT NOT NULL,
    Module TEXT NOT NULL,
    Detail TEXT DEFAULT '',
    CreatedAt TEXT NOT NULL,
    LogDate TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS ShiftSettings (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Shift INTEGER NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    StartTime TEXT NOT NULL,
    EndTime TEXT NOT NULL,
    LateMinutes INTEGER NOT NULL DEFAULT 15
);

CREATE TABLE IF NOT EXISTS CustomPages (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Description TEXT DEFAULT '',
    FeatureKey TEXT NOT NULL,
    ConfigJson TEXT DEFAULT '{}',
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Machines (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Code TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    Workshop TEXT DEFAULT '',
    MachineType TEXT DEFAULT '',
    Location TEXT DEFAULT '',
    Status INTEGER NOT NULL DEFAULT 2,
    Manufacturer TEXT DEFAULT '',
    PurchaseDate TEXT,
    LastMaintenanceAt TEXT,
    Remark TEXT DEFAULT '',
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS MachineMaintenances (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MachineId INTEGER NOT NULL,
    Maintainer TEXT NOT NULL,
    Content TEXT NOT NULL,
    MaintainedAt TEXT NOT NULL,
    Cost REAL NOT NULL DEFAULT 0,
    Remark TEXT DEFAULT '',
    FOREIGN KEY(MachineId) REFERENCES Machines(Id)
);

CREATE TABLE IF NOT EXISTS MachineFaults (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MachineId INTEGER NOT NULL,
    ReporterId INTEGER NOT NULL,
    Description TEXT NOT NULL,
    Severity TEXT NOT NULL DEFAULT '一般',
    Status TEXT NOT NULL DEFAULT '待处理',
    Handler TEXT DEFAULT '',
    HandleResult TEXT DEFAULT '',
    ReportedAt TEXT NOT NULL,
    HandledAt TEXT,
    FOREIGN KEY(MachineId) REFERENCES Machines(Id)
);

CREATE INDEX IF NOT EXISTS IX_Attendance_UserTime ON AttendanceRecords(UserId, PunchTime);
CREATE INDEX IF NOT EXISTS IX_Logs_Date ON OperationLogs(LogDate);
CREATE INDEX IF NOT EXISTS IX_Logs_User ON OperationLogs(Username, LogDate);
CREATE INDEX IF NOT EXISTS IX_Machines_Status ON Machines(Status, Workshop);
CREATE INDEX IF NOT EXISTS IX_MachineFaults_Status ON MachineFaults(Status, ReportedAt);
";
        cmd.ExecuteNonQuery();
        SeedIfNeeded(conn);
    }

    private static void SeedIfNeeded(SqliteConnection conn)
    {
        using (var check = conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(1) FROM Users";
            var count = Convert.ToInt32(check.ExecuteScalar());
            if (count == 0)
            {
                InsertUser(conn, new User
                {
                    Username = "admin",
                    PasswordHash = SecurityHelper.HashPassword("admin123"),
                    RealName = "超级管理员",
                    EmployeeNo = "A001",
                    Role = UserRole.Admin,
                    DefaultShift = ShiftType.Day,
                    Department = "管理部",
                    CreatedAt = DateTime.Now
                });
                InsertUser(conn, new User
                {
                    Username = "manager",
                    PasswordHash = SecurityHelper.HashPassword("manager123"),
                    RealName = "车间主管",
                    EmployeeNo = "M001",
                    Role = UserRole.Manager,
                    DefaultShift = ShiftType.Day,
                    Department = "生产部",
                    CreatedAt = DateTime.Now
                });
                InsertUser(conn, new User
                {
                    Username = "emp01",
                    PasswordHash = SecurityHelper.HashPassword("123456"),
                    RealName = "张三",
                    EmployeeNo = "E001",
                    Role = UserRole.Employee,
                    DefaultShift = ShiftType.Day,
                    Department = "一车间",
                    CreatedAt = DateTime.Now
                });
                InsertUser(conn, new User
                {
                    Username = "emp02",
                    PasswordHash = SecurityHelper.HashPassword("123456"),
                    RealName = "李四",
                    EmployeeNo = "E002",
                    Role = UserRole.Employee,
                    DefaultShift = ShiftType.Night,
                    Department = "一车间",
                    CreatedAt = DateTime.Now
                });
            }
        }

        using (var checkShift = conn.CreateCommand())
        {
            checkShift.CommandText = "SELECT COUNT(1) FROM ShiftSettings";
            if (Convert.ToInt32(checkShift.ExecuteScalar()) == 0)
            {
                InsertShift(conn, ShiftType.Day, "白班", new TimeSpan(8, 0, 0), new TimeSpan(20, 0, 0));
                InsertShift(conn, ShiftType.Night, "夜班", new TimeSpan(20, 0, 0), new TimeSpan(8, 0, 0));
            }
        }

        using (var checkMachine = conn.CreateCommand())
        {
            checkMachine.CommandText = "SELECT COUNT(1) FROM Machines";
            if (Convert.ToInt32(checkMachine.ExecuteScalar()) == 0)
            {
                InsertMachine(conn, new Machine
                {
                    Code = "CNC-001", Name = "数控车床A1", Workshop = "一车间", MachineType = "数控车床",
                    Location = "A区-01", Status = MachineStatus.Running, Manufacturer = "沈阳机床",
                    PurchaseDate = new DateTime(2022, 3, 15), LastMaintenanceAt = DateTime.Today.AddDays(-20),
                    Remark = "主产线设备", CreatedAt = DateTime.Now
                });
                InsertMachine(conn, new Machine
                {
                    Code = "CNC-002", Name = "数控铣床B2", Workshop = "一车间", MachineType = "数控铣床",
                    Location = "A区-02", Status = MachineStatus.Idle, Manufacturer = "大连机床",
                    PurchaseDate = new DateTime(2021, 8, 10), LastMaintenanceAt = DateTime.Today.AddDays(-45),
                    Remark = "", CreatedAt = DateTime.Now
                });
                InsertMachine(conn, new Machine
                {
                    Code = "PRESS-01", Name = "液压冲床C1", Workshop = "二车间", MachineType = "冲床",
                    Location = "B区-03", Status = MachineStatus.Maintenance, Manufacturer = "济南二机",
                    PurchaseDate = new DateTime(2020, 5, 1), LastMaintenanceAt = DateTime.Today,
                    Remark = "计划保养中", CreatedAt = DateTime.Now
                });
                InsertMachine(conn, new Machine
                {
                    Code = "WELD-01", Name = "焊接机器人W1", Workshop = "二车间", MachineType = "焊接机器人",
                    Location = "B区-08", Status = MachineStatus.Fault, Manufacturer = "ABB",
                    PurchaseDate = new DateTime(2023, 1, 20), LastMaintenanceAt = DateTime.Today.AddDays(-10),
                    Remark = "焊枪异常待排查", CreatedAt = DateTime.Now
                });
                InsertMachine(conn, new Machine
                {
                    Code = "CONV-01", Name = "装配输送线L1", Workshop = "三车间", MachineType = "输送线",
                    Location = "C区-全线", Status = MachineStatus.Running, Manufacturer = "自制",
                    PurchaseDate = new DateTime(2019, 11, 8), LastMaintenanceAt = DateTime.Today.AddDays(-7),
                    Remark = "", CreatedAt = DateTime.Now
                });
            }
        }
    }

    private static void InsertMachine(SqliteConnection conn, Machine m)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Machines
(Code, Name, Workshop, MachineType, Location, Status, Manufacturer, PurchaseDate, LastMaintenanceAt, Remark, IsActive, CreatedAt)
VALUES ($c,$n,$w,$t,$l,$s,$m,$p,$lm,$r,1,$ct)";
        cmd.Parameters.AddWithValue("$c", m.Code);
        cmd.Parameters.AddWithValue("$n", m.Name);
        cmd.Parameters.AddWithValue("$w", m.Workshop);
        cmd.Parameters.AddWithValue("$t", m.MachineType);
        cmd.Parameters.AddWithValue("$l", m.Location);
        cmd.Parameters.AddWithValue("$s", (int)m.Status);
        cmd.Parameters.AddWithValue("$m", m.Manufacturer);
        cmd.Parameters.AddWithValue("$p", m.PurchaseDate?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$lm", m.LastMaintenanceAt?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$r", m.Remark);
        cmd.Parameters.AddWithValue("$ct", m.CreatedAt.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    private static void InsertUser(SqliteConnection conn, User u)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Users
(Username, PasswordHash, RealName, EmployeeNo, Role, DefaultShift, AvatarPath, FaceFeaturePath, IsActive, Department, CreatedAt)
VALUES ($u,$p,$r,$e,$role,$s,$a,$f,$active,$d,$c)";
        cmd.Parameters.AddWithValue("$u", u.Username);
        cmd.Parameters.AddWithValue("$p", u.PasswordHash);
        cmd.Parameters.AddWithValue("$r", u.RealName);
        cmd.Parameters.AddWithValue("$e", u.EmployeeNo);
        cmd.Parameters.AddWithValue("$role", (int)u.Role);
        cmd.Parameters.AddWithValue("$s", (int)u.DefaultShift);
        cmd.Parameters.AddWithValue("$a", (object?)u.AvatarPath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$f", (object?)u.FaceFeaturePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$active", u.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("$d", u.Department);
        cmd.Parameters.AddWithValue("$c", u.CreatedAt.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    private static void InsertShift(SqliteConnection conn, ShiftType shift, string name, TimeSpan start, TimeSpan end)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO ShiftSettings(Shift, Name, StartTime, EndTime, LateMinutes)
VALUES ($s,$n,$st,$et,15)";
        cmd.Parameters.AddWithValue("$s", (int)shift);
        cmd.Parameters.AddWithValue("$n", name);
        cmd.Parameters.AddWithValue("$st", start.ToString(@"hh\:mm\:ss"));
        cmd.Parameters.AddWithValue("$et", end.ToString(@"hh\:mm\:ss"));
        cmd.ExecuteNonQuery();
    }

    public void BackupDatabase(string targetPath)
    {
        File.Copy(Config.DatabasePath, targetPath, true);
    }

    public void RestoreDatabase(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("备份文件不存在", sourcePath);
        SqliteConnection.ClearAllPools();
        File.Copy(sourcePath, Config.DatabasePath, true);
        EnsureDatabase();
    }
}
