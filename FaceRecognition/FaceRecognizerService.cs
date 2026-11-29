using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition;

/// <summary>Tahmin sonucu: etiket adı ve LBPH mesafesi (küçük = daha benzer).</summary>
public record Prediction(string Label, double Distance, bool IsKnown)
{
    /// <summary>Mesafeden türetilen yaklaşık güven yüzdesi (0-100).</summary>
    public double ConfidencePercent => Math.Max(0, Math.Min(100, 100 - Distance));
}

/// <summary>
/// LBPH (Local Binary Patterns Histograms) algoritması ile basit yüz tanıma.
/// </summary>
public class FaceRecognizerService : IDisposable
{
    /// <summary>Bu mesafenin üzerindeki tahminler "Bilinmiyor" sayılır.</summary>
    public double UnknownThreshold { get; set; } = 80;

    private readonly object _lock = new();
    private LBPHFaceRecognizer? _recognizer;
    private Dictionary<int, string> _names = new();

    public bool IsTrained { get; private set; }
    public int LabelCount => _names.Count;

    /// <summary>Veri kümesindeki örneklerle modeli eğitir. Örnek sayısını döndürür.</summary>
    public int Train(FaceDataset dataset)
    {
        var (images, labels, names) = dataset.Load();
        try
        {
            if (names.Count < 2)
                throw new InvalidOperationException(
                    "Eğitim için en az 2 farklı etiket (kişi) gereklidir. Önce 'Yüz Ekle' ile örnek toplayınız.");
            if (images.Count == 0)
                throw new InvalidOperationException("Veri kümesinde okunabilir resim bulunamadı.");

            var recognizer = LBPHFaceRecognizer.Create();
            recognizer.Train(images, labels);

            lock (_lock)
            {
                _recognizer?.Dispose();
                _recognizer = recognizer;
                _names = names;
                IsTrained = true;
            }
            return images.Count;
        }
        finally
        {
            foreach (var img in images) img.Dispose();
        }
    }

    public Prediction? Predict(Mat face)
    {
        lock (_lock)
        {
            if (!IsTrained || _recognizer == null) return null;

            _recognizer.Predict(face, out int label, out double distance);
            bool known = distance <= UnknownThreshold && _names.ContainsKey(label);
            string name = known ? _names[label] : "Bilinmiyor";
            return new Prediction(name, distance, known);
        }
    }

    public void Dispose()
    {
        lock (_lock) _recognizer?.Dispose();
    }
}
