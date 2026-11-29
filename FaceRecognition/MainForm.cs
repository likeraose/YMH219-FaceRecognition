using OpenCvSharp;
using OpenCvSharp.Extensions;
using CvPoint = OpenCvSharp.Point;

namespace FaceRecognition;

public class MainForm : Form
{
    private readonly string _cascadePath = Path.Combine(AppContext.BaseDirectory, "models", "haarcascade_frontalface_default.xml");
    private readonly FaceDataset _dataset = new(Path.Combine(AppContext.BaseDirectory, "dataset"));
    private readonly string _capturedFacesPath = Path.Combine(AppContext.BaseDirectory, "captured_faces");
    private readonly FaceRecognizerService _recognizer = new();
    private readonly CameraService _camera = new();
    private FaceDetector? _detector;

    private readonly object _faceLock = new();
    private Mat? _lastFace; // "Yüz Ekle" için son algılanan yüz
    private DateTime _lastFaceSave = DateTime.MinValue;

    private readonly PictureBox _picture = new() { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
    private readonly Button _btnCamStart = new() { Text = "Kamera Başlat" };
    private readonly Button _btnCamStop = new() { Text = "Kamera Durdur" };
    private readonly Button _btnOpenImage = new() { Text = "Görüntü Seç" };
    private readonly TextBox _txtLabel = new();
    private readonly Button _btnAddFace = new() { Text = "Yüz Ekle" };
    private readonly Button _btnTrain = new() { Text = "Modeli Eğit" };
    private readonly CheckBox _chkSaveFaces = new() { Text = "Algılanan yüzleri klasöre kaydet" };
    private readonly ListBox _lstLabels = new();
    private readonly Label _lblResult = new();
    private readonly Label _lblStatus = new();

    public MainForm()
    {
        Text = "YMH219 - OpenCV Yüz Algılama ve Tanıma";
        ClientSize = new System.Drawing.Size(980, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);

        BuildUi();
        LoadDetector();
        RefreshLabels();

        _camera.FrameCaptured += Camera_FrameCaptured;
        _camera.Error += (_, msg) => RunOnUi(() =>
        {
            MessageBox.Show(msg, "Kamera Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            StopCamera();
        });

        FormClosing += (_, _) =>
        {
            _camera.Dispose();
            _recognizer.Dispose();
            _detector?.Dispose();
        };
    }

    private void BuildUi()
    {
        _picture.SetBounds(12, 12, 680, 510);
        _picture.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        int x = 704, w = 264;
        _btnCamStart.SetBounds(x, 12, 128, 36);
        _btnCamStop.SetBounds(x + 136, 12, 128, 36);
        _btnOpenImage.SetBounds(x, 54, w, 36);

        var grpTrain = new GroupBox { Text = "Eğitim / Veri Ekleme", Bounds = new Rectangle(x, 100, w, 290) };
        grpTrain.Controls.Add(new Label { Text = "Etiket (kişi adı):", AutoSize = true, Location = new System.Drawing.Point(10, 26) });
        _txtLabel.SetBounds(10, 48, 244, 26);
        _btnAddFace.SetBounds(10, 80, 118, 34);
        _btnTrain.SetBounds(136, 80, 118, 34);
        grpTrain.Controls.Add(new Label { Text = "Etiketler (örnek sayısı):", AutoSize = true, Location = new System.Drawing.Point(10, 122) });
        _lstLabels.SetBounds(10, 144, 244, 104);
        _chkSaveFaces.SetBounds(10, 254, 244, 26);
        grpTrain.Controls.AddRange(new Control[] { _txtLabel, _btnAddFace, _btnTrain, _lstLabels, _chkSaveFaces });

        _lblResult.SetBounds(x, 400, w, 122);
        _lblResult.BorderStyle = BorderStyle.FixedSingle;
        _lblResult.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        _lblResult.Text = "Sonuç: -";
        _lblResult.Padding = new Padding(6);

        _lblStatus.SetBounds(12, 532, 956, 56);
        _lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        _lblStatus.ForeColor = Color.White;

        foreach (var c in new Control[] { _btnCamStart, _btnCamStop, _btnOpenImage, grpTrain, _lblResult })
            c.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        Controls.AddRange(new Control[] { _picture, _btnCamStart, _btnCamStop, _btnOpenImage, grpTrain, _lblResult, _lblStatus });

        _btnCamStart.Click += (_, _) => StartCamera();
        _btnCamStop.Click += (_, _) => StopCamera();
        _btnOpenImage.Click += (_, _) => OpenImage();
        _btnAddFace.Click += (_, _) => AddFace();
        _btnTrain.Click += (_, _) => TrainModel();

        _btnCamStop.Enabled = false;
    }

    private void LoadDetector()
    {
        try
        {
            _detector = new FaceDetector(_cascadePath);
            SetStatus("Hazır. Kamerayı başlatın veya bir görüntü seçin.", Color.SteelBlue);
        }
        catch (Exception ex)
        {
            _detector = null;
            SetStatus("Model dosyası yüklenemedi! Yüz algılama devre dışı.", Color.Firebrick);
            MessageBox.Show($"{ex.Message}\n{_cascadePath}", "Model Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------- Kamera ----------

    private void StartCamera()
    {
        if (_detector == null)
        {
            MessageBox.Show("Yüz algılama modeli yüklenemediği için kamera başlatılamıyor.", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        try
        {
            _camera.Start(0);
            _btnCamStart.Enabled = false;
            _btnCamStop.Enabled = true;
            SetStatus("● Kamera aktif - yüz algılanıyor", Color.ForestGreen);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Kamera Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Kamera açılamadı", Color.Firebrick);
        }
    }

    private void StopCamera()
    {
        _camera.Stop();
        _btnCamStart.Enabled = true;
        _btnCamStop.Enabled = false;
        SetStatus("Kamera durduruldu", Color.SteelBlue);
    }

    /// <summary>Arka plan iş parçacığında çalışır.</summary>
    private void Camera_FrameCaptured(object? sender, Mat frame)
    {
        using (frame)
        {
            string result = ProcessFrame(frame);
            var bitmap = frame.ToBitmap();
            RunOnUi(() => ShowImage(bitmap, result));
        }
    }

    // ---------- Dosyadan görüntü ----------

    private void OpenImage()
    {
        if (_camera.IsRunning) StopCamera();

        using var dialog = new OpenFileDialog { Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using var img = Cv2.ImRead(dialog.FileName, ImreadModes.Color);
            if (img.Empty())
                throw new InvalidOperationException("Resim okunamadı.");

            string result = ProcessFrame(img);
            ShowImage(img.ToBitmap(), result);
            SetStatus($"Görüntü yüklendi: {Path.GetFileName(dialog.FileName)}", Color.SteelBlue);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Görüntü işlenemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------- Algılama + tanıma ----------

    /// <summary>Kare üzerindeki yüzleri bulur, tanır ve çerçeve çizer. Sonuç metnini döndürür.</summary>
    private string ProcessFrame(Mat frame)
    {
        if (_detector == null) return "Model yüklenemedi";

        var faces = _detector.Detect(frame);
        if (faces.Length == 0) return "Yüz algılanmadı";

        var lines = new List<string> { $"{faces.Length} yüz algılandı" };
        foreach (var rect in faces)
        {
            using var face = FaceDetector.ExtractFace(frame, rect);

            lock (_faceLock)
            {
                _lastFace?.Dispose();
                _lastFace = face.Clone();
            }
            SaveDetectedFaceIfEnabled(face);

            var prediction = _recognizer.Predict(face);
            string caption;
            Scalar color;
            if (prediction == null)
            {
                caption = "Yuz";
                color = Scalar.Yellow;
            }
            else
            {
                caption = $"{ToAscii(prediction.Label)} ({prediction.ConfidencePercent:0}%)";
                color = prediction.IsKnown ? Scalar.LimeGreen : Scalar.Red;
                lines.Add($"{prediction.Label} - güven %{prediction.ConfidencePercent:0} (mesafe {prediction.Distance:0.0})");
            }

            Cv2.Rectangle(frame, rect, color, 2);
            Cv2.PutText(frame, caption, new CvPoint(rect.X, Math.Max(20, rect.Y - 8)),
                HersheyFonts.HersheySimplex, 0.7, color, 2);
        }

        if (!_recognizer.IsTrained)
            lines.Add("(Model eğitilmedi)");
        return string.Join(Environment.NewLine, lines);
    }

    private void SaveDetectedFaceIfEnabled(Mat face)
    {
        if (!_chkSaveFaces.Checked) return;
        if ((DateTime.Now - _lastFaceSave).TotalSeconds < 1) return; // saniyede en fazla 1
        _lastFaceSave = DateTime.Now;
        try
        {
            Directory.CreateDirectory(_capturedFacesPath);
            Cv2.ImWrite(Path.Combine(_capturedFacesPath, $"face_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png"), face);
        }
        catch (Exception)
        {
            // kayıt hatası görüntü akışını durdurmasın
        }
    }

    // ---------- Eğitim ----------

    private void AddFace()
    {
        string label = _txtLabel.Text.Trim();
        if (label.Length == 0)
        {
            MessageBox.Show("Lütfen önce bir etiket (kişi adı) yazınız.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Mat? face;
        lock (_faceLock) face = _lastFace?.Clone();
        if (face == null)
        {
            MessageBox.Show("Henüz algılanmış bir yüz yok. Kamerayı başlatın veya yüz içeren bir resim seçin.",
                "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            using (face) _dataset.AddSample(label, face);
            RefreshLabels();
            SetStatus($"'{label}' etiketine örnek eklendi. Toplam: {_dataset.CountSamples(label)}", Color.ForestGreen);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Örnek kaydedilemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void TrainModel()
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            int count = _recognizer.Train(_dataset);
            SetStatus($"Model eğitildi: {_recognizer.LabelCount} etiket, {count} örnek.", Color.ForestGreen);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void RefreshLabels()
    {
        _lstLabels.Items.Clear();
        foreach (var label in _dataset.GetLabels())
            _lstLabels.Items.Add($"{label} ({_dataset.CountSamples(label)})");
    }

    // ---------- Yardımcılar ----------

    private void ShowImage(Bitmap bitmap, string result)
    {
        var old = _picture.Image;
        _picture.Image = bitmap;
        old?.Dispose();
        _lblResult.Text = "Sonuç:" + Environment.NewLine + result;
    }

    private void SetStatus(string text, Color color)
    {
        _lblStatus.Text = "  " + text + $"    |   Veri klasörü: {_dataset.RootPath}";
        _lblStatus.BackColor = color;
    }

    /// <summary>OpenCV PutText Türkçe karakter desteklemediği için dönüştürülür.</summary>
    private static string ToAscii(string text) => text
        .Replace('ç', 'c').Replace('Ç', 'C').Replace('ğ', 'g').Replace('Ğ', 'G')
        .Replace('ı', 'i').Replace('İ', 'I').Replace('ö', 'o').Replace('Ö', 'O')
        .Replace('ş', 's').Replace('Ş', 'S').Replace('ü', 'u').Replace('Ü', 'U');

    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            BeginInvoke(action);
        }
        catch (InvalidOperationException)
        {
            // form kapanıyor
        }
    }
}
