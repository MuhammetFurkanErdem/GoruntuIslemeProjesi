# Görüntü İşleme Dönem Projesi (C# .NET 8 Windows Forms)

Çanakkale Onsekiz Mart Üniversitesi Bilgisayar Mühendisliği **Görüntü İşleme** dersi kapsamında geliştirilen; dönem boyunca yapılan tüm haftalık uygulamalı ödevlerin **tek bir C# Windows Forms uygulaması (tek `.exe`)** altında toplandığı modüler masaüstü projesidir.

---

## Teknik Kurallar ve Mimari

- **Platform:** `.NET 8.0 Windows Forms` (`net8.0-windows`, PerMonitorV2 yüksek DPI uyumlu)
- **Harici Görüntü İşleme Kütüphanesi Yok:** OpenCV, EmguCV, OpenCvSharp, SixLabors.ImageSharp, AForge, Accord vb. hiçbir hazır görüntü işleme kütüphanesi **kullanılmamıştır**. Tüm piksel, matris, örnekleme, nicemleme ve renk kanalı algoritmaları yalnızca standart `System.Drawing` (`Bitmap`, `LockBits`, `Marshal.Copy`, `Graphics`) ve saf C# döngüleriyle manuel olarak yazılmıştır.
- **IDE + AI Uygulaması Arayüzü:**
  - Üstte tam yuvarlatılmış kapsül (`PillNavButton`) tasarımına sahip **Hafta 1 – Hafta 12** gezinme çubuğu (`TopNavBar`) ve `Dosya` menüsü
  - Solda daraltılıp genişletilebilen (`☰`), anlık arama destekli **AI Sidebar** ödev listesi
  - Sağda pop-up pencere açmadan formları doğrudan çalışma alanına gömen, kapatılabilir **IDE Sekmeli Workspace** (`TopLevel = false`, `Dock = Fill`)
  - Yeni haftaların tek yerden sisteme entegre edilmesi için merkezi `WeekRegistry` kayıt mimarisi

### Klasör Yapısı

```text
GoruntuIslemeProjesi/
├── GoruntuIslemeProjesi.sln
├── GoruntuIslemeProjesi.csproj
├── Program.cs
├── AnaForm.cs                  # Üst Baloncuklu Navbar + Sol Kenar Çubuğu + IDE Sekmeli Çalışma Alanı
├── AGENT_RULES.md              # Proje mimari ve geliştirme kuralları
├── Ortak/
│   ├── FastBitmap.cs           # LockBits tabanlı hızlı saf C# piksel tamponu
│   ├── ImageHelper.cs          # Güvenli resim açma/kaydetme, Clamp, ToGrayscale, Zoom koordinat dönüşümü
│   ├── HistogramHelper.cs      # Manuel 256-bin histogram, 50'lik kırmızı kılavuzlu çizim ve X→ton dönüşümü
│   ├── GeometryHelper.cs       # Manuel Ray-Casting Point-in-Polygon, Bilinear İnterpolasyon, 3×3 Alias doldurma
│   ├── MatrixHelper.cs         # Kısmi pivotlamalı Gauss-Jordan NxN Matris Tersi (MatrisTersiniAl)
│   ├── ModernTheme.cs          # Minimalist renk paleti, kart, buton ve tipografi sistemi
│   ├── IdeShellControls.cs     # PillNavButton, SidebarAssignmentItem, ModernSearchBox, IdeTabItem
│   └── WeekRegistry.cs         # Merkezi Hafta 1–12 ve ödev kayıt listesi
├── Hafta01/                    # 8 Ödev — Temel Matrisler, Örnekleme, RGB Bantları, Bit Derinliği
├── Hafta02/                    # 10 Ödev — Parlaklık, Histogram Eşikleme/Kontrast, Poligon, Renklendirme, Gece Görüş, 16M Palet
├── Hafta03/                    # 13 Ödev — Geometrik Dönüşümler (Taşıma, Shearing, Aynalama, Ölçekleme, Döndürme, Kırpma)
├── Hafta04/                    # 1 Ödev — 8 Noktalı Perspektif Düzeltme (Gauss-Jordan 8×8) & 9 Komşulu Alias Giderme
└── Hafta05/ ... Hafta12/       # Dönem boyunca haftalık eklenecek modüller
```

