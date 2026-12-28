using Microsoft.Data.Sqlite;
using System.Data;

namespace Stok;

internal sealed class Depo : IDisposable
{
    readonly SqliteConnection db;
    public Depo()
    {
        var klasor = Directory.CreateDirectory(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KalemStok"));
        db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(klasor.FullName,"stok.db"), ForeignKeys = true
        }.ToString());
        db.Open();
        using var kontrol = db.CreateCommand();
        kontrol.CommandText="PRAGMA user_version";
        if(Convert.ToInt32(kontrol.ExecuteScalar())==0)
        {
            var yol=Path.Combine(klasor.FullName,$"stok-onceki-{DateTime.Now:yyyyMMdd-HHmmss-fff}.db");
            using var yedek=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=yol}.ToString());
            yedek.Open();
            db.BackupDatabase(yedek);

            Yaz(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"schema.sql")));
            Yaz("""
                BEGIN IMMEDIATE;
                ALTER TABLE Urun ADD COLUMN Alis INTEGER NOT NULL DEFAULT 0 CHECK(Alis>=0);
                ALTER TABLE Urun ADD COLUMN Satis INTEGER NOT NULL DEFAULT 0 CHECK(Satis>=0);
                PRAGMA user_version=2;
                COMMIT;
                """);
        }
    }
    SqliteCommand Komut(string sql, params object[] veri)
    {
        var k = db.CreateCommand();
        k.CommandText = sql;
        for(int i=0; i<veri.Length; i++) k.Parameters.AddWithValue("$p"+i,veri[i]);
        return k;
    }
    void Yaz(string sql, params object[] veri)
    {
        using var k = Komut(sql,veri);
        k.ExecuteNonQuery();
    }
    DataTable Oku(string sql, params object[] veri)
    {
        using var k = Komut(sql,veri);
        using var reader = k.ExecuteReader();
        var tablo = new DataTable();
        tablo.Load(reader);
        return tablo;
    }
    public DataTable Kategoriler() => Oku("SELECT * FROM Kategori ORDER BY Id");
    public DataTable Liste()
    {
        var t=Oku("""
        SELECT u.Id,u.Ad AS Ürün,k.Ad AS Kategori,coalesce(sum(h.Fark),0) AS Adet,
        u.Esik AS Eşik,u.Alis AS MaliyetKurus,u.Satis AS FiyatKurus, CASE WHEN coalesce(sum(h.Fark),0)<=u.Esik THEN 'Kritik' ELSE 'Yeterli' END AS Durum
        FROM Urun u JOIN Kategori k ON k.Id=u.KategoriId
        LEFT JOIN Hareket h ON h.UrunId=u.Id GROUP BY u.Id ORDER BY u.Id DESC
        """);
        foreach(string ad in new[]{"Alış","Satış","Değer","Potansiyel"})
            t.Columns.Add(ad,typeof(decimal));
        foreach(DataRow r in t.Rows)
        {
            decimal al=Convert.ToDecimal(r["MaliyetKurus"])/100m, sat=Convert.ToDecimal(r["FiyatKurus"])/100m;
            decimal n=Convert.ToDecimal(r["Adet"]);
            r["Alış"]=al;
            r["Satış"]=sat;
            r["Değer"]=n*al;
            r["Potansiyel"]=n*(sat-al);
        }
        t.Columns.Remove("MaliyetKurus");
        t.Columns.Remove("FiyatKurus");
        return t;
    }
    public DataTable Gecmis(long id) => Oku("""
        SELECT Tarih, CASE WHEN Fark>0 THEN 'Giriş' ELSE 'Çıkış' END AS İşlem, abs(Fark) AS Adet
        FROM Hareket WHERE UrunId=$p0 ORDER BY Id DESC
        """,id);
    public void Kaydet(long? id,string ad,long kategori,int esik,decimal alis,decimal satis)
    {
        if(string.IsNullOrWhiteSpace(ad)) throw new ArgumentException("Ürün adını yaz.");
        long a=decimal.ToInt64(decimal.Round(alis*100m)), b=decimal.ToInt64(decimal.Round(satis*100m));
        if(id==null) Yaz("INSERT INTO Urun(Ad,KategoriId,Esik,Alis,Satis) VALUES($p0,$p1,$p2,$p3,$p4)",ad.Trim(),kategori,esik,a,b);
        else Yaz("UPDATE Urun SET Ad=$p0,KategoriId=$p1,Esik=$p2,Alis=$p3,Satis=$p4 WHERE Id=$p5",ad.Trim(),kategori,esik,a,b,id.Value);
    }
    public void Sil(long id) => Yaz("DELETE FROM Urun WHERE Id=$p0",id);
    public void Isle(long id,int fark) => Yaz("INSERT INTO Hareket(UrunId,Fark) VALUES($p0,$p1)",id,fark);
    public void Dispose() => db.Dispose();
}
