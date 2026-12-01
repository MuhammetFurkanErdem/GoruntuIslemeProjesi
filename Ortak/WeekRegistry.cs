using GoruntuIslemeProjesi.Hafta01;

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
                    new(
                        Key: "H01_O01",
                        WeekNumber: 1,
                        Order: 1,
                        Code: "01",
                        Title: "Matris Gradyan Görüntüsü",
                        TabTitle: "H1 · Ödev 1",
                        ShortDescription: "Değişken N değerine göre (N+1)×(N+1) gri ton matrisi oluşturur.",
                        CreateForm: () => new FrmHafta01Odev1()),
                    new(
                        Key: "H01_O02",
                        WeekNumber: 1,
                        Order: 2,
                        Code: "02",
                        Title: "İkili Daire Matrisi",
                        TabTitle: "H1 · Ödev 2",
                        ShortDescription: "Öklid veya kare mesafe eşiğine göre siyah-beyaz daire matrisi üretir.",
                        CreateForm: () => new FrmHafta01Odev2()),
                    new(
                        Key: "H01_O03",
                        WeekNumber: 1,
                        Order: 3,
                        Code: "03",
                        Title: "Örnekleme ve Renk Nicemleme",
                        TabTitle: "H1 · Ödev 3",
                        ShortDescription: "2, 5, 10, 25, 50 piksel örnekleme ve 10, 50, 100 katlarına RGB nicemleme uygular.",
                        CreateForm: () => new FrmHafta01Odev3()),
                    new(
                        Key: "H01_O04",
                        WeekNumber: 1,
                        Order: 4,
                        Code: "04",
                        Title: "Gri Mozaik Ortalama ile Küçültme",
                        TabTitle: "H1 · Ödev 4",
                        ShortDescription: "k×k blok ortalamasıyla küçültür ve mozaikte f_gray(i, j) değerini canlı gösterir.",
                        CreateForm: () => new FrmHafta01Odev4()),
                    new(
                        Key: "H01_O05",
                        WeekNumber: 1,
                        Order: 5,
                        Code: "05",
                        Title: "RGB Yapay Renklendirme Bantları",
                        TabTitle: "H1 · Ödev 5",
                        ShortDescription: "Doğal RGB görüntüyü R00, 0G0 ve 00B yapay renk bantlarına ayırır.",
                        CreateForm: () => new FrmHafta01Odev5()),
                    new(
                        Key: "H01_O06",
                        WeekNumber: 1,
                        Order: 6,
                        Code: "06",
                        Title: "RGB Bantlarının Gri Ton Gösterimi",
                        TabTitle: "H1 · Ödev 6",
                        ShortDescription: "R, G ve B kanallarını ayrı gri-ton (RRR, GGG, BBB) görüntüler olarak sunar.",
                        CreateForm: () => new FrmHafta01Odev6()),
                    new(
                        Key: "H01_O07",
                        WeekNumber: 1,
                        Order: 7,
                        Code: "07",
                        Title: "RGB Bant Sıralaması Değiştirme",
                        TabTitle: "H1 · Ödev 7",
                        ShortDescription: "1-2-3, 2-1-3, 1-3-2, 2-3-1 ile BRG/BGR yapay kanal permütasyonlarını karşılaştırır.",
                        CreateForm: () => new FrmHafta01Odev7()),
                    new(
                        Key: "H01_O08",
                        WeekNumber: 1,
                        Order: 8,
                        Code: "08",
                        Title: "Bit Derinliği ve Çözünürlük",
                        TabTitle: "H1 · Ödev 8",
                        ShortDescription: "Gri-Ton ve RGB için 8→1 bit nicemleme ile Sayfa 71 boyutlandırma denemesini birleştirir.",
                        CreateForm: () => new FrmHafta01Odev8())
                ])
        };

        for (int week = 2; week <= 12; week++)
        {
            list.Add(new WeekDescriptor(
                WeekNumber: week,
                Title: $"Hafta {week}",
                TopicSummary: "Bu hafta henüz eklenmedi. İlgili haftanın ödevleri geliştirildiğinde burada listelenecektir.",
                Assignments: Array.Empty<AssignmentDescriptor>()));
        }

        return list;
    }
}
