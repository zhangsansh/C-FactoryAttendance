using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using Microsoft.Data.Sqlite;

namespace FactoryAttendance.Data;

public class UserRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public List<User> GetAll(bool activeOnly = false)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = activeOnly
            ? "SELECT * FROM Users WHERE IsActive=1 ORDER BY Id"
            : "SELECT * FROM Users ORDER BY Id";
        return ReadUsers(cmd);
    }

    public User? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        return ReadUsers(cmd).FirstOrDefault();
    }

    public User? GetByUsername(string username)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Username=$u";
        cmd.Parameters.AddWithValue("$u", username);
        return ReadUsers(cmd).FirstOrDefault();
    }

    public List<User> GetUsersWithFace()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE IsActive=1 AND FaceFeaturePath IS NOT NULL AND FaceFeaturePath<>''";
        return ReadUsers(cmd);
    }

    public int Insert(User u)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Users
(Username, PasswordHash, RealName, EmployeeNo, Role, DefaultShift, AvatarPath, FaceFeaturePath, IsActive, Department, CreatedAt)
VALUES ($u,$p,$r,$e,$role,$s,$a,$f,$active,$d,$c);
SELECT last_insert_rowid();";
        Bind(cmd, u);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(User u)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE Users SET
Username=$u, PasswordHash=$p, RealName=$r, EmployeeNo=$e, Role=$role, DefaultShift=$s,
AvatarPath=$a, FaceFeaturePath=$f, IsActive=$active, Department=$d
WHERE Id=$id";
        Bind(cmd, u);
        cmd.Parameters.AddWithValue("$id", u.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Users WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateFace(int userId, string? avatarPath, string? facePath)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Users SET AvatarPath=$a, FaceFeaturePath=$f WHERE Id=$id";
        cmd.Parameters.AddWithValue("$a", (object?)avatarPath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$f", (object?)facePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", userId);
        cmd.ExecuteNonQuery();
    }

    private static void Bind(SqliteCommand cmd, User u)
    {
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
    }

    private static List<User> ReadUsers(SqliteCommand cmd)
    {
        var list = new List<User>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                RealName = reader.GetString(reader.GetOrdinal("RealName")),
                EmployeeNo = reader.GetString(reader.GetOrdinal("EmployeeNo")),
                Role = (UserRole)reader.GetInt32(reader.GetOrdinal("Role")),
                DefaultShift = (ShiftType)reader.GetInt32(reader.GetOrdinal("DefaultShift")),
                AvatarPath = reader.IsDBNull(reader.GetOrdinal("AvatarPath")) ? null : reader.GetString(reader.GetOrdinal("AvatarPath")),
                FaceFeaturePath = reader.IsDBNull(reader.GetOrdinal("FaceFeaturePath")) ? null : reader.GetString(reader.GetOrdinal("FaceFeaturePath")),
                IsActive = reader.GetInt32(reader.GetOrdinal("IsActive")) == 1,
                Department = reader.IsDBNull(reader.GetOrdinal("Department")) ? "" : reader.GetString(reader.GetOrdinal("Department")),
                CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt")))
            });
        }
        return list;
    }
}

