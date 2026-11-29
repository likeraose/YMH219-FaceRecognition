# OpenCV ile Yüz Algılama ve Tanıma

OpenCvSharp kütüphanesi ile kameradan veya resim dosyasından görüntü alıp yüzleri algılayan (Haar Cascade) ve gönüllülerden/öğrencinin kendisinden toplanan küçük yerel örnek kümesiyle LBPH algoritması üzerinden temel yüz tanıma yapan Windows Forms uygulaması.

> **Kapsam:** Uygulama yalnızca ders kapsamında, yerel ve gönüllü örneklerle kullanılmak içindir. Örnek yüz görüntüleri depoya yüklenmez.

## Kullanılan Teknolojiler

- C# / .NET 8 (net8.0-windows, x64)
- Windows Forms (`PictureBox`)
- NuGet: **OpenCvSharp4.Windows** (4.11.0.20250507), **OpenCvSharp4.Extensions** (Mat → Bitmap)
- Yüz algılama: `haarcascade_frontalface_default.xml` (OpenCV, `models/` klasöründe)
- Yüz tanıma: `LBPHFaceRecognizer` (OpenCV face modülü)

## Kurulum ve Çalıştırma

**Gereksinimler:** Windows 10/11, Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü) veya .NET 8 SDK
- Web kamerası (isteğe bağlı; resim dosyasıyla da çalışır)

**Visual Studio ile:**
1. Depoyu klonlayın: `git clone https://github.com/KULLANICI_ADI/YMH219-FaceRecognition.git`
2. `YMH219-FaceRecognition.sln` dosyasını Visual Studio ile açın.
3. NuGet paketleri otomatik geri yüklenir, `F5` ile çalıştırın.

**Komut satırı ile:**
```bash
cd FaceRecognition
dotnet run
```

## Temel Özellikler

- **Kamera Başlat / Durdur** ve **Görüntü Seç** (jpg/png/bmp)
- Algılanan her yüz dikdörtgen ile işaretlenir (aynı karede birden fazla yüz desteklenir)
- Tahmin edilen etiket ve yaklaşık **güven yüzdesi** hem görüntü üzerinde hem sağ panelde gösterilir; eşik üstü mesafede "Bilinmiyor" yazılır
- **Basit eğitim ekranı:** etiket (kişi adı) yazıp **Yüz Ekle** ile o anki yüzü örnek olarak kaydetme, **Modeli Eğit** ile LBPH modelini eğitme
- İsteğe bağlı: algılanan yüzleri `captured_faces/` klasörüne kaydetme
- Kamera açılamadığında veya model dosyası bulunamadığında kullanıcıya hata mesajı

**Kullanım:**
1. Kamerayı başlatın, etiket kutusuna ilk kişinin adını yazın, farklı açılardan 10-15 kez **Yüz Ekle**'ye basın.
2. İkinci kişi (veya kendi yüzünüzün farklı bir örneği, ör. gözlüklü) için aynı işlemi tekrarlayın.
3. **Modeli Eğit**'e basın; artık yüzler etiketleriyle gösterilir.

Örnekler `bin/.../dataset/<etiket>/` klasöründe saklanır.

## Sınıf Yapısı

| Sınıf | Görev |
|---|---|
| `FaceDetector` | Haar Cascade ile yüz algılama, yüz bölgesini kesip normalize etme |
| `FaceDataset` | `dataset/<etiket>/` klasör yapısında örnek ekleme ve yükleme |
| `FaceRecognizerService` | LBPH modeli eğitme ve tahmin (`Prediction` record) |
| `CameraService` | Arka plan iş parçacığında kameradan kare okuma |
| `MainForm` | Arayüz, görüntü işleme akışı ve olay yönetimi |

## Bilinen Sınırlamalar / Geliştirme Notları

- LBPH basit bir algoritmadır; ışık ve açı değişimlerinden etkilenir. Daha iyi sonuç için her etikete 10+ örnek ekleyin.
- Güven yüzdesi LBPH mesafesinden yaklaşık olarak hesaplanır (`100 - mesafe`).
- OpenCV `PutText` Türkçe karakter desteklemediği için görüntü üzerindeki etiketler ASCII'ye çevrilir (sağ panelde doğru gösterilir).

## Ekran Görüntüleri

![Ekran Görüntüsü 1](docs/ekran1.png)

![Ekran Görüntüsü 2](docs/ekran2.png)

## Öğrenci Bilgileri

- **Ad Soyad:** AD SOYAD
- **Öğrenci No:** OGRENCI_NO
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
