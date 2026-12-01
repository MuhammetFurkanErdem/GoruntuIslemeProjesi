using GoruntuIslemeProjesi.Hafta01;
using GoruntuIslemeProjesi.Hafta02;
using GoruntuIslemeProjesi.Hafta03;
using GoruntuIslemeProjesi.Hafta04;
using GoruntuIslemeProjesi.Hafta05;
using GoruntuIslemeProjesi.Hafta06;
using GoruntuIslemeProjesi.Hafta07;
using GoruntuIslemeProjesi.Hafta08;
using GoruntuIslemeProjesi.Hafta09;
using GoruntuIslemeProjesi.Hafta10;
using GoruntuIslemeProjesi.Hafta11;
using GoruntuIslemeProjesi.Hafta12;

namespace GoruntuIslemeProjesi.Ortak;

public sealed record AssignmentDescriptor(
    string Key,
    int WeekNumber,
    int Order,
    string Code,
    string Title,
    string TabTitle,
    string ShortDescription,
    Func<Form> CreateForm);

public sealed record WeekDescriptor(
    int WeekNumber,
    string Title,
    string TopicSummary,
    IReadOnlyList<AssignmentDescriptor> Assignments);

/// <summary>
/// Tüm haftaların ve ödevlerin merkezi kayıt noktası.
/// Yeni bir hafta eklendiğinde yalnızca buraya tanımlanması yeterlidir;
/// Üst Navbar, Sol Kenar Çubuğu, Arama ve IDE Sekmeleri otomatik güncellenir.
/// </summary>
public static class WeekRegistry
{
    private static readonly IReadOnlyList<WeekDescriptor> Weeks = BuildWeeks();

    public static IReadOnlyList<WeekDescriptor> GetAllWeeks() => Weeks;

    public static WeekDescriptor GetWeek(int weekNumber)
    {
        return Weeks.First(w => w.WeekNumber == weekNumber);
    }