public class AttendanceRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public int Insert(AttendanceRecord r)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO AttendanceRecords(UserId, Shift, PunchType, PunchTime, Remark)
VALUES ($u,$s,$p,$t,$r); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$u", r.UserId);
        cmd.Parameters.AddWithValue("$s", (int)r.Shift);
        cmd.Parameters.AddWithValue("$p", (int)r.PunchType);
        cmd.Parameters.AddWithValue("$t", r.PunchTime.ToString("O"));
        cmd.Parameters.AddWithValue("$r", r.Remark);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(AttendanceRecord r)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE AttendanceRecords SET UserId=$u, Shift=$s, PunchType=$p, PunchTime=$t, Remark=$r WHERE Id=$id";
        cmd.Parameters.AddWithValue("$u", r.UserId);
        cmd.Parameters.AddWithValue("$s", (int)r.Shift);
        cmd.Parameters.AddWithValue("$p", (int)r.PunchType);
        cmd.Parameters.AddWithValue("$t", r.PunchTime.ToString("O"));
        cmd.Parameters.AddWithValue("$r", r.Remark);
        cmd.Parameters.AddWithValue("$id", r.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM AttendanceRecords WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<AttendanceRecord> Query(DateTime? from = null, DateTime? to = null, int? userId = null, ShiftType? shift = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        var sql = @"SELECT a.*, u.Username, u.RealName FROM AttendanceRecords a
JOIN Users u ON a.UserId=u.Id WHERE 1=1";
        if (from.HasValue)
        {
            sql += " AND a.PunchTime >= $from";
            cmd.Parameters.AddWithValue("$from", from.Value.ToString("O"));
        }
        if (to.HasValue)
        {
            sql += " AND a.PunchTime <= $to";
            cmd.Parameters.AddWithValue("$to", to.Value.ToString("O"));
        }
        if (userId.HasValue)
        {
            sql += " AND a.UserId=$uid";
            cmd.Parameters.AddWithValue("$uid", userId.Value);
        }
        if (shift.HasValue)
        {
            sql += " AND a.Shift=$shift";
            cmd.Parameters.AddWithValue("$shift", (int)shift.Value);
        }
        sql += " ORDER BY a.PunchTime DESC";
        cmd.CommandText = sql;

        var list = new List<AttendanceRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new AttendanceRecord
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                RealName = reader.GetString(reader.GetOrdinal("RealName")),
                Shift = (ShiftType)reader.GetInt32(reader.GetOrdinal("Shift")),
                PunchType = (PunchType)reader.GetInt32(reader.GetOrdinal("PunchType")),
                PunchTime = DateTime.Parse(reader.GetString(reader.GetOrdinal("PunchTime"))),
                Remark = reader.IsDBNull(reader.GetOrdinal("Remark")) ? "" : reader.GetString(reader.GetOrdinal("Remark"))
            });
        }
        return list;
    }

    public AttendanceRecord? GetLatestToday(int userId, PunchType type)
    {
        var today = DateTime.Today;
        var list = Query(today, today.AddDays(1).AddTicks(-1), userId);
        return list.FirstOrDefault(x => x.PunchType == type);
    }
}

public class LogRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public void Insert(OperationLog log)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO OperationLogs(UserId, Username, Action, Module, Detail, CreatedAt, LogDate)
VALUES ($uid,$u,$a,$m,$d,$c,$ld)";
        cmd.Parameters.AddWithValue("$uid", (object?)log.UserId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$u", log.Username);
        cmd.Parameters.AddWithValue("$a", log.Action);
        cmd.Parameters.AddWithValue("$m", log.Module);
        cmd.Parameters.AddWithValue("$d", log.Detail);
        cmd.Parameters.AddWithValue("$c", log.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$ld", log.LogDate);
        cmd.ExecuteNonQuery();
    }

    public List<OperationLog> Query(string? logDate = null, string? username = null, string? module = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        var sql = "SELECT * FROM OperationLogs WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(logDate))
        {
            sql += " AND LogDate=$ld";
            cmd.Parameters.AddWithValue("$ld", logDate);
        }
        if (!string.IsNullOrWhiteSpace(username))
        {
            sql += " AND Username LIKE $u";
            cmd.Parameters.AddWithValue("$u", "%" + username + "%");
        }
        if (!string.IsNullOrWhiteSpace(module))
        {
            sql += " AND Module=$m";
            cmd.Parameters.AddWithValue("$m", module);
        }
        sql += " ORDER BY CreatedAt DESC LIMIT 5000";
        cmd.CommandText = sql;

        var list = new List<OperationLog>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new OperationLog
            {
                Id = reader.GetInt64(reader.GetOrdinal("Id")),
                UserId = reader.IsDBNull(reader.GetOrdinal("UserId")) ? null : reader.GetInt32(reader.GetOrdinal("UserId")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                Action = reader.GetString(reader.GetOrdinal("Action")),
                Module = reader.GetString(reader.GetOrdinal("Module")),
                Detail = reader.IsDBNull(reader.GetOrdinal("Detail")) ? "" : reader.GetString(reader.GetOrdinal("Detail")),
                CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt"))),
                LogDate = reader.GetString(reader.GetOrdinal("LogDate"))
            });
        }
        return list;
    }

    public List<string> GetLogDates()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT LogDate FROM OperationLogs ORDER BY LogDate DESC";
        var list = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(reader.GetString(0));
        return list;
    }
}

