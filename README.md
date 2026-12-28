# Yapay Zekâ Destekli Kırtasiye Stok Otomasyonu

## Proje Bilgileri

- Geliştirici: Muhammed Azem Gökçer
- Ders: Nesne Tabanlı Programlama
- Proje Türü: Bireysel Dönem Projesi

## Projenin Amacı

Bu proje, kırtasiye işletmelerinin ürünlerini ve stok hareketlerini
dijital ortamda yönetebilmesi amacıyla geliştirilmiştir.
Uygulama sayesinde stok takibi, maliyet hesaplama ve ürünlerin
kategorilere ayrılması işlemleri gerçekleştirilebilmektedir.

## Kullanılan Teknolojiler

- C#
- .NET 10
- Windows Forms
- Visual Studio 2026
- DevExpress
- SQLite
- ADO.NET
- GitHub

## Uygulama Özellikleri

- Ürün ekleme, silme ve güncelleme
- Ürün ve kategori bazlı arama
- Stok giriş ve çıkış işlemleri
- Kritik stok uyarısı
- Stok hareket geçmişi
- Alış ve satış fiyatlarının yönetimi
- Toplam stok maliyeti hesaplama
- Potansiyel brüt kâr hesaplama
- Yapay zekâ destekli kategori önerisi
- Excel ve PDF formatında dışa aktarma
- Yetersiz stok kontrolü

## Yapay Zekâ Entegrasyonu

Uygulamada ürün isimlerine göre kategori önerisinde bulunan
yerel bir makine öğrenmesi modeli kullanılmaktadır.

Model, ağırlıklı K-En Yakın Komşu (KNN) algoritması ve Jaccard
benzerlik yönteminden yararlanmaktadır. Girilen ürün adı,
örnek ürünler ve veritabanındaki mevcut ürünlerle karşılaştırılarak
uygun kategori önerilmektedir.

Bu özellik internet bağlantısına ihtiyaç duymadan çalışmaktadır.

## Veritabanı Tasarımı

SQLite veritabanında üç temel tablo bulunmaktadır.

| Tablo | Açıklama |
|-------|----------|
| Kategori | Ürün kategorilerini saklar. |
| Urun | Ürün bilgilerini ve fiyatlarını saklar. |
| Hareket | Stok giriş ve çıkış işlemlerini saklar. |

Kategori ile Urun arasında bire çok ilişki bulunmaktadır.
Urun ile Hareket arasında bire çok ilişki bulunmaktadır.

## Nesne Tabanlı Programlama

Projede aşağıdaki nesne tabanlı programlama kavramları kullanılmıştır.

- Sınıflar ve nesneler
- Kapsülleme
- Kalıtım
- Çok biçimlilik
- Arayüzler (Interface)
- Generic koleksiyonlar
- İstisna yönetimi (Try-Catch)

## Proje Dosyaları

| Dosya | Görevi |
|-------|--------|
| Program.cs | Kullanıcı arayüzü ve uygulama işlemleri |
| Depo.cs | Veritabanı bağlantısı ve veri işlemleri |
| Oneri.cs | Yapay zekâ destekli kategori öneri modeli |
| schema.sql | Veritabanı tablo ve ilişki tanımları |
| Stok.csproj | Proje yapılandırması ve bağımlılıklar |

## Kurulum ve Çalıştırma

1. Projeyi GitHub üzerinden indirin.
2. ZIP dosyasını klasöre çıkarın.
3. Visual Studio 2026 ve .NET 10 SDK kurulumunu gerçekleştirin.
4. DevExpress WinForms bileşenlerini kurun ve lisansı etkinleştirin.
5. Stok.csproj dosyasını Visual Studio ile açın.
6. NuGet paketlerinin yüklenmesini bekleyin.
7. F5 tuşuna basarak uygulamayı çalıştırın.

Veritabanı ilk çalıştırmada otomatik olarak oluşturulmaktadır.

## Geliştirme Süreci

Projenin geliştirilmesi sırasında kodlama, hata giderme ve
dokümantasyon çalışmalarında ChatGPT desteğinden yararlanılmıştır.