    private static IReadOnlyList<WeekDescriptor> BuildWeeks()
    {
        var list = new List<WeekDescriptor>(12)
        {
            new(
                WeekNumber: 1,
                Title: "Hafta 1",
                TopicSummary: "Temel matris görüntüleri, ikili daire üretimi, uzamsal örnekleme, renk nicemleme, gri mozaik ortalama, RGB yapay/gri bant ayrıştırma, kanal permütasyonu ve 8–1 bit derinliği.",
                Assignments:
                [
                    new("H01_O01", 1, 1, "01", "Matris Gradyan Görüntüsü", "H1 · Ödev 1",
                        "Değişken N değerine göre (N+1)×(N+1) gri ton matrisi oluşturur.", () => new FrmHafta01Odev1()),
                    new("H01_O02", 1, 2, "02", "İkili Daire Matrisi", "H1 · Ödev 2",
                        "Öklid veya kare mesafe eşiğine göre siyah-beyaz daire matrisi üretir.", () => new FrmHafta01Odev2()),
                    new("H01_O03", 1, 3, "03", "Örnekleme ve Renk Nicemleme", "H1 · Ödev 3",
                        "2, 5, 10, 25, 50 piksel örnekleme ve 10, 50, 100 katlarına RGB nicemleme uygular.", () => new FrmHafta01Odev3()),
                    new("H01_O04", 1, 4, "04", "Gri Mozaik Ortalama ile Küçültme", "H1 · Ödev 4",
                        "k×k blok ortalamasıyla küçültür ve mozaikte f_gray(i, j) değerini canlı gösterir.", () => new FrmHafta01Odev4()),
                    new("H01_O05", 1, 5, "05", "RGB Yapay Renklendirme Bantları", "H1 · Ödev 5",
                        "Doğal RGB görüntüyü R00, 0G0 ve 00B yapay renk bantlarına ayırır.", () => new FrmHafta01Odev5()),
                    new("H01_O06", 1, 6, "06", "RGB Bantlarının Gri Ton Gösterimi", "H1 · Ödev 6",
                        "R, G ve B kanallarını ayrı gri-ton (RRR, GGG, BBB) görüntüler olarak sunar.", () => new FrmHafta01Odev6()),
                    new("H01_O07", 1, 7, "07", "RGB Bant Sıralaması Değiştirme", "H1 · Ödev 7",
                        "1-2-3, 2-1-3, 1-3-2, 2-3-1 ile BRG/BGR yapay kanal permütasyonlarını karşılaştırır.", () => new FrmHafta01Odev7()),
                    new("H01_O08", 1, 8, "08", "Bit Derinliği ve Çözünürlük", "H1 · Ödev 8",
                        "Gri-Ton ve RGB için 8→1 bit nicemleme ile Sayfa 71 boyutlandırma denemesini birleştirir.", () => new FrmHafta01Odev8())
                ]),

            new(
                WeekNumber: 2,
                Title: "Hafta 2",
                TopicSummary: "Dinamik parlaklık, çift sürgülü Gri & RGB histogramlı eşikleme, histogram sıkıştırma, mouse ile kontrast germe, kapalı poligon (Ray-Casting) bölge işlemleri, RGB histogramları, 10 nokta renklendirme, gece görüş ve 16M renk paleti.",
                Assignments:
                [
                    new("H02_O01", 2, 1, "01", "Dinamik Parlaklık Ayarı", "H2 · Ödev 1",
                        "TrackBar (-255..+255) ile her piksele canlı parlaklık ekler.", () => new FrmHafta02Odev01()),
                    new("H02_O02", 2, 2, "02", "Çift Sürgülü Histogramlı Eşikleme", "H2 · Ödev 2",
                        "Gri (ListBox + Maks.Piks) ve Renkli RGB (3 histogram, 6 sürgü) eşikleme.", () => new FrmHafta02Odev02()),
                    new("H02_O03", 2, 3, "03", "Histogram Sıkıştırma & Mouse RGB", "H2 · Ödev 3",
                        "Tek/çift sürgü sıkıştırma, anlık histogram ve mouse X,Y,R,G,B okuma.", () => new FrmHafta02Odev03()),
                    new("H02_O04", 2, 4, "04", "Gri Histogramdan Kontrast Arttırma", "H2 · Ödev 4",
                        "Histogram üzerinde sol tık X1 / sağ tık X2 seçerek lineer kontrast germe.", () => new FrmHafta02Odev04()),
                    new("H02_O05", 2, 5, "05", "Renkli Kontrast: Kanal vs Formül", "H2 · Ödev 5",
                        "R,G,B 6 sınırlı histogram kontrastı ile hazır C formülü karşılaştırması.", () => new FrmHafta02Odev05()),
                    new("H02_O06", 2, 6, "06", "Poligon İçi Renk/Parlaklık/Kontrast", "H2 · Ödev 6",
                        "Ray-Casting ile kapalı çokgen içi parlaklık, kontrast ve RGB kaydırma.", () => new FrmHafta02Odev06()),
                    new("H02_O07", 2, 7, "07", "Renkli R, G, B Kanal Histogramları", "H2 · Ödev 7",
                        "Ayrı ve birleşik RGB histogramları, istatistikler ve 0–255 döküm.", () => new FrmHafta02Odev07()),
                    new("H02_O08", 2, 8, "08", "10 Nokta ile S/B Renklendirme", "H2 · Ödev 8",
                        "Luminance korumalı uzamsal + gri-ton ağırlıklı renk yayılımı.", () => new FrmHafta02Odev08()),
                    new("H02_O09", 2, 9, "09", "Gece Görüş / Düşük Işık İyileştirme", "H2 · Ödev 9",
                        "Sürüklenebilir Pivot M çoklu lineer kontrast, bölgesel ışık ve yeşil filtre.", () => new FrmHafta02Odev09()),
                    new("H02_O10", 2, 10, "10", "Kişiye Özel 16M Renk Paleti", "H2 · Ödev 10",
                        "HSL spektrum, dikey ton skalası, RGB girişi ve 48 özel renk yuvası.", () => new FrmHafta02Odev10())
                ]),

            new(
                WeekNumber: 3,
                Title: "Hafta 3",
                TopicSummary: "Geometrik dönüşümler: İki tık ve sürüklemeli taşıma, 4 kenardan kayıpsız shearing, iki nokta ekseninde aynalama, büyütme/küçültme ve alias çözümleri, tutamaçlı ölçekleme, canlı ve 3-shear döndürme, kesikli kırpma.",
                Assignments:
                [
                    new("H03_O01", 3, 1, "01", "Mouse ile Resmi Taşıma (a, b)", "H3 · Ödev 1",
                        "İki noktaya tıklayarak ve basılı tutarak canlı öteleme.", () => new FrmHafta03Odev01()),
                    new("H03_O02", 3, 2, "02", "4 Kenardan Kayıpsız Shearing", "H3 · Ödev 2",
                        "Tek PictureBox'ta kümülatif 2×2 matris ile kayıpsız eğme.", () => new FrmHafta03Odev02()),
                    new("H03_O03", 3, 3, "03", "İki Nokta Ekseninde Aynalama", "H3 · Ödev 3",
                        "Tıklanan A–B doğrusu etrafında açılı simetri / yansıma.", () => new FrmHafta03Odev03()),
                    new("H03_O04", 3, 4, "04", "Oranlı Büyütme ve Alias Çözümü", "H3 · Ödev 4",
                        "İleri haritalama alias boşlukları vs Ters Bilinear karşılaştırması.", () => new FrmHafta03Odev04()),
                    new("H03_O05", 3, 5, "05", "İki Noktayla Dikdörtgen Kırpma", "H3 · Ödev 5",
                        "Mouse ile tıklanan 2 köşe arasını manuel döngüyle kırpar.", () => new FrmHafta03Odev05()),
                    new("H03_O06", 3, 6, "06", "Yüzde Oranlı Küçültme (%10–%99)", "H3 · Ödev 6",
                        "En yakın piksel ve alan ortalamalı interpolasyonla küçültme.", () => new FrmHafta03Odev06()),
                    new("H03_O07", 3, 7, "07", "Tıklanan Nokta Etrafında Döndürme", "H3 · Ödev 7",
                        "Tıklanan (x0,y0) merkezde + işaretiyle açı kadar döndürme.", () => new FrmHafta03Odev07()),
                    new("H03_O08", 3, 8, "08", "8 Tutamaçlı Etkileşimli Ölçekleme", "H3 · Ödev 8",
                        "Köşelerden orantılı, kenar ortalarından orantısız ölçekleme.", () => new FrmHafta03Odev08()),
                    new("H03_O09", 3, 9, "09", "Nearest vs Bilinear Karşılaştırma", "H3 · Ödev 9",
                        "2x–5x büyütme ve tıklanan bölgede 4× kenar yakınlaştırma.", () => new FrmHafta03Odev09()),
                    new("H03_O10", 3, 10, "10", "Canlı Çerçeveli Döndürme", "H3 · Ödev 10",
                        "Basılı tutarken 4 kenarlı dönen çerçeve önizlemesi, bırakınca döndürme.", () => new FrmHafta03Odev10()),
                    new("H03_O11", 3, 11, "11", "Açısız 3-Shear ile Döndürme", "H3 · Ödev 11",
                        "Sin/Cos/Tan olmadan kaydırma piksel miktarıyla CW / CCW döndürme.", () => new FrmHafta03Odev11()),
                    new("H03_O12", 3, 12, "12", "Alias Doldurma & Köşeden Döndürme", "H3 · Ödev 12",
                        "8/9 komşu alias doldurma ve (0,0) köşesinden kayıpsız 3-shear döndürme.", () => new FrmHafta03Odev12()),
                    new("H03_O13", 3, 13, "13", "Canlı Kesikli Çizgiyle Kırpma", "H3 · Ödev 13",
                        "Mouse sürüklerken 8 tutamaçlı kesikli çerçeve ile kırpma.", () => new FrmHafta03Odev13())
                ]),

            new(
                WeekNumber: 4,
                Title: "Hafta 4",
                TopicSummary: "Mouse ile 8 nokta (4 kaynak + 4 hedef) seçerek Gauss-Jordan 8×8 matris tersiyle perspektif düzeltme, 9 komşulu (3×3) alias giderme ve ters Bilinear haritalama.",
                Assignments:
                [
                    new("H04_O01", 4, 1, "01", "8 Noktalı Perspektif Düzeltme", "H4 · Ödev 1",
                        "Gauss-Jordan 8×8 matris tersi, 9 komşu alias doldurma ve ters Bilinear.", () => new FrmHafta04Odev01())
                ]),

            new(
                WeekNumber: 5,
                Title: "Hafta 5",
                TopicSummary: "Bulanıklaştırma filtreleri: Mean, Median ve dinamik Gauss (σ) karşılaştırması, mouse poligon ile buzlu cam sansürleme, nesne dışını bulanıklaştırma, etkileşimli Blur fırçası, Mod filtresi ve Piramit matrisi.",
                Assignments:
                [
                    new("H05_O01", 5, 1, "01", "4 Resimde Mean, Median ve Gauss", "H5 · Ödev 1",
                        "4 kategori slotta 3×3–9×9 Mean, Median ve Gauss karşılaştırması ve süreleri.", () => new FrmHafta05Odev01()),
                    new("H05_O03", 5, 2, "03", "Poligon Reklam Alanı Buzlu Cam", "H5 · Ödev 3",
                        "Mouse ile seçilen kapalı reklam bölgesine yoğun buzlu cam sansürü uygular.", () => new FrmHafta05Odev03()),
                    new("H05_O04", 5, 3, "04", "Gauss Standart Sapma (σ) Analizi", "H5 · Ödev 4",
                        "Dinamik Gauss çekirdek tablosu ve σ = 0.5, 1.0, 2.0, 4.0 karşılaştırması.", () => new FrmHafta05Odev04()),
                    new("H05_O05", 5, 4, "05", "Poligon Dışını Bulanıklaştırma", "H5 · Ödev 5",
                        "Seçili bina/nesnenin içi net kalır, dışı Mean/Median/Gauss ile bulanıklaşır.", () => new FrmHafta05Odev05()),
                    new("H05_O06", 5, 5, "06", "Etkileşimli Blur Fırçası (Tool)", "H5 · Ödev 6",
                        "Size, Kare/Daire, Edge feathering, Intensity ve algoritma seçenekli canlı fırça.", () => new FrmHafta05Odev06()),
                    new("H05_O07", 5, 6, "07", "Mod Filtresi ve Karşılaştırma", "H5 · Ödev 7",
                        "En sık tekrarlanan gri tona göre Mod filtresi vs Mean ve Median (2×2).", () => new FrmHafta05Odev07()),
                    new("H05_O08", 5, 7, "08", "Piramit Matrisi ile Bulanıklaştırma", "H5 · Ödev 8",
                        "1, 3, 5, 7... halkalı dinamik piramit matrisi tablosu ve Gauss karşılaştırması.", () => new FrmHafta05Odev08())
                ]),

            new(
                WeekNumber: 6,
                Title: "Hafta 6",
                TopicSummary: "Netleştirme algoritmaları: Mean/Median/Gauss Unsharp Masking, 3×3–11×11 aşamalı netleştirme, uç nokta korumalı akıllı normalizasyon, poligon içi net/dışı bulanık, etkileşimli Sharpen aracı ve Swap bölge aracı.",
                Assignments:
                [
                    new("H06_O01", 6, 1, "01", "Unsharp Masking (Mean/Med/Gauss)", "H6 · Ödev 1",
                        "Orijinal, Bulanık, Kenar ve Netleştirilmiş 4 aşamalı Unsharp Masking.", () => new FrmHafta06Odev01()),
                    new("H06_O02", 6, 2, "02", "Aşamalı Matris Boyutu Netleştirme", "H6 · Ödev 2",
                        "Bulanık görüntüde 3×3, 5×5, 7×7, 9×9 ve 11×11 netleştirme kıyaslaması.", () => new FrmHafta06Odev02()),
                    new("H06_O03", 6, 3, "03", "Akıllı Normalizasyonlu Netleştirme", "H6 · Ödev 3",
                        "Konvolüsyon & Unsharp ham R/G/B uçları, uç korumalı ve orijinal aralık normalizasyonu.", () => new FrmHafta06Odev03()),
                    new("H06_O04", 6, 4, "04", "Poligon İçi Net, Dışı Bulanık", "H6 · Ödev 4",
                        "Çokgen/dikdörtgen içi netleştirme, dışı bulanıklaştırma için çift algoritma paneli.", () => new FrmHafta06Odev04()),
                    new("H06_O05", 6, 5, "05", "Etkileşimli Sharpen Aracı (Tool)", "H6 · Ödev 5",
                        "Size, Kare/Daire, Edge, Intensity ve Unsharp/Konvolüsyon canlı netleştirme fırçası.", () => new FrmHafta06Odev05()),
                    new("H06_O06", 6, 6, "06", "Swap Destekli Bölge Net/Bulanık", "H6 · Ödev 6",
                        "Poligon/dikdörtgen kenar göster/gizle ve tek tıkla İç↔Dış Swap geçişi.", () => new FrmHafta06Odev06())
                ]),

            new(
                WeekNumber: 7,
                Title: "Hafta 7",
                TopicSummary: "Kenar bulma algoritmaları: Sobel, Prewitt, Roberts Cross, 5 aşamalı Canny, Bulanıklaştırma/Aşındırma farkı, 360° (10° skalalı) açı renklendirme, Compass/Kirsch/Robinson renkli kenarlar, çizgi açı ölçümü ve List<int[,]> sınır bulma.",
                Assignments:
                [
                    new("H07_O01", 7, 1, "01", "5 Kenar Bulma Karşılaştırması", "H7 · Ödev 1",
                        "5 slotlu galeride Sobel, Prewitt, Canny, Bulanıklaştırma ve Aşındırma kenarları.", () => new FrmHafta07Odev01()),
                    new("H07_O02", 7, 2, "02", "360° Çizgi Açısı Renklendirme (10°)", "H7 · Ödev 2",
                        "Sobel ve Compass ile 10° dilimli açı renklendirme + resim dışı 0°–350° renk skalası.", () => new FrmHafta07Odev02()),
                    new("H07_O03", 7, 3, "03", "6. & 7. Hafta Algoritma Merkezi", "H7 · Ödev 3",
                        "Unsharp, Konvolüsyon, Sobel Gx/Gy/Gxy, Prewitt, Roberts ve Compass kıyaslama labı.", () => new FrmHafta07Odev03()),
                    new("H07_O04", 7, 4, "04", "3 Matrisle Renkli Compass Kenar", "H7 · Ödev 4",
                        "Compass, Kirsch ve Robinson şablonlarıyla 8 yönlü renkli veya tek renk kenar bulma.", () => new FrmHafta07Odev04()),
                    new("H07_O05", 7, 5, "05", "Çizgi Açı Ölçümü: Sobel vs Compass", "H7 · Ödev 5",
                        "Siyah tuvalde düz/dağınık çizgide Sobel (2 matris) vs Compass (8 matris) açı hatası.", () => new FrmHafta07Odev05()),
                    new("H07_O06", 7, 6, "06", "List<int[,]> Yeniden Düzenli Sınır", "H7 · Ödev 6",
                        "Anlamlı Türkçe isimlerle List<int[,]> sınır bulma vs Eski 2B Dizi (int[8,9]).", () => new FrmHafta07Odev06())
                ]),

            new(
                WeekNumber: 8,
                Title: "Hafta 8",
                TopicSummary: "Bağlı bileşen etiketleme (CCL) ve morfolojik işlemler: Ceviz/fındık sayımı, düz duvar arka plan çıkarma & manzara birleştirme, 9'luk kare vs 5'lik artı & RGB aralıklı morfoloji, madeni para sayımı ve yazı/tura tespiti.",
                Assignments:
                [
                    new("H08_O01", 8, 1, "01", "Ceviz ve Fındık Sayımı (5+ Galeri)", "H8 · Ödev 1",
                        "Ters eşikleme, morfolojik temizleme, CCL ve alan tabanlı Ceviz/Fındık ayrımı.", () => new FrmHafta08Odev01()),
                    new("H08_O02", 8, 2, "02", "Arka Plan Ayırma & Manzara", "H8 · Ödev 2",
                        "Mouse ile duvar rengi seçimi, Flood-Fill / Global RGB maske ve manzara birleştirme.", () => new FrmHafta08Odev02()),
                    new("H08_O03", 8, 3, "03", "9'luk Kare / 5'lik Artı & RGB Morfoloji", "H8 · Ödev 3",
                        "Tuz-biber şablon kıyaslaması ve RGB kanal aralıklı genişletme/daraltma/kapama.", () => new FrmHafta08Odev03()),
                    new("H08_O04", 8, 4, "04", "Madeni Para Sayımı & Yazı/Tura", "H8 · Ödev 4",
                        "x1/x2/y1/y2 çap ölçümüyle 25kr/50kr/1TL toplam tutar ve iç kenar Yazı/Tura tespiti.", () => new FrmHafta08Odev04())
                ]),

            new(
                WeekNumber: 9,
                Title: "Hafta 9",
                TopicSummary: "Aritmetik operatörler, arka plan çıkarma ve hareket analizi: Gece görüş kamerası, gölgeli yazı okuma, iki resmi toplama, YSA bant ayırma, kamera sapma açısı, ağaç/insan ayrımı, ışığa dayanıklı otomasyon, çapraz filigran, lokal adaptif yazı, otomatik zoomlu ve büyük nesne filtreli foto-kapan, cam yansıma giderme.",
                Assignments:
                [
                    new("H09_O01", 9, 1, "01", "Gece Görüş: Sabit & Normalizasyon", "H9 · Ödev 1",
                        "Karanlık akışta sabit değer ekleme (+C) ve sürgülü [Alt..255] normalizasyon.", () => new FrmHafta09Odev01()),
                    new("H09_O02", 9, 2, "02", "Gölgeli Kağıttan Yazı Okuma", "H9 · Ödev 2",
                        "Arka plan çıkarma → Mutlak Fark → Negatif → TrackBar (170) ile net yazı.", () => new FrmHafta09Odev02()),
                    new("H09_O03", 9, 3, "03", "İki Resmi Toplama (3 Yöntem)", "H9 · Ödev 3",
                        "Çift sürgülü manuel, ortalama parlaklıktan otomatik ölçek ve normalizasyon.", () => new FrmHafta09Odev03()),
                    new("H09_O04", 9, 4, "04", "Gölgeli Bantta 2 Renkli (YSA) Ayırma", "H9 · Ödev 4",
                        "Boş bant çıkarımı + morfoloji + Otsu ile YSA'ya hazır 0/255 ürün ayırma.", () => new FrmHafta09Odev04()),
                    new("H09_O05", 9, 5, "05", "Hareket Sensörü & Kamera Sapma Açısı", "H9 · Ödev 5",
                        "Ekran merkezi (+) ve hedef merkezi (+) arası dx/dy ve Pan° / Tilt° dönme açısı.", () => new FrmHafta09Odev05()),
                    new("H09_O06", 9, 6, "06", "Ağaç vs İnsan Ayrımı & (+) Artikıl", "H9 · Ödev 6",
                        "Alan, kompaktlık, en-boy oranı ve parçalanmışlıkla insanı kırmızı (+) ile takip.", () => new FrmHafta09Odev06()),
                    new("H09_O07", 9, 7, "07", "Işığa Dayanıklı Fabrika Otomasyonu", "H9 · Ödev 7",
                        "Değişken ortam ışığında klasik sabit eşik vs adaptif kazanç düzeltmeli ayırma.", () => new FrmHafta09Odev07()),
                    new("H09_O08", 9, 8, "08", "Çapraz ve Saydam Filigran (Watermark)", "H9 · Ödev 8",
                        "Ayarlanabilir metin, font, renk, -90°..+90° açı, alpha saydamlık ve çapraz döşeme.", () => new FrmHafta09Odev08()),
                    new("H09_O09", 9, 9, "09", "Gelişmiş Gölgeli Yazı İyileştirme", "H9 · Ödev 9",
                        "Klasik çıkarma vs Oransal Bölme (Division) vs Lokal Adaptif (Ortalama-C/Sauvola).", () => new FrmHafta09Odev09()),
                    new("H09_O10", 9, 10, "10", "Otomatik Zoomlu Foto-Kapan", "H9 · Ödev 10",
                        "Hareketli hedefi daire/(+)/çerçeve ile işaretler ve Bilinear ile zoom panelinde büyütür.", () => new FrmHafta09Odev10()),
                    new("H09_O11", 9, 11, "11", "Camdaki Yansımayı Kaldırma", "H9 · Ödev 11",
                        "Poligon/dikdörtgen/otomatik cam maskesiyle oda aydınlık + dış manzara net birleştirme.", () => new FrmHafta09Odev11()),
                    new("H09_O12", 9, 12, "12", "Büyük Nesne Filtreli Foto-Kapan", "H9 · Ödev 12",
                        "Morfolojik açma + Min Alan filtresiyle yaprak/sinek eler, büyük nesnelere (+) koyar.", () => new FrmHafta09Odev12())
                ]),

            new(
                WeekNumber: 10,
                Title: "Hafta 10",
                TopicSummary: "Mantıksal operatörler ve bitsel işlemler: AND maskeleme (dış bulanık & büyüteç), günlük yaşam AND/NAND/OR/NOR/XOR uygulamaları, 0. ve 5. bit çıkarma/ekleme, 0. biti gizleyip 7 biti yansıtma ve Bit Shift (Mantıksal / Rotate).",
                Assignments:
                [
                    new("H10_O01", 10, 1, "01", "AND Maskeleme: Dış Bulanık & Büyütme", "H10 · Ödev 1",
                        "Dairesel/poligon AND maskesiyle Slayt 25 aydınlatma, dış bulanık ve hedef büyüteci.", () => new FrmHafta10Odev01()),
                    new("H10_O02", 10, 2, "02", "Günlük Yaşam Mantıksal Operatörler", "H10 · Ödev 2",
                        "Endüstriyel masa (AND/OR/NOR/XOR), grafik bindirme (OR/XOR) ve sabit sayı maskesi.", () => new FrmHafta10Odev02()),
                    new("H10_O03", 10, 3, "03", "0. ve 5. Bit Çıkarma ve Ekleme", "H10 · Ödev 3",
                        "0. Bit (MSB/128) ve 5. Bit (4) düzlemlerini çıkarıp fark ve toplam görüntülerini üretir.", () => new FrmHafta10Odev03()),
                    new("H10_O04", 10, 4, "04", "0. Biti Gizle, Diğer 7 Biti Yansıt", "H10 · Ödev 4",
                        "Sadece 0. Bit (&128) vs 0. Bit hariç 7 Bit (&127) ve 8-bit etkileşimli CheckBox maskesi.", () => new FrmHafta10Odev04()),
                    new("H10_O05", 10, 5, "05", "Bit Shift (Bitsel Kaydırma)", "H10 · Ödev 5",
                        "Sola (<<) / Sağa (>>) 1–7 bit mantıksal/dairesel kaydırma ve canlı piksel ikili dönüşümü.", () => new FrmHafta10Odev05())
                ]),

            new(
                WeekNumber: 11,
                Title: "Hafta 11",
                TopicSummary: "Dönüşüm algoritmaları (Hough Transform): Kartezyen parametre uzayı (c = -mx + y), Polar Hough doğru tespiti (ρ = x·cosθ + y·sinθ, ısı haritası & NMS) ve 3B akümülatör A[a, b, r] ile Hough daire tespiti.",
                Assignments:
                [
                    new("H11_O01", 11, 1, "01", "Hough Doğru Tespiti (Kartezyen & Polar)", "H11 · Uyg 1",
                        "c = -mx + y parametre uzayı ve ρ = x·cosθ + y·sinθ akümülatör ısı haritası ile doğru tespiti.", () => new FrmHafta11Odev01()),
                    new("H11_O02", 11, 2, "02", "Hough Daire Tespiti (3B Akümülatör)", "H11 · Uyg 2",
                        "Gri → Gauss → Canny → A[a, b, r] akümülatörü ile arka planda daire merkezi ve yarıçap tespiti.", () => new FrmHafta11Odev02())
                ]),

            new(
                WeekNumber: 12,
                Title: "Hafta 12",
                TopicSummary: "Yapay Sinir Ağları (YSA): 2-2-1 Sigmoid çok katmanlı algılayıcı, Slayt 45 başlangıç ağırlıklarıyla 1. iterasyon adım adım momentumlu geri yayılım raporu, XOR eğitimi, MSE hata grafiği ve canlı ağ diyagramı.",
                Assignments:
                [
                    new("H12_O01", 12, 1, "01", "XOR Yapay Sinir Ağı (YSA & Geri Yayılım)", "H12 · Uyg 1",
                        "2-2-1 Sigmoid YSA: adım adım 6 ondalıklı çözüm, XOR eğitimi, MSE hata grafiği ve canlı ağ şeması.", () => new FrmHafta12Odev01())
                ])
        };

        return list;
    }
}
