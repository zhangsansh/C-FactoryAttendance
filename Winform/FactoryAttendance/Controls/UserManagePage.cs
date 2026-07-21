using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using FactoryAttendance.Services;

namespace FactoryAttendance.Controls;

public class UserManagePage : UserControl
{
    private readonly DataGridView _grid = new();
    private readonly UserRepository _repo = new();
    private readonly FaceService _face = new();
    private System.Windows.Forms.Timer? _camTimer;
    private PictureBox? _picPreview;

    public UserManagePage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);
        BuildUi();
        Load += (_, _) => Reload();
        Disposed += (_, _) =>
        {
            _camTimer?.Stop();
            _camTimer?.Dispose();
            _face.Dispose();
        };
    }

    private void BuildUi()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false };
        var btnAdd = new Button { Text = "新增", Width = 90, Height = 34 };
        var btnEdit = new Button { Text = "编辑", Width = 90, Height = 34 };
        var btnDel = new Button { Text = "删除", Width = 90, Height = 34 };
        var btnFace = new Button { Text = "采集头像/人脸", Width = 130, Height = 34 };
        var btnRefresh = new Button { Text = "刷新", Width = 90, Height = 34 };
        foreach (var b in new[] { btnAdd, btnEdit, btnDel, btnFace, btnRefresh })
        {
            UiHelper.StylePrimaryButton(b);
            b.Margin = new Padding(0, 4, 8, 0);
            top.Controls.Add(b);
        }
        UiHelper.StyleSecondaryButton(btnDel);
        btnAdd.Click += (_, _) => EditUser(null);
        btnEdit.Click += (_, _) =>
        {
            if (_grid.CurrentRow?.DataBoundItem is User u) EditUser(u);
        };
        btnDel.Click += (_, _) => DeleteUser();
        btnFace.Click += (_, _) => CaptureFace();
        btnRefresh.Click += (_, _) => Reload();

        UiHelper.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(top);
    }

    private void Reload()
    {
        _grid.DataSource = null;
        var list = _repo.GetAll();
        _grid.DataSource = list.Select(u => new
        {
            u.Id,
            用户名 = u.Username,
            姓名 = u.RealName,
            工号 = u.EmployeeNo,
            角色 = u.RoleName,
            班次 = u.ShiftName,
            部门 = u.Department,
            启用 = u.IsActive ? "是" : "否",
            已录人脸 = string.IsNullOrEmpty(u.FaceFeaturePath) ? "否" : "是"
        }).ToList();
        _grid.Tag = list;
        LogService.Instance.Write("用户管理", "查询用户列表", $"数量={list.Count}");
    }

    private User? SelectedUser()
    {
        if (_grid.CurrentRow == null || _grid.Tag is not List<User> list) return null;
        var idObj = _grid.CurrentRow.Cells["Id"].Value;
        if (idObj == null) return null;
        var id = Convert.ToInt32(idObj);
        return list.FirstOrDefault(x => x.Id == id);
    }

    private void EditUser(User? existing)
    {
        using var dlg = new Form
        {
            Text = existing == null ? "新增用户" : "编辑用户",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(420, 420),
            MaximizeBox = false,
            MinimizeBox = false
        };
        string[] labels = ["用户名", "密码", "姓名", "工号", "部门"];
        var boxes = new TextBox[5];
        for (int i = 0; i < 5; i++)
        {
            dlg.Controls.Add(new Label { Text = labels[i], Location = new Point(30, 20 + i * 45), AutoSize = true });
            boxes[i] = new TextBox { Location = new Point(110, 16 + i * 45), Width = 250 };
            dlg.Controls.Add(boxes[i]);
        }
        if (existing != null)
        {
            boxes[0].Text = existing.Username;
            boxes[1].PlaceholderText = "留空则不修改密码";
            boxes[2].Text = existing.RealName;
            boxes[3].Text = existing.EmployeeNo;
            boxes[4].Text = existing.Department;
        }
        else boxes[1].Text = "123456";

        dlg.Controls.Add(new Label { Text = "角色", Location = new Point(30, 250), AutoSize = true });
        var cmbRole = new ComboBox { Location = new Point(110, 246), Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbRole.Items.AddRange(new object[] { "超级管理员", "车间主管", "普通员工" });
        cmbRole.SelectedIndex = existing == null ? 2 : (int)existing.Role - 1;
        dlg.Controls.Add(cmbRole);

        dlg.Controls.Add(new Label { Text = "班次", Location = new Point(30, 295), AutoSize = true });
        var cmbShift = new ComboBox { Location = new Point(110, 291), Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbShift.Items.AddRange(new object[] { "白班", "夜班" });
        cmbShift.SelectedIndex = existing?.DefaultShift == ShiftType.Night ? 1 : 0;
        dlg.Controls.Add(cmbShift);

        var chkActive = new CheckBox { Text = "启用", Location = new Point(110, 335), Checked = existing?.IsActive ?? true };
        dlg.Controls.Add(chkActive);

        var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(200, 370), Width = 80 };
        var btnCancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(290, 370), Width = 80 };
        dlg.Controls.AddRange(new Control[] { btnOk, btnCancel });
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (string.IsNullOrWhiteSpace(boxes[0].Text) || string.IsNullOrWhiteSpace(boxes[2].Text) || string.IsNullOrWhiteSpace(boxes[3].Text))
        {
            UiHelper.Warn("用户名、姓名、工号不能为空");
            return;
        }

        try
        {
            if (existing == null)
            {
                var u = new User
                {
                    Username = boxes[0].Text.Trim(),
                    PasswordHash = SecurityHelper.HashPassword(string.IsNullOrWhiteSpace(boxes[1].Text) ? "123456" : boxes[1].Text),
                    RealName = boxes[2].Text.Trim(),
                    EmployeeNo = boxes[3].Text.Trim(),
                    Department = boxes[4].Text.Trim(),
                    Role = (UserRole)(cmbRole.SelectedIndex + 1),
                    DefaultShift = cmbShift.SelectedIndex == 0 ? ShiftType.Day : ShiftType.Night,
                    IsActive = chkActive.Checked,
                    CreatedAt = DateTime.Now
                };
                _repo.Insert(u);
                LogService.Instance.Write("用户管理", "新增用户", u.Username);
            }
            else
            {
                existing.Username = boxes[0].Text.Trim();
                if (!string.IsNullOrWhiteSpace(boxes[1].Text))
                    existing.PasswordHash = SecurityHelper.HashPassword(boxes[1].Text);
                existing.RealName = boxes[2].Text.Trim();
                existing.EmployeeNo = boxes[3].Text.Trim();
                existing.Department = boxes[4].Text.Trim();
                existing.Role = (UserRole)(cmbRole.SelectedIndex + 1);
                existing.DefaultShift = cmbShift.SelectedIndex == 0 ? ShiftType.Day : ShiftType.Night;
                existing.IsActive = chkActive.Checked;
                _repo.Update(existing);
                LogService.Instance.Write("用户管理", "编辑用户", existing.Username);
            }
            Reload();
            UiHelper.Info("保存成功");
        }
        catch (Exception ex)
        {
            UiHelper.Error("保存失败: " + ex.Message);
        }
    }

    private void DeleteUser()
    {
        var u = SelectedUser();
        if (u == null) return;
        if (u.Username == "admin")
        {
            UiHelper.Warn("不能删除内置管理员");
            return;
        }
        if (UiHelper.Confirm($"确认删除用户 {u.RealName}？") != DialogResult.Yes) return;
        _repo.Delete(u.Id);
        LogService.Instance.Write("用户管理", "删除用户", u.Username);
        Reload();
    }

    private void CaptureFace()
    {
        var u = SelectedUser();
        if (u == null)
        {
            UiHelper.Warn("请先选择用户");
            return;
        }

        using var dlg = new Form
        {
            Text = $"采集人脸 - {u.RealName}",
            ClientSize = new Size(640, 560),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false
        };
        _picPreview = new PictureBox
        {
            Dock = DockStyle.Top,
            Height = 480,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Black
        };
        var btnShot = new Button { Text = "拍照保存", Width = 120, Height = 36, Location = new Point(250, 500) };
        UiHelper.StylePrimaryButton(btnShot);
        dlg.Controls.Add(btnShot);
        dlg.Controls.Add(_picPreview);

        if (!_face.OpenCamera())
        {
            UiHelper.Warn("无法打开摄像头");
            return;
        }
        _camTimer = new System.Windows.Forms.Timer { Interval = 80 };
        _camTimer.Tick += (_, _) =>
        {
            var bmp = _face.CaptureFrame();
            if (bmp == null || _picPreview == null) return;
            var old = _picPreview.Image;
            _picPreview.Image = bmp;
            old?.Dispose();
        };
        _camTimer.Start();

        btnShot.Click += (_, _) =>
        {
            using var frame = _face.CaptureRawFrame();
            if (frame == null) return;
            var (ok, msg, _, _) = _face.SaveUserFace(u.Id, frame);
            if (ok)
            {
                UiHelper.Info(msg);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            else UiHelper.Warn(msg);
        };

        dlg.FormClosed += (_, _) =>
        {
            _camTimer?.Stop();
            _camTimer?.Dispose();
            _camTimer = null;
            _face.CloseCamera();
        };
        dlg.ShowDialog(this);
        Reload();
    }
}
