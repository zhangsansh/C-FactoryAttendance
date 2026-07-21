using System.Data;
using ClosedXML.Excel;
using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using Microsoft.Data.Sqlite;

namespace FactoryAttendance.Services;

public class ExportImportService
{
    public void ExportUsersToExcel(string path)
    {
        var users = new UserRepository().GetAll();
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("用户");
        ws.Cell(1, 1).Value = "Id";
        ws.Cell(1, 2).Value = "用户名";
        ws.Cell(1, 3).Value = "姓名";
        ws.Cell(1, 4).Value = "工号";
        ws.Cell(1, 5).Value = "角色";
        ws.Cell(1, 6).Value = "默认班次";
        ws.Cell(1, 7).Value = "部门";
        ws.Cell(1, 8).Value = "启用";
        ws.Cell(1, 9).Value = "创建时间";
        int row = 2;
        foreach (var u in users)
        {
            ws.Cell(row, 1).Value = u.Id;
            ws.Cell(row, 2).Value = u.Username;
            ws.Cell(row, 3).Value = u.RealName;
            ws.Cell(row, 4).Value = u.EmployeeNo;
            ws.Cell(row, 5).Value = u.RoleName;
            ws.Cell(row, 6).Value = u.ShiftName;
            ws.Cell(row, 7).Value = u.Department;
            ws.Cell(row, 8).Value = u.IsActive ? "是" : "否";
            ws.Cell(row, 9).Value = u.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
            row++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
        LogService.Instance.Write("导入导出", "导出用户表", path);
    }

    public void ExportMachinesToExcel(string path, IEnumerable<Machine>? machines = null)
    {
        var list = (machines ?? new MachineRepository().Query()).ToList();
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("机器台账");
        string[] headers = ["Id", "编号", "名称", "车间", "类型", "位置", "状态", "厂商", "购置日期", "最近保养", "备注"];
        for (int i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];
        int row = 2;
        foreach (var m in list)
        {
            ws.Cell(row, 1).Value = m.Id;
            ws.Cell(row, 2).Value = m.Code;
            ws.Cell(row, 3).Value = m.Name;
            ws.Cell(row, 4).Value = m.Workshop;
            ws.Cell(row, 5).Value = m.MachineType;
            ws.Cell(row, 6).Value = m.Location;
            ws.Cell(row, 7).Value = m.StatusName;
            ws.Cell(row, 8).Value = m.Manufacturer;
            ws.Cell(row, 9).Value = m.PurchaseDate?.ToString("yyyy-MM-dd") ?? "";
            ws.Cell(row, 10).Value = m.LastMaintenanceAt?.ToString("yyyy-MM-dd") ?? "";
            ws.Cell(row, 11).Value = m.Remark;
            row++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
        LogService.Instance.Write("导入导出", "导出机器台账", path);
    }

    public void ExportAttendanceToExcel(string path, DateTime? from = null, DateTime? to = null)
    {
        var records = new AttendanceRepository().Query(from, to);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("打卡记录");
        string[] headers = ["Id", "用户名", "姓名", "班次", "打卡类型", "打卡时间", "备注"];
        for (int i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];
        int row = 2;
        foreach (var r in records)
        {
            ws.Cell(row, 1).Value = r.Id;
            ws.Cell(row, 2).Value = r.Username;
            ws.Cell(row, 3).Value = r.RealName;
            ws.Cell(row, 4).Value = r.ShiftName;
            ws.Cell(row, 5).Value = r.PunchTypeName;
            ws.Cell(row, 6).Value = r.PunchTime.ToString("yyyy-MM-dd HH:mm:ss");
            ws.Cell(row, 7).Value = r.Remark;
            row++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
        LogService.Instance.Write("导入导出", "导出打卡表", path);
    }

    public void ExportLogsToExcel(string path, string? logDate = null)
    {
        var logs = new LogRepository().Query(logDate);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("操作日志");
        string[] headers = ["Id", "日期", "时间", "用户", "模块", "操作", "详情"];
        for (int i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];
        int row = 2;
        foreach (var l in logs)
        {
            ws.Cell(row, 1).Value = l.Id;
            ws.Cell(row, 2).Value = l.LogDate;
            ws.Cell(row, 3).Value = l.CreatedAt.ToString("HH:mm:ss");
            ws.Cell(row, 4).Value = l.Username;
            ws.Cell(row, 5).Value = l.Module;
            ws.Cell(row, 6).Value = l.Action;
            ws.Cell(row, 7).Value = l.Detail;
            row++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
        LogService.Instance.Write("导入导出", "导出日志表", path);
    }

    public int ImportAttendanceFromExcel(string path)
    {
        var users = new UserRepository().GetAll().ToDictionary(u => u.Username, StringComparer.OrdinalIgnoreCase);
        var repo = new AttendanceRepository();
        int count = 0;
        using var wb = new XLWorkbook(path);
        var ws = wb.Worksheets.First();
        var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? Enumerable.Empty<IXLRangeRow>();
        foreach (var row in rows)
        {
            var username = row.Cell(2).GetString().Trim();
            if (!users.TryGetValue(username, out var user))
                continue;

            var shiftName = row.Cell(4).GetString().Trim();
            var punchName = row.Cell(5).GetString().Trim();
            if (!DateTime.TryParse(row.Cell(6).GetString(), out var time))
                continue;

            var record = new AttendanceRecord
            {
                UserId = user.Id,
                Shift = shiftName.Contains("夜") ? ShiftType.Night : ShiftType.Day,
                PunchType = punchName.Contains("下班") ? PunchType.ClockOut : PunchType.ClockIn,
                PunchTime = time,
                Remark = row.Cell(7).GetString()
            };
            repo.Insert(record);
            count++;
        }
        LogService.Instance.Write("导入导出", "导入打卡表", $"文件={path}, 条数={count}");
        return count;
    }

    public DataTable QueryTable(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("SQL 不能为空");
        var trimmed = sql.TrimStart().ToUpperInvariant();
        if (!(trimmed.StartsWith("SELECT") || trimmed.StartsWith("PRAGMA") || trimmed.StartsWith("WITH")))
            throw new InvalidOperationException("仅允许执行查询类 SQL（SELECT/PRAGMA/WITH）");

        using var conn = DatabaseManager.Instance.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        LogService.Instance.Write("数据库", "执行查询", sql.Length > 200 ? sql[..200] + "..." : sql);
        return table;
    }

    public int ExecuteNonQuery(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("SQL 不能为空");

        using var conn = DatabaseManager.Instance.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var n = cmd.ExecuteNonQuery();
        LogService.Instance.Write("数据库", "执行非查询SQL", $"影响行数={n}; SQL={ (sql.Length > 120 ? sql[..120] + "..." : sql) }");
        return n;
    }

    public void ExportDataTable(DataTable table, string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("数据");
        for (int c = 0; c < table.Columns.Count; c++)
            ws.Cell(1, c + 1).Value = table.Columns[c].ColumnName;
        for (int r = 0; r < table.Rows.Count; r++)
        {
            for (int c = 0; c < table.Columns.Count; c++)
                ws.Cell(r + 2, c + 1).Value = table.Rows[r][c]?.ToString() ?? "";
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
        LogService.Instance.Write("导入导出", "导出数据表格", path);
    }

    public DataTable ImportDataTable(string path)
    {
        using var wb = new XLWorkbook(path);
        var ws = wb.Worksheets.First();
        var table = new DataTable();
        var first = true;
        foreach (var row in ws.RangeUsed()!.RowsUsed())
        {
            if (first)
            {
                foreach (var cell in row.Cells())
                    table.Columns.Add(cell.GetString());
                first = false;
                continue;
            }
            var dr = table.NewRow();
            for (int i = 0; i < table.Columns.Count; i++)
                dr[i] = row.Cell(i + 1).GetString();
            table.Rows.Add(dr);
        }
        LogService.Instance.Write("导入导出", "导入数据表格", path);
        return table;
    }
}