public class CustomPageRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public List<CustomPage> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM CustomPages ORDER BY Id";
        var list = new List<CustomPage>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new CustomPage
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? "" : reader.GetString(reader.GetOrdinal("Description")),
                FeatureKey = reader.GetString(reader.GetOrdinal("FeatureKey")),
                ConfigJson = reader.IsDBNull(reader.GetOrdinal("ConfigJson")) ? "{}" : reader.GetString(reader.GetOrdinal("ConfigJson")),
                IsEnabled = reader.GetInt32(reader.GetOrdinal("IsEnabled")) == 1,
                CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt")))
            });
        }
        return list;
    }

    public int Insert(CustomPage page)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO CustomPages(Title, Description, FeatureKey, ConfigJson, IsEnabled, CreatedAt)
VALUES ($t,$d,$f,$c,$e,$ct); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", page.Title);
        cmd.Parameters.AddWithValue("$d", page.Description);
        cmd.Parameters.AddWithValue("$f", page.FeatureKey);
        cmd.Parameters.AddWithValue("$c", page.ConfigJson);
        cmd.Parameters.AddWithValue("$e", page.IsEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("$ct", page.CreatedAt.ToString("O"));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(CustomPage page)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE CustomPages SET Title=$t, Description=$d, FeatureKey=$f, ConfigJson=$c, IsEnabled=$e WHERE Id=$id";
        cmd.Parameters.AddWithValue("$t", page.Title);
        cmd.Parameters.AddWithValue("$d", page.Description);
        cmd.Parameters.AddWithValue("$f", page.FeatureKey);
        cmd.Parameters.AddWithValue("$c", page.ConfigJson);
        cmd.Parameters.AddWithValue("$e", page.IsEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", page.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM CustomPages WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}

public class ShiftRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public List<ShiftSetting> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM ShiftSettings ORDER BY Shift";
        var list = new List<ShiftSetting>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new ShiftSetting
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Shift = (ShiftType)reader.GetInt32(reader.GetOrdinal("Shift")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                StartTime = TimeSpan.Parse(reader.GetString(reader.GetOrdinal("StartTime"))),
                EndTime = TimeSpan.Parse(reader.GetString(reader.GetOrdinal("EndTime"))),
                LateMinutes = reader.GetInt32(reader.GetOrdinal("LateMinutes"))
            });
        }
        return list;
    }

    public void Update(ShiftSetting s)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE ShiftSettings SET Name=$n, StartTime=$st, EndTime=$et, LateMinutes=$lm WHERE Id=$id";
        cmd.Parameters.AddWithValue("$n", s.Name);
        cmd.Parameters.AddWithValue("$st", s.StartTime.ToString(@"hh\:mm\:ss"));
        cmd.Parameters.AddWithValue("$et", s.EndTime.ToString(@"hh\:mm\:ss"));
        cmd.Parameters.AddWithValue("$lm", s.LateMinutes);
        cmd.Parameters.AddWithValue("$id", s.Id);
        cmd.ExecuteNonQuery();
    }
}

public class MachineRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public List<Machine> Query(string? keyword = null, string? workshop = null, MachineStatus? status = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        var sql = "SELECT * FROM Machines WHERE IsActive=1";
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sql += " AND (Code LIKE $k OR Name LIKE $k OR Location LIKE $k)";
            cmd.Parameters.AddWithValue("$k", "%" + keyword.Trim() + "%");
        }
        if (!string.IsNullOrWhiteSpace(workshop) && workshop != "全部")
        {
            sql += " AND Workshop=$w";
            cmd.Parameters.AddWithValue("$w", workshop);
        }
        if (status.HasValue)
        {
            sql += " AND Status=$s";
            cmd.Parameters.AddWithValue("$s", (int)status.Value);
        }
        sql += " ORDER BY Code";
        cmd.CommandText = sql;
        return ReadMachines(cmd);
    }

    public Machine? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Machines WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        return ReadMachines(cmd).FirstOrDefault();
    }

    public List<string> GetWorkshops()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT Workshop FROM Machines WHERE Workshop<>'' ORDER BY Workshop";
        var list = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(reader.GetString(0));
        return list;
    }

    public int Insert(Machine m)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Machines
