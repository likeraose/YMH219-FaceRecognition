using OpenCvSharp;

namespace FaceRecognition;

/// <summary>
/// Yerel örnek kümesi. Yapı: dataset/&lt;etiket&gt;/&lt;resim&gt;.png
/// Her alt klasör bir kişi/etiket olarak kabul edilir.
/// </summary>
public class FaceDataset
{
    public string RootPath { get; }

    public FaceDataset(string rootPath)
    {
        RootPath = rootPath;
        Directory.CreateDirectory(RootPath);
    }

    public IReadOnlyList<string> GetLabels() =>
        Directory.GetDirectories(RootPath)
                 .Select(Path.GetFileName)
                 .Where(n => !string.IsNullOrEmpty(n))
                 .Select(n => n!)
                 .OrderBy(n => n)
                 .ToList();

    public int CountSamples(string label)
    {
        var dir = Path.Combine(RootPath, label);
        return Directory.Exists(dir) ? Directory.GetFiles(dir, "*.png").Length : 0;
    }

    /// <summary>Kesilmiş yüz görüntüsünü ilgili etiket klasörüne kaydeder.</summary>
    public string AddSample(string label, Mat face)
    {
        label = SanitizeLabel(label);
        if (label.Length == 0)
            throw new ArgumentException("Etiket (kişi adı) boş olamaz.");

        var dir = Path.Combine(RootPath, label);
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        Cv2.ImWrite(file, face);
        return file;
    }

    /// <summary>Tüm örnekleri yükler. Etiket numarası klasör sırasına göre verilir.</summary>
    public (List<Mat> Images, List<int> Labels, Dictionary<int, string> Names) Load()
    {
        var images = new List<Mat>();
        var labels = new List<int>();
        var names = new Dictionary<int, string>();

        var labelNames = GetLabels();
        for (int id = 0; id < labelNames.Count; id++)
        {
            names[id] = labelNames[id];
            foreach (var file in Directory.GetFiles(Path.Combine(RootPath, labelNames[id]), "*.*")
                                          .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                                      f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)))
            {
                var img = Cv2.ImRead(file, ImreadModes.Grayscale);
                if (img.Empty())
                {
                    img.Dispose();
                    continue;
                }
                if (img.Width != FaceDetector.FaceSize.Width || img.Height != FaceDetector.FaceSize.Height)
                    Cv2.Resize(img, img, FaceDetector.FaceSize);
                images.Add(img);
                labels.Add(id);
            }
        }
        return (images, labels, names);
    }

    private static string SanitizeLabel(string label)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            label = label.Replace(c.ToString(), "");
        return label.Trim();
    }
}
