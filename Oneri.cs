using System.Globalization;
namespace Stok;

internal interface ISiniflandirici
{
    string? Tahmin(string ad);
}

// Ağırlıklı 3-NN: kelime kümeleri arasındaki Jaccard benzerliği.
internal sealed class KategoriModeli : ISiniflandirici
{
    readonly List<(string Ad,string Sinif)> ornekler = new()
    {
        ("kurşun kalem","Yazı gereçleri"),("tahta kalemi","Yazı gereçleri"),
        ("çizgili defter","Kâğıt ürünleri"),("fotokopi kağıdı","Kâğıt ürünleri"),
        ("tükenmez kalem","Yazı gereçleri"),("fosforlu kalem","Yazı gereçleri"),
        ("silgi","Yazı gereçleri"),("kalemtıraş","Yazı gereçleri"),
        ("not kağıdı","Kâğıt ürünleri"),("zarf","Kâğıt ürünleri"),
        ("dosya","Ofis malzemeleri"),("klasör","Ofis malzemeleri"),
        ("yapıştırıcı","Ofis malzemeleri"),("makas","Ofis malzemeleri"),
        ("zımba","Ofis malzemeleri"),("ataş","Ofis malzemeleri")
    };
    public void Ogren(string ad,string sinif) => ornekler.Insert(0,(ad,sinif));
    static HashSet<string> Kelimeler(string ad) => ad.ToLower(CultureInfo.GetCultureInfo("tr-TR"))
        .Replace('â','a').Replace('-',' ').Replace('/',' ')
        .Split(' ',StringSplitOptions.RemoveEmptyEntries).ToHashSet();
    public string? Tahmin(string ad)
    {
        var a = Kelimeler(ad);
        var adaylar=new List<(double Puan,string Sinif)>();

        foreach(var o in ornekler)
        {
            var b = Kelimeler(o.Ad);
            double skor = (double)a.Intersect(b).Count()/a.Union(b).Count();
            if(skor>0) adaylar.Add((skor,o.Sinif));
        }
        var oylar=adaylar.OrderByDescending(x=>x.Puan).Take(3)
            .GroupBy(x=>x.Sinif).Select(g=>new { Ad=g.Key, Oy=g.Sum(x=>x.Puan*x.Puan) })
            .OrderByDescending(x=>x.Oy).ToList();
        if(oylar.Count==0 || (oylar.Count>1 && oylar[0].Oy==oylar[1].Oy)) return null;
        return oylar[0].Ad;
    }
}
