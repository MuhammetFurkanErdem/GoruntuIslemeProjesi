# Görüntü İşleme Dönem Projesi — AGENT_RULES.md

## 1. Temel Kurallar (İhlal Edilemez)
1. **Tek Proje / Tek `.exe`:** Tüm haftalar ve ödevler tek bir C# Windows Forms projesi (`GoruntuIslemeProjesi.csproj`, `net8.0-windows`) altında geliştirilir. Asla ayrı proje veya ayrı `.exe` oluşturulmaz.
2. **Harici Görüntü İşleme Kütüphanesi Yasak:** OpenCV, EmguCV, OpenCvSharp, SixLabors.ImageSharp, AForge, Accord vb. hiçbir hazır görüntü işleme kütüphanesi kullanılmaz. Yalnızca standart `System.Drawing` (`Bitmap`, `Color`, `Graphics`, `LockBits`, `Marshal.Copy` veya `GetPixel`/`SetPixel`) kullanılır; tüm matris, konvolüsyon, sıralama, histogram, eşikleme ve dönüşüm algoritmaları saf C# döngüleriyle manuel yazılır.
3. **Etkileşim Yöntemine Sadakat:** Ödevde mouse ile tıklama/seçme/sürükleme isteniyorsa kesinlikle `MouseDown`, `MouseMove`, `MouseUp` olayları kullanılır; koordinatlar `TextBox` üzerinden alınmaz.
4. **Araştırma Ödevlerini Atla:** Yalnızca kodlama/uygulama ödevleri geliştirilir; teorik araştırma soruları için ayrı ekran veya metin eklenmez.
5. **Derleme ve Bellek Güvenliği:**
   - `dotnet build` sıfır hata ve sıfır uyarı ile tamamlanmalıdır.
   - `Bitmap` ve `Graphics` nesneleri bellek sızıntısı (GDI+ leak) ve dosya kilidi ("file in use") oluşmayacak şekilde `ImageHelper` üzerinden güvenli yönetilir.
   - Her ödev formunda standart olarak **Resim Yükle**, **Kaydet** ve (ilgiliyse) **Sıfırla** işlevleri bulunur.

---

## 2. Arayüz ve Mimari Standardı (IDE + AI Uygulaması Kabuğu)
Uygulama, klasik çoklu pop-up pencere modeli yerine modern **Üst Baloncuklu Navbar + Sol Kenar Çubuğu + IDE Sekmeli Gömülü Workspace** mimarisini kullanır:

1. **Üst Baloncuklu Navbar (`TopNavBar`, `56px`):**
   - Beyaz (`#FFFFFF`) arka plan, altta `1px solid #E2E8F0` ayırıcı çizgi.
   - Solda `Dosya ▾` (`ContextMenuStrip`: *Tüm Sekmeleri Kapat*, *Çıkış*) ve yanında tam yuvarlatılmış kapsül (`PillNavButton`) şeklinde `Hafta 1` … `Hafta 12` düğmeleri yer alır.
   - Aktif hafta `#DFF2FE` dolgu + `#0369A1` metin; hover `#F1F5F9` dolgu + `#0F172A` metin; normal şeffaf + `#475569` metin.
   - Dar pencerelerde otomatik yatay kaydırma (`‹`/`›`) desteklenir.
2. **Sol Kenar Çubuğu (AI Sidebar, `270px` / daraltıldığında `58px`):**
   - `#F8FAFC` yüzey, sağda `1px solid #E2E8F0` ayırıcı.
   - Üstte seçili haftanın adı + ödev sayısı rozeti + daralt/genişlet (`☰`) düğmesi.
   - Altında yuvarlatılmış anlık arama kutusu (`ModernSearchBox`, `"Ödevlerde ara..."`).
   - Dikey kaydırılabilir kapsül ödev listesi (`SidebarAssignmentItem`); aktif ödev `#E0F2FE` dolgu, `#0369A1` metin ve sol aktif çubuk ile vurgulanır.
   - Henüz ödevi eklenmemiş haftalar seçildiğinde *"Bu hafta henüz eklenmedi"* bilgisi gösterilir.
3. **Sağ Çalışma Alanı (IDE Sekmeli Gömülü Workspace, `#F1F5F9`):**
   - Üstte `38px` kapatılabilir sekme çubuğu (`IdeTabItem`: kısa başlık `H1 · Ödev 1` + `×` kapatma butonu ve orta tıkla kapatma).
   - **Pop-up Yasak:** Ödev formları yeni pencere olarak açılmaz; `AnaForm` tarafından doğrudan sağ çalışma alanına gömülür:
     ```csharp
     form.TopLevel = false;
     form.FormBorderStyle = FormBorderStyle.None;
     form.Dock = DockStyle.Fill;
     ```
   - Sekme kapatıldığında gömülü `Form` bellek sızıntısı olmaması için güvenle `Close()` ve `Dispose()` edilir.
   - Tüm sekmeler kapalıyken sade karşılama görünümü gösterilir.
4. **Ortak Tasarım Sistemi (`Ortak/ModernTheme.cs` & `Ortak/IdeShellControls.cs`):**
   - Yeni eklenecek tüm ödev formları (`Hafta02/` … `Hafta12/`) `ModernTheme.StyleForm(this)`, `ModernTheme.CreateToolbarCard(...)`, `ModernTheme.CreateImageCard(...)`, `ModernTheme.CreateButton(...)` ve `ModernTheme.CreateStatusLabel(...)` bileşenlerini kullanarak görsel bütünlüğü korur.

---

## 3. Klasör Yapısı ve Yeni Hafta Ekleme (`WeekRegistry`)
- `AnaForm.cs`: Üst Navbar + Sol Kenar Çubuğu + IDE Sekmeli Gömülü Workspace kabuğu.
- `Ortak/WeekRegistry.cs`: Tüm haftaların (`Hafta 1` … `Hafta 12`) ve ödevlerinin merkezi kayıt noktası.
- `Ortak/ImageHelper.cs`: Güvenli resim açma/kaydetme, `Clamp`, `ToGrayscale`, `CloneAs32bppArgb`, `SetPictureBoxImage`.
- `Ortak/ModernTheme.cs` & `Ortak/IdeShellControls.cs`: Minimalist ortak bileşenler (`ModernCard`, `RoundedButton`, `PillNavButton`, `SidebarAssignmentItem`, `ModernSearchBox`, `IdeTabItem`).
- `Hafta01/`, `Hafta02/`, … `Hafta12/`: Her haftanın ödev formları kendi klasöründe ve `GoruntuIslemeProjesi.HaftaXX` namespace'inde yer alır (`FrmHaftaXXOdevY.cs`).

### Yeni Bir Hafta (Hafta 2 – Hafta 12) Nasıl Eklenir?
1. İlgili klasörde (`HaftaXX/`) ödev formlarını (`FrmHaftaXXOdev1.cs`, …) saf C# ve `ModernTheme` ile oluştur.
2. `Ortak/WeekRegistry.cs` içindeki ilgili hafta kaydına `AssignmentDescriptor` öğelerini (`Key`, `WeekNumber`, `Order`, `Code`, `Title`, `TabTitle`, `ShortDescription`, `CreateForm`) ekle.
3. `AnaForm.cs` üzerinde ekstra değişiklik gerekmeden yeni hafta üst navbar'da, sol kenar çubuğunda, anlık aramada ve IDE sekmelerinde otomatik olarak aktif olur.
4. Önceki haftaların çalışan kodlarını bozmadan `dotnet build` ile sıfır hata/uyarı doğrulaması yap.