(Code, Name, Workshop, MachineType, Location, Status, Manufacturer, PurchaseDate, LastMaintenanceAt, Remark, IsActive, CreatedAt)
VALUES ($c,$n,$w,$t,$l,$s,$m,$p,$lm,$r,$a,$ct); SELECT last_insert_rowid();";
        Bind(cmd, m);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(Machine m)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE Machines SET Code=$c, Name=$n, Workshop=$w, MachineType=$t, Location=$l,
Status=$s, Manufacturer=$m, PurchaseDate=$p, LastMaintenanceAt=$lm, Remark=$r, IsActive=$a WHERE Id=$id";
        Bind(cmd, m);
        cmd.Parameters.AddWithValue("$id", m.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Machines SET IsActive=0 WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateStatus(int id, MachineStatus status)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Machines SET Status=$s WHERE Id=$id";
        cmd.Parameters.AddWithValue("$s", (int)status);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public Dictionary<string, int> GetStatusCounts()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Status, COUNT(1) FROM Machines WHERE IsActive=1 GROUP BY Status";
        var dict = new Dictionary<string, int>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var status = (MachineStatus)reader.GetInt32(0);
            var name = status switch
            {
                MachineStatus.Running => "运行中",
                MachineStatus.Idle => "空闲",
                MachineStatus.Maintenance => "保养中",
                MachineStatus.Fault => "故障",
                MachineStatus.Offline => "停用",
                _ => "未知"
            };
            dict[name] = reader.GetInt32(1);
        }
        return dict;
    }

    private static void Bind(SqliteCommand cmd, Machine m)
    {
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
        cmd.Parameters.AddWithValue("$a", m.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("$ct", m.CreatedAt.ToString("O"));
    }

    private static List<Machine> ReadMachines(SqliteCommand cmd)
    {
        var list = new List<Machine>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Machine
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Code = reader.GetString(reader.GetOrdinal("Code")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Workshop = reader.IsDBNull(reader.GetOrdinal("Workshop")) ? "" : reader.GetString(reader.GetOrdinal("Workshop")),
                MachineType = reader.IsDBNull(reader.GetOrdinal("MachineType")) ? "" : reader.GetString(reader.GetOrdinal("MachineType")),
                Location = reader.IsDBNull(reader.GetOrdinal("Location")) ? "" : reader.GetString(reader.GetOrdinal("Location")),
                Status = (MachineStatus)reader.GetInt32(reader.GetOrdinal("Status")),
                Manufacturer = reader.IsDBNull(reader.GetOrdinal("Manufacturer")) ? "" : reader.GetString(reader.GetOrdinal("Manufacturer")),
                PurchaseDate = reader.IsDBNull(reader.GetOrdinal("PurchaseDate")) ? null : DateTime.Parse(reader.GetString(reader.GetOrdinal("PurchaseDate"))),
                LastMaintenanceAt = reader.IsDBNull(reader.GetOrdinal("LastMaintenanceAt")) ? null : DateTime.Parse(reader.GetString(reader.GetOrdinal("LastMaintenanceAt"))),
                Remark = reader.IsDBNull(reader.GetOrdinal("Remark")) ? "" : reader.GetString(reader.GetOrdinal("Remark")),
                IsActive = reader.GetInt32(reader.GetOrdinal("IsActive")) == 1,
                CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt")))
            });
        }
        return list;
    }
}

public class MachineMaintenanceRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public int Insert(MachineMaintenance m)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO MachineMaintenances(MachineId, Maintainer, Content, MaintainedAt, Cost, Remark)
VALUES ($mid,$m,$c,$t,$cost,$r); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$mid", m.MachineId);
        cmd.Parameters.AddWithValue("$m", m.Maintainer);
        cmd.Parameters.AddWithValue("$c", m.Content);
        cmd.Parameters.AddWithValue("$t", m.MaintainedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$cost", (double)m.Cost);
        cmd.Parameters.AddWithValue("$r", m.Remark);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public List<MachineMaintenance> QueryByMachine(int machineId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT mm.*, m.Code, m.Name FROM MachineMaintenances mm
JOIN Machines m ON mm.MachineId=m.Id WHERE mm.MachineId=$id ORDER BY mm.MaintainedAt DESC";
        cmd.Parameters.AddWithValue("$id", machineId);
        return Read(cmd);
    }

    public List<MachineMaintenance> QueryRecent(int limit = 100)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT mm.*, m.Code, m.Name FROM MachineMaintenances mm
JOIN Machines m ON mm.MachineId=m.Id ORDER BY mm.MaintainedAt DESC LIMIT $lim";
        cmd.Parameters.AddWithValue("$lim", limit);
        return Read(cmd);
    }

    private static List<MachineMaintenance> Read(SqliteCommand cmd)
    {
        var list = new List<MachineMaintenance>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new MachineMaintenance
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                MachineId = reader.GetInt32(reader.GetOrdinal("MachineId")),
                MachineCode = reader.GetString(reader.GetOrdinal("Code")),
                MachineName = reader.GetString(reader.GetOrdinal("Name")),
                Maintainer = reader.GetString(reader.GetOrdinal("Maintainer")),
                Content = reader.GetString(reader.GetOrdinal("Content")),
                MaintainedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("MaintainedAt"))),
                Cost = Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("Cost"))),
                Remark = reader.IsDBNull(reader.GetOrdinal("Remark")) ? "" : reader.GetString(reader.GetOrdinal("Remark"))
            });
        }
        return list;
    }
}

