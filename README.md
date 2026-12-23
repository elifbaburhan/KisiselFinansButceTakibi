# Kişisel Finans ve Bütçe Takibi

Gelir ve giderlerinizi kaydedip aylık bütçenizi takip edebileceğiniz, **yapay zeka destekli** bir Windows masaüstü uygulaması.
Nesne Tabanlı Programlama dersi dönem projesi olarak C#, DevExpress WinForms ve SQLite ile geliştirilmiştir.

## Özellikler

- **İşlem yönetimi (CRUD):** Gelir/gider ekleme, listeleme, güncelleme ve silme; hesap, kategori, ödeme yöntemi, tarih, açıklama ve taksit bilgisi
- **Aylık özet:** Toplam gelir, gider, net bakiye, tasarruf oranı ve önümüzdeki 3 ayın taksit yükü
- **Şifreli giriş:** İlk açılışta şifre oluşturulur, sonraki açılışlarda sorulur; "Veri & Yedek" sayfasından değiştirilebilir
- **Hızlı giriş:** Ana sayfanın ve Harcamalarım sayfasının üstünde, pencere açmadan tek satırda harcama/gelir kaydı
- **Ana Sayfa:** Hangi bankanın hangi kartında ne kadar kaldığı, her karttan nereye harcandığı ve her işlemden sonra kalan tutar; kart/hesap ekleme, düzenleme, silme
- **Cüzdanım:** Toplam para, harcanan ve kalan; nereye ve hangi karttan harcandığı, paranın gün gün seyri
- **Bütçe limitleri:** Gider kategorilerine aylık limit; %75 ve %90 eşiklerinde renkli uyarı
- **Sabit (tekrarlayan) işlemler:** Maaş, kira gibi kalemleri tek tıkla seçili aya aktarma (aynı ay için iki kez oluşturulmaz)
- **Birikim kumbaraları:** Hedef tutar ve ilerleme çubuğu
- **6 aylık trend** ve **kategori dağılımı**
- **Dışa/içe aktarma:** Excel (.xlsx), CSV, JSON yedeği, JSON'dan geri yükleme, yazdırma önizleme
- **Yapay zeka asistanı:** Ayın bütçesini yorumlayıp tasarruf önerileri üretir ve doğal dille sorulan soruları yanıtlar ("Bu ay en çok nereye harcadım?")
- **Web paneli görünümünde arayüz:** Gradyan sol menü, renkli özet kartları, halka ve çubuk grafikler, rozetli tablolar, bildirim balonları
- Açık/karanlık tema (tek tıkla)

## Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil / Platform | C# 14, .NET 10, Windows Forms |
| Geliştirme ortamı | Visual Studio 2026 |
| Arayüz | DevExpress WinForms 26.2 (NavigationFrame, GridControl, AlertControl, LookUpEdit, SpinEdit...) + GDI+ ile özel çizilmiş bileşenler (kart, grafik, menü) |
| Veritabanı | SQLite |
| Veri erişimi | Entity Framework Core 10 (Code-First, migration) |
| Yapay zeka | Ollama (yerel LLM, varsayılan `llama3.2`) ve isteğe bağlı Google Gemini API |
| Sürüm kontrolü | Git / GitHub |

## Kurulum ve Çalıştırma

