using FactoryAttendance.Helpers;
using FactoryAttendance.Services;

namespace FactoryAttendance.Forms;

public class LoginForm : Form
{
    private readonly TextBox _txtUser = new();
    private readonly TextBox _txtPwd = new();
    private readonly PictureBox _picCamera = new();
    private readonly Label _lblFaceStatus = new();
    private readonly AuthService _auth = new();
    private FaceService? _face;
    private System.Windows.Forms.Timer? _cameraTimer;
    private bool _faceMode;

    public LoginForm()
    {
        Text = "工厂管理系统 - 登录";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(860, 520);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Microsoft YaHei UI", 10F);
        BuildUi();
        FormClosed += (_, _) => CleanupCamera();
    }

    private void BuildUi()
    {
        var left = new Panel
        {
            Dock = DockStyle.Left,
            Width = 420,
            BackColor = Color.FromArgb(21, 101, 192),
            Padding = new Padding(36)
        };
        var title = new Label
        {
            Text = "工厂管理系统",
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 22F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(36, 60)
        };
        var sub = new Label
        {
            Text = "机器管理 · 白班/夜班打卡 · 刷脸登录\n权限分级 · 数据统计 · 操作日志",
            ForeColor = Color.FromArgb(200, 220, 255),
            Font = new Font("Microsoft YaHei UI", 11F),
            AutoSize = true,
            Location = new Point(36, 120)
        };
        var tip = new Label
        {
            Text = "默认账号\nadmin / admin123  （超级管理员）\nmanager / manager123  （车间主管）\nemp01 / 123456  （普通员工）",
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 9F),
            AutoSize = true,
            Location = new Point(36, 260)
        };
        left.Controls.AddRange(new Control[] { title, sub, tip });

        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(40, 30, 40, 30) };

        var lblMode = new Label { Text = "账号登录", Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold), AutoSize = true, Location = new Point(40, 30) };

        var lblUser = new Label { Text = "用户名", AutoSize = true, Location = new Point(40, 90) };
        _txtUser.Location = new Point(40, 115);
        _txtUser.Width = 320;
        _txtUser.Text = "admin";

        var lblPwd = new Label { Text = "密码", AutoSize = true, Location = new Point(40, 160) };
        _txtPwd.Location = new Point(40, 185);
        _txtPwd.Width = 320;
        _txtPwd.UseSystemPasswordChar = true;
        _txtPwd.Text = "admin123";

        var btnLogin = new Button { Text = "登 录", Location = new Point(40, 240), Width = 150, Height = 40 };
        var btnFace = new Button { Text = "刷脸登录", Location = new Point(210, 240), Width = 150, Height = 40 };
        UiHelper.StylePrimaryButton(btnLogin);
        UiHelper.StyleSecondaryButton(btnFace);
        btnLogin.Click += (_, _) => DoPasswordLogin();
        btnFace.Click += (_, _) => ToggleFaceMode();
        AcceptButton = btnLogin;

        _picCamera.Location = new Point(40, 300);
        _picCamera.Size = new Size(320, 180);
        _picCamera.BorderStyle = BorderStyle.FixedSingle;
        _picCamera.SizeMode = PictureBoxSizeMode.Zoom;
        _picCamera.BackColor = Color.Black;
        _picCamera.Visible = false;

        _lblFaceStatus.Location = new Point(40, 485);
        _lblFaceStatus.AutoSize = true;
        _lblFaceStatus.ForeColor = Color.FromArgb(25, 118, 210);
        _lblFaceStatus.Visible = false;

        var btnCaptureLogin = new Button { Text = "识别并登录", Location = new Point(40, 450), Width = 150, Height = 32, Visible = false };
        UiHelper.StylePrimaryButton(btnCaptureLogin);
        btnCaptureLogin.Name = "btnCaptureLogin";
        btnCaptureLogin.Click += (_, _) => DoFaceLogin();

        right.Controls.AddRange(new Control[]
        {
            lblMode, lblUser, _txtUser, lblPwd, _txtPwd, btnLogin, btnFace, _picCamera, btnCaptureLogin, _lblFaceStatus
        });
        Controls.Add(right);
        Controls.Add(left);

        // store mode label for toggle
        lblMode.Name = "lblMode";
    }

    private void DoPasswordLogin()
    {
        var (ok, msg, _) = _auth.Login(_txtUser.Text, _txtPwd.Text);
        if (!ok)
        {
            UiHelper.Warn(msg);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ToggleFaceMode()
    {
        _faceMode = !_faceMode;
        var lblMode = Controls.Find("lblMode", true).FirstOrDefault();
        var btnCapture = Controls.Find("btnCaptureLogin", true).FirstOrDefault();
        if (lblMode != null) lblMode.Text = _faceMode ? "刷脸登录" : "账号登录";
        _picCamera.Visible = _faceMode;
        _lblFaceStatus.Visible = _faceMode;
        if (btnCapture != null) btnCapture.Visible = _faceMode;

        if (_faceMode)
            StartCamera();
        else
            CleanupCamera();
    }

    private void StartCamera()
    {
        CleanupCamera();
        _face = new FaceService();
        if (!_face.OpenCamera())
        {
            _lblFaceStatus.Text = "无法打开摄像头，请检查设备";
            UiHelper.Warn("无法打开摄像头");
            return;
        }
        _lblFaceStatus.Text = "摄像头已开启，请正对镜头后点击“识别并登录”";
        _cameraTimer = new System.Windows.Forms.Timer { Interval = 80 };
        _cameraTimer.Tick += (_, _) =>
        {
            var bmp = _face?.CaptureFrame();
            if (bmp == null) return;
            var old = _picCamera.Image;
            _picCamera.Image = bmp;
            old?.Dispose();
        };
        _cameraTimer.Start();
    }

    private void DoFaceLogin()
    {
        if (_face == null || !_face.IsCameraOpen)
        {
            UiHelper.Warn("请先开启摄像头");
            return;
        }
        using var frame = _face.CaptureRawFrame();
        if (frame == null)
        {
            UiHelper.Warn("采集画面失败");
            return;
        }
        var (ok, msg, user, _) = _face.Recognize(frame);
        _lblFaceStatus.Text = msg;
        if (!ok || user == null)
        {
            UiHelper.Warn(msg);
            return;
        }
        var result = _auth.LoginByFace(user);
        if (!result.ok)
        {
            UiHelper.Warn(result.message);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private void CleanupCamera()
    {
        _cameraTimer?.Stop();
        _cameraTimer?.Dispose();
        _cameraTimer = null;
        _face?.Dispose();
        _face = null;
        var old = _picCamera.Image;
        _picCamera.Image = null;
        old?.Dispose();
    }
}
