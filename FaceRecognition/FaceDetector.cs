using OpenCvSharp;
using CvSize = OpenCvSharp.Size;

namespace FaceRecognition;

/// <summary>
/// Haar Cascade ile görüntüdeki yüz bölgelerini bulur.
/// </summary>
public class FaceDetector : IDisposable
{
    public static readonly CvSize FaceSize = new(100, 100);

    private readonly CascadeClassifier _cascade;

    public FaceDetector(string cascadePath)
    {
        if (!File.Exists(cascadePath))
            throw new FileNotFoundException("Yüz algılama model dosyası bulunamadı.", cascadePath);

        _cascade = new CascadeClassifier(cascadePath);
        if (_cascade.Empty())
            throw new InvalidOperationException("Model dosyası yüklenemedi: " + cascadePath);
    }

    /// <summary>Renkli (BGR) görüntüdeki tüm yüzlerin dikdörtgenlerini döndürür.</summary>
    public Rect[] Detect(Mat bgr)
    {
        using var gray = ToGray(bgr);
        Cv2.EqualizeHist(gray, gray);
        return _cascade.DetectMultiScale(gray, 1.1, 5, HaarDetectionTypes.ScaleImage, new CvSize(60, 60));
    }

    /// <summary>Yüz bölgesini kesip tanıma için gri ve sabit boyutlu hale getirir.</summary>
    public static Mat ExtractFace(Mat bgr, Rect rect)
    {
        using var gray = ToGray(bgr);
        using var roi = new Mat(gray, rect);
        var face = new Mat();
        Cv2.Resize(roi, face, FaceSize);
        Cv2.EqualizeHist(face, face);
        return face;
    }

    private static Mat ToGray(Mat src)
    {
        var gray = new Mat();
        if (src.Channels() == 1) src.CopyTo(gray);
        else Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);
        return gray;
    }

    public void Dispose() => _cascade.Dispose();
}
