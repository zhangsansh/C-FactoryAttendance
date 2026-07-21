using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;

namespace FactoryAttendance.Services;

public class MachineService
{
    private readonly MachineRepository _machines = new();
    private readonly MachineMaintenanceRepository _maintenances = new();
    private readonly MachineFaultRepository _faults = new();

    public List<Machine> Query(string? keyword = null, string? workshop = null, MachineStatus? status = null) =>
        _machines.Query(keyword, workshop, status);

    public List<string> GetWorkshops() => _machines.GetWorkshops();

    public Dictionary<string, int> GetStatusCounts() => _machines.GetStatusCounts();

    public Machine? GetById(int id) => _machines.GetById(id);

    public (bool ok, string message) Create(Machine m)
    {
        if (!AppSession.HasPermission(Permissions.MachineCreate))
            return (false, "无权限：仅超级管理员可新增机器");
        if (string.IsNullOrWhiteSpace(m.Code) || string.IsNullOrWhiteSpace(m.Name))
            return (false, "机器编号与名称不能为空");
        try
        {
            m.CreatedAt = DateTime.Now;
            m.Id = _machines.Insert(m);
            LogService.Instance.Write("机器管理", "新增机器", $"{m.Code} {m.Name}");
            return (true, "新增成功");
        }
        catch (Exception ex)
        {
            return (false, "新增失败：" + ex.Message);
        }
    }

    public (bool ok, string message) Update(Machine m)
    {
        if (!AppSession.HasPermission(Permissions.MachineEdit))
            return (false, "无权限：不可编辑机器信息");
        try
        {
            _machines.Update(m);
            LogService.Instance.Write("机器管理", "编辑机器", $"{m.Code} {m.Name}");
            return (true, "保存成功");
        }
        catch (Exception ex)
        {
            return (false, "保存失败：" + ex.Message);
        }
    }

    public (bool ok, string message) Delete(int id)
    {
        if (!AppSession.HasPermission(Permissions.MachineDelete))
            return (false, "无权限：仅超级管理员可删除机器");
        var m = _machines.GetById(id);
        if (m == null) return (false, "机器不存在");
        _machines.Delete(id);
        LogService.Instance.Write("机器管理", "删除机器", $"{m.Code} {m.Name}");
        return (true, "已删除（软删除）");
    }

    public (bool ok, string message) ChangeStatus(int id, MachineStatus status)
    {
        if (!AppSession.HasPermission(Permissions.MachineStatus))
            return (false, "无权限：不可变更机器状态");
        var m = _machines.GetById(id);
        if (m == null) return (false, "机器不存在");
        _machines.UpdateStatus(id, status);
        var newName = new Machine { Status = status }.StatusName;
        LogService.Instance.Write("机器管理", "变更状态", $"{m.Code}: {m.StatusName} -> {newName}");
        return (true, "状态已更新");
    }

    public (bool ok, string message) AddMaintenance(MachineMaintenance record)
    {
        if (!AppSession.HasPermission(Permissions.MachineMaintenance))
            return (false, "无权限：不可登记保养记录");
        _maintenances.Insert(record);
        var machine = _machines.GetById(record.MachineId);
        if (machine != null)
        {
            machine.LastMaintenanceAt = record.MaintainedAt;
            if (machine.Status == MachineStatus.Maintenance)
                machine.Status = MachineStatus.Idle;
            _machines.Update(machine);
        }
        LogService.Instance.Write("机器管理", "登记保养", $"MachineId={record.MachineId}, {record.Content}");
        return (true, "保养记录已保存");
    }

    public List<MachineMaintenance> GetMaintenances(int? machineId = null) =>
        machineId.HasValue ? _maintenances.QueryByMachine(machineId.Value) : _maintenances.QueryRecent();

    public (bool ok, string message) ReportFault(MachineFault fault)
    {
        if (!AppSession.HasPermission(Permissions.MachineFaultReport))
            return (false, "无权限：不可上报故障");
        if (AppSession.CurrentUser == null) return (false, "未登录");
        fault.ReporterId = AppSession.CurrentUser.Id;
        fault.ReportedAt = DateTime.Now;
        fault.Status = "待处理";
        _faults.Insert(fault);
        _machines.UpdateStatus(fault.MachineId, MachineStatus.Fault);
        LogService.Instance.Write("机器管理", "上报故障",
            $"MachineId={fault.MachineId}, 严重度={fault.Severity}, {fault.Description}");
        return (true, "故障已上报，机器状态已标记为故障");
    }

    public (bool ok, string message) HandleFault(MachineFault fault)
    {
        if (!AppSession.HasPermission(Permissions.MachineFaultHandle))
            return (false, "无权限：不可处理故障工单");
        fault.HandledAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(fault.Handler) && AppSession.CurrentUser != null)
            fault.Handler = AppSession.CurrentUser.RealName;
        _faults.Update(fault);
        if (fault.Status == "已完成")
            _machines.UpdateStatus(fault.MachineId, MachineStatus.Idle);
        LogService.Instance.Write("机器管理", "处理故障",
            $"FaultId={fault.Id}, 状态={fault.Status}, 结果={fault.HandleResult}");
        return (true, "故障工单已更新");
    }

    public List<MachineFault> GetFaults(string? status = null, int? machineId = null) =>
        _faults.Query(status, machineId);
}