public class MachineFaultRepository
{
    private readonly DatabaseManager _db = DatabaseManager.Instance;

    public int Insert(MachineFault f)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO MachineFaults
(MachineId, ReporterId, Description, Severity, Status, Handler, HandleResult, ReportedAt, HandledAt)
VALUES ($mid,$rid,$d,$sev,$st,$h,$hr,$ra,$ha); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$mid", f.MachineId);
        cmd.Parameters.AddWithValue("$rid", f.ReporterId);
        cmd.Parameters.AddWithValue("$d", f.Description);
        cmd.Parameters.AddWithValue("$sev", f.Severity);
        cmd.Parameters.AddWithValue("$st", f.Status);
        cmd.Parameters.AddWithValue("$h", f.Handler);
        cmd.Parameters.AddWithValue("$hr", f.HandleResult);
        cmd.Parameters.AddWithValue("$ra", f.ReportedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$ha", f.HandledAt?.ToString("O") ?? (object)DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(MachineFault f)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE MachineFaults SET Status=$st, Handler=$h, HandleResult=$hr, HandledAt=$ha WHERE Id=$id";
        cmd.Parameters.AddWithValue("$st", f.Status);
        cmd.Parameters.AddWithValue("$h", f.Handler);
        cmd.Parameters.AddWithValue("$hr", f.HandleResult);
        cmd.Parameters.AddWithValue("$ha", f.HandledAt?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$id", f.Id);
        cmd.ExecuteNonQuery();
    }

    public List<MachineFault> Query(string? status = null, int? machineId = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        var sql = @"SELECT f.*, m.Code, m.Name, u.RealName AS ReporterName FROM MachineFaults f
JOIN Machines m ON f.MachineId=m.Id
JOIN Users u ON f.ReporterId=u.Id WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(status) && status != "全部")
        {
            sql += " AND f.Status=$st";
            cmd.Parameters.AddWithValue("$st", status);
        }
        if (machineId.HasValue)
        {
            sql += " AND f.MachineId=$mid";
            cmd.Parameters.AddWithValue("$mid", machineId.Value);
        }
        sql += " ORDER BY f.ReportedAt DESC LIMIT 500";
        cmd.CommandText = sql;

        var list = new List<MachineFault>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new MachineFault
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                MachineId = reader.GetInt32(reader.GetOrdinal("MachineId")),
                MachineCode = reader.GetString(reader.GetOrdinal("Code")),
                MachineName = reader.GetString(reader.GetOrdinal("Name")),
                ReporterId = reader.GetInt32(reader.GetOrdinal("ReporterId")),
                ReporterName = reader.GetString(reader.GetOrdinal("ReporterName")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                Severity = reader.GetString(reader.GetOrdinal("Severity")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Handler = reader.IsDBNull(reader.GetOrdinal("Handler")) ? "" : reader.GetString(reader.GetOrdinal("Handler")),
                HandleResult = reader.IsDBNull(reader.GetOrdinal("HandleResult")) ? "" : reader.GetString(reader.GetOrdinal("HandleResult")),
                ReportedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("ReportedAt"))),
                HandledAt = reader.IsDBNull(reader.GetOrdinal("HandledAt")) ? null : DateTime.Parse(reader.GetString(reader.GetOrdinal("HandledAt")))
            });
        }
        return list;
    }
}