---

## Haftalık İlerleme Tablosu

| Hafta | Durum | Kapsam / Ödev Başlıkları |
| :---: | :---: | :--- |
| **Hafta 1** | ✅ `8/8 Ödev` | Matris Gradyan, İkili Daire Matrisi, Örnekleme & Renk Nicemleme, Gri Mozaik Ortalama, RGB Yapay Renklendirme Bantları, RGB Gri-Ton Bantları, RGB Bant Sıralaması Değiştirme, Bit Derinliği (8–1 Bit Gri/RGB) & Çözünürlük |
| **Hafta 2** | ✅ `10/10 Ödev` | Dinamik Parlaklık, Çift Sürgülü Gri/RGB Histogramlı Eşikleme, Histogram Sıkıştırma & Mouse RGB, Gri & Renkli Histogram Kontrastı vs Formül, Ray-Casting Poligon İçi İşlemler, RGB Histogramları, 10 Nokta S/B Renklendirme, Gece Görüş (Pivot M), 16M Renk Paleti |
| **Hafta 3** | ✅ `13/13 Ödev` | Mouse ile Taşıma (İki Tık & Canlı), 4 Kenardan Kayıpsız Shearing, İki Nokta Ekseninde Aynalama, Oranlı Büyütme & Alias Çözümü, İki Noktayla Kırpma, Yüzde Küçültme, Nokta Etrafında Döndürme, 8 Tutamaçlı Ölçekleme, Nearest vs Bilinear (4×), Canlı Çerçeveli Döndürme, Açısız 3-Shear Döndürme, Alias Doldurma & Köşeden Döndürme, Kesikli Çizgiyle Kırpma |
| **Hafta 4** | ✅ `1/1 Ödev` | Mouse ile 8 Nokta Seçerek Perspektif Düzeltme (Gauss-Jordan 8×8 Matris Tersi), 9 Komşulu (3×3) Alias Giderme ve Ters Haritalama + Bilinear İnterpolasyon |
| **Hafta 5** | ⏳ Bekliyor | Uzamsal Filtreleme ve Konvolüsyon (Ortalama, Medyan, Gauss) *(Planlandı)* |
| **Hafta 6** | ⏳ Bekliyor | Keskinleştirme ve Kenar Bulma Operatörleri (Sobel, Prewitt, Laplacian) *(Planlandı)* |
| **Hafta 7** | ⏳ Bekliyor | Gürültü Modelleri ve Gürültü Giderme Filtreleri *(Planlandı)* |
| **Hafta 8** | ⏳ Bekliyor | Morfolojik İşlemler (Aşındırma, Genişletme, Açma, Kapama) *(Planlandı)* |
| **Hafta 9** | ⏳ Bekliyor | Bölütleme (Otsu, Adaptif Eşikleme, Bölge Büyütme) *(Planlandı)* |
| **Hafta 10** | ⏳ Bekliyor | Renk Uzayları ve Renkli Görüntü İşleme (RGB, HSV, YCbCr) *(Planlandı)* |
| **Hafta 11** | ⏳ Bekliyor | Frekans Uzayı Temelleri ve Filtreleme *(Planlandı)* |
| **Hafta 12** | ⏳ Bekliyor | Özellik Çıkarma, Nesne Etiketleme ve Dönem Sonu Uygulamaları *(Planlandı)* |

---

## Kurulum ve Çalıştırma

### Gereksinimler
- Windows 10 / 11
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (veya uyumlu .NET Desktop Runtime 8.0+)

### Adımlar

```bash
git clone https://github.com/MuhammetFurkanErdem/GoruntuIslemeProjesi.git
cd GoruntuIslemeProjesi
dotnet build
dotnet run
```

---

## Katkıda Bulunanlar / Geliştirici

- **Muhammet Furkan Erdem** *(İleride grup arkadaşları eklendiğinde bu bölüm güncellenebilir.)*
