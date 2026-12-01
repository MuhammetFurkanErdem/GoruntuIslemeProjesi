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
│   ├── ImageHelper.cs          # Güvenli resim yükleme/kaydetme, Clamp, ToGrayscale, Dispose yönetimi
│   ├── ModernTheme.cs          # Minimalist renk paleti, kart, buton ve tipografi sistemi
│   ├── IdeShellControls.cs     # PillNavButton, SidebarAssignmentItem, ModernSearchBox, IdeTabItem
│   └── WeekRegistry.cs         # Merkezi Hafta 1–12 ve ödev kayıt listesi
├── Hafta01/
│   ├── FrmHafta01Odev1.cs      # Değişken Boyutlu Matris Gradyan Görüntüsü
│   ├── FrmHafta01Odev2.cs      # Değişken Boyutlu İkili Daire Matrisi
│   ├── FrmHafta01Odev3.cs      # Uzamsal Örnekleme ve Renk Nicemleme
│   ├── FrmHafta01Odev4.cs      # Gri Mozaik Ortalama ile Küçültme (canlı f_gray(i, j))
│   ├── FrmHafta01Odev5.cs      # RGB Yapay Renklendirme Bantları (R00, 0G0, 00B)
│   ├── FrmHafta01Odev6.cs      # RGB Bantlarının Gri Ton Gösterimi (RRR, GGG, BBB)
│   ├── FrmHafta01Odev7.cs      # RGB Bant Sıralaması Değiştirme / Kanal Permütasyonu
│   └── FrmHafta01Odev8.cs      # Bit Derinliği (8–1 Bit Gri/RGB) ve Sayfa 71 Çözünürlük Denemesi
└── Hafta02/ ... Hafta12/       # Dönem boyunca haftalık eklenecek modüller
```

---

## Haftalık İlerleme Tablosu

| Hafta | Durum | Kapsam / Ödev Başlıkları |
| :---: | :---: | :--- |
| **Hafta 1** | ✅ `8/8 Ödev` | Matris Gradyan, İkili Daire Matrisi, Örnekleme & Renk Nicemleme, Gri Mozaik Ortalama, RGB Yapay Renklendirme Bantları, RGB Gri-Ton Bantları, RGB Bant Sıralaması Değiştirme, Bit Derinliği (8–1 Bit Gri/RGB) & Çözünürlük |
| **Hafta 2** | ⏳ Bekliyor | Nokta İşlemleri, Parlaklık / Kontrast ve Eşikleme Uygulamaları *(Planlandı)* |
| **Hafta 3** | ⏳ Bekliyor | Histogram Hesaplama, Histogram Eşitleme ve Germe *(Planlandı)* |
| **Hafta 4** | ⏳ Bekliyor | Geometrik Dönüşümler (Öteleme, Döndürme, Ölçekleme, Aynalama) *(Planlandı)* |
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
