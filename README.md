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
│   ├── FilterHelper.cs         # Saf C# Bulanıklaştırma, Unsharp/Konvolüsyon, Akıllı Normalizasyon, Sobel/Prewitt/Roberts/Compass/Canny/Erosion
│   ├── MorphologyHelper.cs     # Saf C# Bağlı Bileşen Etiketleme (CCL), 9'luk Kare / 5'lik Artı & RGB Aralıklı Morfoloji, Otsu, Bilinear
│   ├── BitwiseHelper.cs        # Saf C# AND/NAND/OR/NOR/XOR, Bit Dilimleme (0..7), Bit Maskeleme ve Bit Shift (Mantıksal / Rotate)
│   ├── ModernTheme.cs          # Minimalist renk paleti, kart, buton ve tipografi sistemi
│   ├── IdeShellControls.cs     # PillNavButton, SidebarAssignmentItem, ModernSearchBox, IdeTabItem
│   └── WeekRegistry.cs         # Merkezi Hafta 1–12 ve ödev kayıt listesi
├── Hafta01/                    # 8 Ödev — Temel Matrisler, Örnekleme, RGB Bantları, Bit Derinliği
├── Hafta02/                    # 10 Ödev — Parlaklık, Histogram Eşikleme/Kontrast, Poligon, Renklendirme, Gece Görüş, 16M Palet
├── Hafta03/                    # 13 Ödev — Geometrik Dönüşümler (Taşıma, Shearing, Aynalama, Ölçekleme, Döndürme, Kırpma)
├── Hafta04/                    # 1 Ödev — 8 Noktalı Perspektif Düzeltme (Gauss-Jordan 8×8) & 9 Komşulu Alias Giderme
├── Hafta05/                    # 7 Ödev — Mean/Median/Gauss (σ), Buzlu Cam Sansür, Poligon Bulanıklaştırma, Blur Fırçası, Mod & Piramit
├── Hafta06/                    # 6 Ödev — Unsharp Masking, 3×3–11×11 Netleştirme, Akıllı Normalizasyon, Poligon, Sharpen Aracı & Swap
├── Hafta07/                    # 6 Ödev — 5 Kenar Algoritması, 360° (10°) Açı Renklendirme, Lab Merkezi, 3 Matris Compass, Açı Ölçümü & List<int[,]>
├── Hafta08/                    # 4 Ödev — Ceviz/Fındık Sayımı, Arka Plan & Manzara, 9'luk/5'lik & RGB Morfoloji, Madeni Para & Yazı/Tura
├── Hafta09/                    # 12 Ödev — Gece Görüş, Gölgeli Yazı, Resim Toplama, YSA Bant, Sapma Açısı, Ağaç/İnsan, Filigran, Foto-Kapan, Cam Yansıma
├── Hafta10/                    # 5 Ödev — AND Maskeleme, Günlük Yaşam AND/NAND/OR/NOR/XOR, 0.&5. Bit, 7-Bit Yansıtma & Bit Shift
├── Hafta11/                    # 2 Uygulama — Hough Doğru Tespiti (Kartezyen & Polar Isı Haritası) ve 3B Hough Daire Tespiti
└── Hafta12/                    # 1 Uygulama — XOR Problemini Çözen 2-2-1 Yapay Sinir Ağı (Adım Adım Geri Yayılım, MSE Grafiği & Canlı Ağ Şeması)
```

---

## Haftalık İlerleme Tablosu — `12/12 Hafta · Toplam 75 Uygulama Tamamlandı`

| Hafta | Durum | Kapsam / Ödev Başlıkları |
| :---: | :---: | :--- |
| **Hafta 1** | ✅ `8/8 Ödev` | Matris Gradyan, İkili Daire Matrisi, Örnekleme & Renk Nicemleme, Gri Mozaik Ortalama, RGB Yapay Renklendirme Bantları, RGB Gri-Ton Bantları, RGB Bant Sıralaması Değiştirme, Bit Derinliği (8–1 Bit Gri/RGB) & Çözünürlük |
| **Hafta 2** | ✅ `10/10 Ödev` | Dinamik Parlaklık, Çift Sürgülü Gri/RGB Histogramlı Eşikleme, Histogram Sıkıştırma & Mouse RGB, Gri & Renkli Histogram Kontrastı vs Formül, Ray-Casting Poligon İçi İşlemler, RGB Histogramları, 10 Nokta S/B Renklendirme, Gece Görüş (Pivot M), 16M Renk Paleti |
| **Hafta 3** | ✅ `13/13 Ödev` | Mouse ile Taşıma (İki Tık & Canlı), 4 Kenardan Kayıpsız Shearing, İki Nokta Ekseninde Aynalama, Oranlı Büyütme & Alias Çözümü, İki Noktayla Kırpma, Yüzde Küçültme, Nokta Etrafında Döndürme, 8 Tutamaçlı Ölçekleme, Nearest vs Bilinear (4×), Canlı Çerçeveli Döndürme, Açısız 3-Shear Döndürme, Alias Doldurma & Köşeden Döndürme, Kesikli Çizgiyle Kırpma |
| **Hafta 4** | ✅ `1/1 Ödev` | Mouse ile 8 Nokta Seçerek Perspektif Düzeltme (Gauss-Jordan 8×8 Matris Tersi), 9 Komşulu (3×3) Alias Giderme ve Ters Haritalama + Bilinear İnterpolasyon |
| **Hafta 5** | ✅ `7/7 Ödev` | 4 Resimde Mean/Median/Gauss (3×3–9×9), Poligon Reklam Alanı Buzlu Cam Sansürleme, Dinamik Gauss (σ) Analizi, Poligon Dışını Bulanıklaştırma, Etkileşimli Blur Fırçası (Size/Shape/Edge/Intensity), Mod Filtresi, Piramit Matrisi (`1,3,5,7...`) |
| **Hafta 6** | ✅ `6/6 Ödev` | Mean/Median/Gauss Unsharp Masking, 3×3–11×11 Aşamalı Netleştirme, Uç Nokta Korumalı & Orijinal Aralıklı Akıllı Normalizasyon, Poligon İçi Net/Dışı Bulanık, Etkileşimli Sharpen Aracı, İç↔Dış Swap Destekli Bölge Netleştirme/Bulanıklaştırma |
| **Hafta 7** | ✅ `6/6 Ödev` | 5 Kenar Algoritması Karşılaştırması (Sobel, Prewitt, 5 Aşamalı Canny, Blur & Aşındırma Farkı), 360° Çizgi Açısı Renklendirme & 10° Skala Grafiği, 6.–7. Hafta Algoritma Laboratuvarı, Compass/Kirsch/Robinson Renkli Kenarlar, Düz/Dağınık Çizgide Sobel vs Compass Açı Ölçümü, `List<int[,]>` vs 2B Dizi Sınır Bulma |
| **Hafta 8** | ✅ `4/4 Ödev` | Ceviz & Fındık Sayımı (CCL + 5+ Galeri), Düz Duvar Arka Plan Ayırma & Manzara Birleştirme, 9'luk Kare vs 5'lik Artı Tuz-Biber & RGB Aralıklı Morfoloji, Madeni Para Sayımı (`25 kr, 50 kr, 1 TL`, `x1/x2/y1/y2`) & Yazı/Tura Tespiti |
| **Hafta 9** | ✅ `12/12 Ödev` | Gece Görüş Kamerası (Sabit + Normalizasyon), Gölgeli Kağıttan Yazı Okuma, İki Resmi Toplama (Manuel/Otomatik/Normalizasyon), Gölgeli Bantta 2 Renkli (YSA) Ayırma, Hareket Sensörü & Kamera Sapma Açısı (`Pan°/Tilt°`), Ağaç vs İnsan Ayrımı & `+` Artikıl, Işığa Dayanıklı Fabrika Otomasyonu, Çapraz & Saydam Filigran, Gelişmiş Gölgeli Yazı (Division & Sauvola/Adaptif), Otomatik Zoomlu Foto-Kapan, Camdaki Yansımayı Kaldırma, Büyük Nesne Filtreli Foto-Kapan |
| **Hafta 10** | ✅ `5/5 Ödev` | Mantıksal AND Maskeleme (Slayt 25 / Dış Bulanık / Hedef Büyüteç), Günlük Yaşam AND/NAND/OR/NOR/XOR Uygulamaları (Endüstriyel Masa, Grafik Bindirme, Sabit Sayı), `0.` ve `5.` Bit Çıkarma/Ekleme, `0.` Biti Gizleyip Diğer `7` Biti Yansıtma (`& 127`), Bit Shift (`<<`, `>>`, Mantıksal / Rotate + Canlı 8-Bit Dönüşüm) |
| **Hafta 11** | ✅ `2/2 Uygulama` | Hough Doğru Tespiti (Slayt 10–11 Kartezyen `c = -mx + y` Parametre Uzayı & Polar `ρ = x·cosθ + y·sinθ` Akümülatör Isı Haritası + NMS), Hough Daire Tespiti (Gri → Gauss → Canny → 3B Akümülatör `A[a, b, r]`) |
| **Hafta 12** | ✅ `1/1 Uygulama` | XOR Problemini Çözen 2-2-1 Yapay Sinir Ağı (Slayt 45 Başlangıç Ağırlıkları, 6 Ondalıklı Adım Adım Momentumlu Geri Yayılım Raporu, MSE Hata Grafiği, 4 XOR Tahmin Tablosu ve Canlı Ağ Diyagramı) |
| **TOPLAM** | 🏆 **`75/75`** | **12 Haftanın Tamamı Tek C# `.NET 8 Windows Forms` (`.exe`) Uygulamasında Tamamlandı** |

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
