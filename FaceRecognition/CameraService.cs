using OpenCvSharp;

namespace FaceRecognition;

/// <summary>
/// Kameradan arka planda kare okuyan servis. Her kare FrameCaptured olayı ile yayınlanır.
/// Olayı dinleyen taraf kareyi kullandıktan sonra Dispose etmelidir.
/// </summary>
public class CameraService : IDisposable
{
    private VideoCapture? _capture;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public bool IsRunning => _loop != null && !_loop.IsCompleted;

    public event EventHandler<Mat>? FrameCaptured;
    public event EventHandler<string>? Error;

    public void Start(int cameraIndex = 0)
    {
        if (IsRunning) return;

        _capture = new VideoCapture(cameraIndex);
        if (!_capture.IsOpened())
        {
            _capture.Dispose();
            _capture = null;
            throw new InvalidOperationException("Kamera açılamadı. Kameranın bağlı olduğunu ve başka bir uygulama tarafından kullanılmadığını kontrol ediniz.");
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        var capture = _capture;
        _loop = Task.Run(() => CaptureLoop(capture, token), token);
    }

    private void CaptureLoop(VideoCapture capture, CancellationToken token)
    {
        int emptyFrames = 0;
        while (!token.IsCancellationRequested)
        {
            var frame = new Mat();
            if (!capture.Read(frame) || frame.Empty())
            {
                frame.Dispose();
                if (++emptyFrames > 50)
                {
                    Error?.Invoke(this, "Kameradan görüntü alınamıyor.");
                    return;
                }
                Thread.Sleep(30);
                continue;
            }
            emptyFrames = 0;
            FrameCaptured?.Invoke(this, frame);
            Thread.Sleep(30); // ~30 fps
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
        try
        {
            _loop?.Wait(1000);
        }
        catch (AggregateException)
        {
        }
        _capture?.Release();
        _capture?.Dispose();
        _capture = null;
        _loop = null;
        _cts?.Dispose();
        _cts = null;
    }

    public void Dispose() => Stop();
}
