using FactoryAttendance.Data;
using FactoryAttendance.Helpers;
using FactoryAttendance.Models;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace FactoryAttendance.Services;

/// <summary>
/// 摄像头采集 + 基于人脸区域直方图相似度的刷脸识别。
/// 使用 OpenCV Haar 级联检测人脸，适合工厂内网演示与中小规模打卡。
/// </summary>
public class FaceService : IDisposable
{
    private VideoCapture? _capture;
    private CascadeClassifier? _faceCascade;
    private bool _disposed;

    public bool IsCameraOpen => _capture != null && _capture.IsOpened();

    public FaceService()
    {
        TryLoadCascade();
    }

    private void TryLoadCascade()
    {
        try
        {
            var candidates = new List<string>
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "haarcascade_frontalface_default.xml"),
                Path.Combine(AppContext.BaseDirectory, "haarcascade_frontalface_default.xml"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "haarcascade_frontalface_default.xml")
            };

            var nugetRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
            if (Directory.Exists(nugetRoot))
            {
                var found = Directory.GetFiles(nugetRoot, "haarcascade_frontalface_default.xml", SearchOption.AllDirectories)
                    .FirstOrDefault();
                if (found != null) candidates.Insert(0, found);
            }

            foreach (var path in candidates.Where(File.Exists))
            {
                _faceCascade = new CascadeClassifier(path);
                if (!_faceCascade.Empty()) return;
                _faceCascade.Dispose();
                _faceCascade = null;
            }
        }
        catch
        {
            _faceCascade = null;
        }
    }

    public bool OpenCamera(int index = 0)
    {
        CloseCamera();
        _capture = new VideoCapture(index);
        if (!_capture.IsOpened())
        {
            _capture.Dispose();
            _capture = null;
            return false;
        }
        _capture.FrameWidth = 640;
        _capture.FrameHeight = 480;
        return true;
    }

    public void CloseCamera()
    {
        _capture?.Release();
        _capture?.Dispose();
        _capture = null;
    }

    public Bitmap? CaptureFrame()
    {
        if (_capture == null || !_capture.IsOpened())
            return null;

        using var frame = new Mat();
        if (!_capture.Read(frame) || frame.Empty())
            return null;

        using var withFace = DrawFaces(frame);
        return BitmapConverter.ToBitmap(withFace);
    }

    public Bitmap? CaptureRawFrame()
    {
        if (_capture == null || !_capture.IsOpened())
            return null;
        using var frame = new Mat();
        if (!_capture.Read(frame) || frame.Empty())
            return null;
        return BitmapConverter.ToBitmap(frame);
    }

    private Mat DrawFaces(Mat frame)
    {
        var result = frame.Clone();
        if (_faceCascade == null) return result;

        using var gray = new Mat();
        Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);
        var faces = _faceCascade.DetectMultiScale(gray, 1.1, 4, HaarDetectionTypes.ScaleImage, new OpenCvSharp.Size(80, 80));
        foreach (var face in faces)
            Cv2.Rectangle(result, face, Scalar.Lime, 2);
        return result;
    }

    public Rect[] DetectFaces(Mat frame)
    {
        if (_faceCascade == null) return Array.Empty<Rect>();
        using var gray = new Mat();
        Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);
        return _faceCascade.DetectMultiScale(gray, 1.1, 4, HaarDetectionTypes.ScaleImage, new OpenCvSharp.Size(80, 80));
    }

    public (bool ok, string message, string? avatarPath, string? facePath) SaveUserFace(int userId, Bitmap bitmap)
    {
        AppPaths.EnsureDirectories();
        using var mat = BitmapConverter.ToMat(bitmap);
        var faces = DetectFaces(mat);
        if (faces.Length == 0)
            return (false, "未检测到人脸，请正对摄像头后重试", null, null);

        var face = faces.OrderByDescending(f => f.Width * f.Height).First();
        using var faceMat = new Mat(mat, face);
        using var resized = new Mat();
        Cv2.Resize(faceMat, resized, new OpenCvSharp.Size(160, 160));

        var avatarPath = Path.Combine(AppPaths.AvatarDir, $"user_{userId}_avatar.jpg");
        var facePath = Path.Combine(AppPaths.FaceDir, $"user_{userId}_face.jpg");
        Cv2.ImWrite(avatarPath, mat);
        Cv2.ImWrite(facePath, resized);

        new UserRepository().UpdateFace(userId, avatarPath, facePath);
        LogService.Instance.Write("人脸", "保存用户头像/人脸特征", $"UserId={userId}");
        return (true, "人脸与头像保存成功", avatarPath, facePath);
    }

    public (bool ok, string message, User? user, double score) Recognize(Bitmap bitmap)
    {
        using var mat = BitmapConverter.ToMat(bitmap);
        var faces = DetectFaces(mat);
        if (faces.Length == 0)
            return (false, "未检测到人脸", null, 0);

        var face = faces.OrderByDescending(f => f.Width * f.Height).First();
        using var faceMat = new Mat(mat, face);
        using var resized = new Mat();
        Cv2.Resize(faceMat, resized, new OpenCvSharp.Size(160, 160));

        var users = new UserRepository().GetUsersWithFace();
        if (users.Count == 0)
            return (false, "系统中尚无注册人脸", null, 0);

        User? best = null;
        double bestScore = 0;
        foreach (var u in users)
        {
            if (string.IsNullOrEmpty(u.FaceFeaturePath) || !File.Exists(u.FaceFeaturePath))
                continue;
            using var stored = Cv2.ImRead(u.FaceFeaturePath);
            if (stored.Empty()) continue;
            using var storedResized = new Mat();
            Cv2.Resize(stored, storedResized, new OpenCvSharp.Size(160, 160));
            var score = CompareFaces(resized, storedResized);
            if (score > bestScore)
            {
                bestScore = score;
                best = u;
            }
        }

        var threshold = DatabaseManager.Instance.Config.FaceMatchThreshold;
        if (best == null || bestScore < threshold)
            return (false, $"未匹配到用户（最高相似度 {bestScore:F1}%）", null, bestScore);

        return (true, $"识别成功：{best.RealName}（{bestScore:F1}%）", best, bestScore);
    }

    /// <summary>
    /// 综合直方图相关与模板匹配得到 0-100 相似度。
    /// </summary>
    public static double CompareFaces(Mat a, Mat b)
    {
        using var grayA = new Mat();
        using var grayB = new Mat();
        Cv2.CvtColor(a, grayA, ColorConversionCodes.BGR2GRAY);
        Cv2.CvtColor(b, grayB, ColorConversionCodes.BGR2GRAY);

        using var histA = new Mat();
        using var histB = new Mat();
        int[] channels = [0];
        int[] histSize = [64];
        Rangef[] ranges = [new Rangef(0, 256)];
        Cv2.CalcHist(new[] { grayA }, channels, null, histA, 1, histSize, ranges);
        Cv2.CalcHist(new[] { grayB }, channels, null, histB, 1, histSize, ranges);
        Cv2.Normalize(histA, histA, 0, 1, NormTypes.MinMax);
        Cv2.Normalize(histB, histB, 0, 1, NormTypes.MinMax);
        var corr = Cv2.CompareHist(histA, histB, HistCompMethods.Correl);
        var histScore = Math.Max(0, corr) * 100;

        using var result = new Mat();
        Cv2.MatchTemplate(grayA, grayB, result, TemplateMatchModes.CCoeffNormed);
        Cv2.MinMaxLoc(result, out double _, out double maxVal);
        var templateScore = Math.Max(0, maxVal) * 100;

        return histScore * 0.45 + templateScore * 0.55;
    }

    public void Dispose()
    {
        if (_disposed) return;
        CloseCamera();
        _faceCascade?.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