### Gereksinimler

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü)
- DevExpress WinForms 26.2 (deneme veya lisanslı sürüm; [devexpress.com/products/try](https://www.devexpress.com/products/try))
- *(Yapay zeka için, isteğe bağlı)* [Ollama](https://ollama.com) veya bir Gemini API anahtarı

### Adımlar

1. Repoyu klonlayın:
   ```powershell
   git clone https://github.com/elifbaburhan/KisiselFinansButceTakibi.git
   ```
2. `KisiselFinansApp/KisiselFinansApp.slnx` dosyasını Visual Studio ile açın.
3. NuGet paketleri otomatik geri yüklenir. **F5** ile çalıştırın.

Veritabanı ilk açılışta otomatik oluşturulur (`finans.db`, uygulamanın çalıştığı klasörde). Örnek kategoriler, hesaplar,
sabit işlemler, kumbaralar ve bütçe limitleri hazır gelir. Ayrıca bir kurulum gerekmez.

### Yapay zeka ayarı

Uygulama yapay zeka sağlayıcılarını sırayla dener: **önce Ollama, sonra Gemini**. Hiçbiri yoksa kural tabanlı yerel analiz çalışmaya devam eder.

**Ollama (önerilen, ücretsiz ve çevrimdışı):**
```powershell
ollama pull llama3.2
```
Ollama açıkken uygulama modeli açılışta arka planda yükler. Farklı bir model için `OLLAMA_MODEL` ortam değişkenini ayarlayın
(ör. Türkçede daha başarılı olan `qwen2.5:7b`).

**Google Gemini (isteğe bağlı):** Anahtar **koda veya repoya yazılmaz**, ortam değişkeninden okunur:
```powershell
setx GEMINI_API_KEY "anahtarınız"
```

### Ortam değişkenleri

| Değişken | Açıklama | Varsayılan |
|---|---|---|
| `FINANS_DB_YOLU` | Veritabanı dosyasının yolu | `<uygulama klasörü>\finans.db` |
| `OLLAMA_URL` | Ollama sunucu adresi | `http://localhost:11434` |
| `OLLAMA_MODEL` | Kullanılacak Ollama modeli | `llama3.2` |
| `GEMINI_API_KEY` | Google Gemini API anahtarı | *(tanımsız: Gemini kullanılmaz)* |

### Veritabanı şemasını değiştirmek

`dotnet-ef` aracı repoda yerel araç olarak tanımlıdır:
```powershell
dotnet tool restore
```
```powershell
dotnet ef migrations add YeniDegisiklik --project KisiselFinansApp/KisiselFinansApp --output-dir Data/Migrations
```

## Mimari

Uygulama üç katmandan oluşur. Arayüz yalnızca servis **arayüzlerini** (interface) tanır; nesneler `Program.cs` içinde oluşturulup
forma constructor üzerinden verilir.

```
Arayüz (UI)            Form1 (kabuk), Sayfalar/*, IslemDialogu, Bilesenler/*
   │  IFinansServisi, IRaporServisi, IButceAnalizServisi
İş mantığı (Services)  FinansServisi, RaporServisi, ButceAnalizServisi, OllamaSaglayici, GeminiSaglayici
   │  IDepo<T>, FinansDbContext
Veri erişimi (Data)    FinansDbContext, Depo<T>, Migrations  →  SQLite (finans.db)
```

### Klasör yapısı

```
KisiselFinansApp/KisiselFinansApp/
├── Program.cs                 Uygulama girişi, katmanların bağlanması
├── Form1.cs                   Uygulama kabuğu: sol menü, üst çubuk, sayfa çerçevesi, bildirimler
├── Models/
│   ├── TemelVarlik.cs         Soyut temel sınıf, IslemTuru, OdemeYontemi, DogrulamaHatasi
│   ├── Varliklar.cs           Kategori, Hesap, Kullanici, Islem, ButceHedefi, TekrarlayanIslem, BirikimKumbarasi
│   └── Raporlar/              Arayüzde gösterilen salt-okunur görünüm modelleri (record)
├── Data/
│   ├── FinansDbContext.cs     EF Core bağlamı, ilişkiler, başlangıç verileri, kayıt öncesi doğrulama
│   ├── Depolar/Depo.cs        Generic IDepo<T> / Depo<T>
│   └── Migrations/            Veritabanı şeması geçmişi
├── Services/
│   ├── IFinansServisi.cs, FinansServisi.cs   CRUD işlemleri
│   ├── KimlikServisi.cs                      Giriş şifresi (tuzlu PBKDF2 özeti)
│   ├── RaporServisi.cs                       Aylık özet, cüzdan özeti, bütçe durumu, CSV/JSON dışa aktarma
│   └── YapayZeka/                            Sağlayıcılar ve bütçe analiz servisi
└── UI/
    ├── Sayfalar/              SayfaTemeli (soyut) ve 9 sayfa: Ana Sayfa, Harcamalarım, Cüzdanım, Aylık Özet, Bütçe, Kumbaralar, Sabitler, Yapay Zeka, Veri & Yedek
    ├── Bilesenler/            Tema paleti, özel çizimli kart/grafik/menü bileşenleri, web tarzı ızgara
    ├── GirisFormu.cs          Şifreli giriş / ilk şifre oluşturma ekranı
    ├── HizliIslemKarti.cs     Tek satırda harcama/gelir girişi
    ├── IslemDialogu.cs        İşlem ekleme/düzenleme penceresi
    ├── FormDialogu.cs         Kart/hesap ve şifre değiştirme pencereleri
    └── SvgIkonlar.cs          Kodla üretilen SVG ikonlar
```

### Nesne tabanlı programlama kavramları

| Kavram | Nerede |
|---|---|
| Sınıflar ve nesneler | `Models/Varliklar.cs` içindeki yedi varlık sınıfı |
| Kapsülleme | Hesaplanan salt-okunur özellikler (`Islem.BakiyeEtkisi`, `BirikimKumbarasi.TamamlanmaOrani`), `private readonly` alanlar, `BirikimKumbarasi.ParaEkle` ile kontrollü durum değişikliği |
| Kalıtım | Tüm varlıklar `TemelVarlik`'ten; `OllamaSaglayici` ve `GeminiSaglayici` `HttpYapayZekaSaglayici`'dan; tüm sayfalar `SayfaTemeli`'nden; özel bileşenler `CizimKontrolu`'ndan türer |
| Soyut sınıf | `TemelVarlik`, `HttpYapayZekaSaglayici`, `SayfaTemeli`, `CizimKontrolu` |
| Çok biçimlilik | Her varlık `DogrulamaKurallariniUygula`'yı kendi kurallarıyla ezer; `FinansDbContext.SaveChanges` hepsini `TemelVarlik` olarak doğrular. Sağlayıcılar `IstekOlustur` / `YanittanMetniAl`'ı farklı uygular (Template Method). Ana form sayfaları yalnızca `SayfaTemeli` olarak tanır; her sayfa `Yenile()` ve `Baslik`'ı kendine göre uygular; bileşenler `Ciz()`'i ezer |
| Arayüzler (interface) | `IFinansServisi`, `IRaporServisi`, `IButceAnalizServisi`, `IYapayZekaSaglayici`, `IDepo<T>` |
| Generic yapılar | `IDepo<T>` / `Depo<T> where T : TemelVarlik` |
| Koleksiyonlar | `List<T>`, `Dictionary<K,V>`, `HashSet<T>`, `IReadOnlyList<T>`, LINQ |
| İstisna yönetimi | Özel `DogrulamaHatasi`; servislerde anlamlı mesajlı istisnalar; arayüzde `try/catch` ile kullanıcıya uyarı; yapay zeka hatasında yerel analize geri dönüş |
| Bağımlılıkların dışarıdan verilmesi | Servisler ve form, bağımlılıklarını constructor parametresi olarak alır |

## Veritabanı Tasarımı

```mermaid
erDiagram
    Kategoriler ||--o{ Islemler : "sınıflandırır"
    Hesaplar ||--o{ Islemler : "içerir"
    Kategoriler ||--o{ ButceHedefleri : "limit"
    TekrarlayanIslemler ||--o{ Islemler : "oluşturur"
    Kategoriler ||--o{ TekrarlayanIslemler : "kategori"
    Hesaplar ||--o{ TekrarlayanIslemler : "hesap"

    Kategoriler {
        int Id PK
        string Ad
        string Tur
        bool VarsayilanMi
    }
    Hesaplar {
        int Id PK
        string Ad
        decimal AcilisBakiyesi
        string Banka
        string Tip
        decimal KartLimiti
    }
    Islemler {
        int Id PK
        int HesapId FK
        int KategoriId FK
        int TekrarlayanIslemId FK
        string Tur
        decimal Tutar
        date Tarih
        string OdemeYontemi
        int TaksitSayisi
        string Aciklama
    }
    ButceHedefleri {
        int Id PK
        int KategoriId FK
        int Ay
        int Yil
        decimal AylikLimit
    }
    TekrarlayanIslemler {
        int Id PK
        string Baslik
        string Tur
        int KategoriId FK
        int HesapId FK
        decimal Tutar
        int AyinGunu
        bool AktifMi
    }
    Kullanicilar {
        int Id PK
        string Ad
        blob SifreOzeti
        blob SifreTuzu
        int TekrarSayisi
    }
    Kumbaralar {
        int Id PK
        string Ad
        decimal MevcutTutar
        decimal HedefTutar
    }
```

- Hesap bakiyesi saklanmaz, `AcilisBakiyesi + işlemler` olarak hesaplanır; böylece tutarsızlık oluşmaz.
- Giriş şifresi düz metin saklanmaz (PBKDF2-SHA256, rastgele tuz). Şifre yalnızca uygulamanın açılışını korur; `finans.db` dosyasının kendisi şifrelenmez.
- Limiti girilmiş kredi kartında "kalan" = limit + bakiye (kullanılabilir limit). Kart limitleri Cüzdanım'daki toplam paraya katılmaz, kart borcu düşülür.
- Bütçe limiti tanımlandığı aydan itibaren, yeni bir limit girilene kadar geçerlidir.
- İşlem bulunan hesap ve kategoriler silinemez (`Restrict`); sabit işlem silinirse ondan üretilmiş işlemler korunur (`SetNull`).
- Kategori+tür, hesap adı, kumbara adı ve kategori+dönem için benzersiz indeksler vardır.

## Yapay Zeka Kullanımı

- **Uygulama özelliği olarak:** `Services/YapayZeka` altındaki servis, seçili ayın özetini (gelir/gider, kategori dağılımı,
  limitler, trend, en büyük giderler, bakiyeler) metin bağlamına çevirip modele gönderir. Model yalnızca bu veriye dayanarak
  yorum yapar ve yatırım tavsiyesi vermez. Model hatalı bir şey söyleyebileceği için kural tabanlı uyarılar her zaman ayrıca gösterilir.
- **Geliştirme sürecinde:** Kodun bir kısmı Claude Code (Anthropic) yardımıyla yazılmış ve gözden geçirilmiştir;
  yapay zeka destekli commit'lerde `Co-Authored-By` satırı bulunur.

## Lisans ve Notlar

DevExpress bileşenleri ticari lisanslıdır; deneme sürümünün süresi dolduğunda arayüzde "trial" uyarısı görünür.
