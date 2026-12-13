# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (VetKlinik)

| | |
|---|---|
| **Öğrenci No** | b241210087 |
| **Ad Soyad** | Şevval Melike Kaya |
| **Ders Grubu** | 1B |
| **GitHub** | https://github.com/sevvalmelikekaya/VetKlinik |

**Ders:** Web Programlama, 2026-2027 Güz Dönemi Proje Ödevi

---

## İçindekiler
1. [Proje Hakkında](#1-proje-hakkında)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve Çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Deneme Hesapları ve Roller](#4-deneme-hesapları-ve-roller)
5. [Veritabanı Modeli (ER Diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Mimari: Ortak Servis Katmanı](#6-mimari-ortak-servis-katmanı)
7. [Randevu Kuralları ve Çakışma Kontrolü](#7-randevu-kuralları-ve-çakışma-kontrolü)
8. [Ekran Görüntüleri](#8-ekran-görüntüleri)
9. [REST API](#9-rest-api)
10. [MCP Sunucusu (Yapay Zekâ Entegrasyonu)](#10-mcp-sunucusu-yapay-zekâ-entegrasyonu)
11. [Güvenlik ve Yetkilendirme](#11-güvenlik-ve-yetkilendirme)
12. [Proje Yapısı](#12-proje-yapısı)

---

## 1. Proje Hakkında

VetKlinik; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve çalışma saatlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yöneten bir **ASP.NET Core MVC** web uygulamasıdır.

**Öne çıkan özellikler:**
- **Üç rol:** Admin, Veteriner ve Üye (hayvan sahibi), her rol için ayrı ekranlar
- **Admin paneli:** klinik, hizmet (süre/ücret), veteriner (uzmanlık, verdiği hizmetler, haftalık çalışma saatleri, giriş hesabı) ve randevu yönetimi
- **Üye ekranları:** birden fazla evcil hayvan (fotoğraf yükleme dahil), aşı kayıtları (yapıldığı tarih, sonraki doz), randevu alma ve iptal
- **Akıllı randevu:** hizmet ve tarih seçilince boş saatler anında listelenir; hekimin müsaitliği, kliniğin çalışma saatleri ve **hizmet süresi dahil** çakışma kontrol edilir, uygun değilse **neden** uygun olmadığı söylenir
- **Onay mekanizması:** randevu "Bekliyor" durumunda oluşur; Admin ya da ilgili veteriner onaylar veya reddeder. Tamamlanan randevuya hekim **muayene notu** girer
- **REST API:** DTO döndüren, LINQ ile filtreleyen, doğru HTTP durum kodlarını kullanan uç noktalar ve bu API'yi kullanan bir **Raporlar** sayfası
- **MCP sunucusu:** yapay zekâ asistanlarının (Claude, VS Code, MCP Inspector) çağırabileceği 5 araç; anahtarla korunur ve sadece ilgili kullanıcının verisini döndürür

---

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Çatı | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı | SQLite, Entity Framework Core (Code First, Migration), LINQ |
| Kimlik / Yetki | ASP.NET Core Identity (roller, cookie ve MCP anahtarı ile kimlik doğrulama) |
| Yapay zekâ | ModelContextProtocol.AspNetCore (resmî MCP C# SDK) |
| Ön yüz | Bootstrap 5 (özel tema), Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery (doğrulama) |

---

## 3. Kurulum ve Çalıştırma

```bash
git clone https://github.com/sevvalmelikekaya/VetKlinik.git
cd VetKlinik
dotnet run
```

Tarayıcıda `http://localhost:5019` adresini açın.

- Veritabanı (`app.db`) depoda hazır gelir. Sıfırdan oluşturmak için: `dotnet ef database update`
- Uygulama ilk açılışta rolleri, admin hesabını ve örnek verileri (klinik, 5 hizmet, 2 veteriner, deneme üyesi ve kedisi **Pamuk**) otomatik ekler (`Data/SeedData.cs`).
- Bağlantı dizesinde parola yoktur (SQLite dosyası). Depoda gizli anahtar bulunmaz.

---

## 4. Deneme Hesapları ve Roller

| Rol | E-posta | Şifre | Neler yapabilir? |
|---|---|---|---|
| **Admin** | b241210087@sakarya.edu.tr | sau | Admin paneli: klinik, hizmet, veteriner ve randevu yönetimi (CRUD), raporlar |
| **Veteriner** | mislina@vetklinik.com | 123 | Kendi randevularını görür, onaylar/reddeder, tamamlar, muayene notu girer |
| **Veteriner** | ahmetdı
@vetklinik.com | 123 | (aynı) |
| **Üye** | uye@vetklinik.com | 123 | Evcil hayvan ve aşı kayıtları, randevu alma/iptal, MCP anahtarı |

Yeni kayıt olan her kullanıcıya otomatik olarak **Üye** rolü verilir.

---

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI ||--o| VETERINER : "giriş hesabı"
    KLINIK ||--o{ HIZMET : "sunar"
    KLINIK ||--o{ VETERINER : "çalıştırır"
    VETERINER }o--o{ UZMANLIK : "uzmanlık alanı"
    VETERINER }o--o{ HIZMET : "verebildiği hizmet"
    VETERINER ||--o{ MUSAITLIK : "çalışma saatleri"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevuları"
    VETERINER ||--o{ RANDEVU : "yürütür"
    HIZMET ||--o{ RANDEVU : "içerir"

    KULLANICI {
        string Id PK
        string Email
        string PasswordHash
    }
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string AdSoyad
        string Telefon
    }
    UZMANLIK {
        int Id PK
        string Ad
    }
    MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis
    }
    EVCIL_HAYVAN {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotografYolu
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

**Tasarım notları:**
- **Çoka-çok ilişkiler:** Veteriner ↔ Uzmanlık ve Veteriner ↔ Hizmet. Ara tabloları EF Core otomatik oluşturur.
- **Randevu, süre ve ücreti kopyalar:** Hizmetin fiyatı sonradan değişse bile geçmiş randevunun ücreti ve ciro raporu değişmez.
- **Silme kuralı (`DeleteBehavior.Restrict`):** Randevusu olan hizmet, veteriner veya hayvan silinemez; geçmiş kayıtlar korunur.
- **Randevu durumu (enum):** Bekliyor → Onaylandı → Tamamlandı, ya da Reddedildi / İptal Edildi.
- Kullanıcılar, roller ve MCP anahtarlarının özeti (hash) ASP.NET Core Identity tablolarında tutulur.

---

## 6. Mimari: Ortak Servis Katmanı

İş kuralları **tek yerde**, `Services/` klasöründe yazılmıştır. MVC sayfaları, REST API ve MCP araçları kendi kontrolünü yapmaz, hep aynı servisleri çağırır:

```
Tarayıcı (MVC sayfaları)   →  Controllers/          ┐
REST istemcisi (JSON)      →  Controllers/Api/      ├──→  Services/  ──→  EF Core  ──→  SQLite
Yapay zekâ (MCP)           →  Mcp/VetKlinikAraclari ┘   RandevuService
                                                         HayvanService
```

| Servis | Görevi |
|---|---|
| `RandevuService` | Uygunluk kontrolü, uygun saatleri listeleme, randevu oluşturma, onay/ret/tamamlama, üye iptali, muayene notu |
| `HayvanService` | Kullanıcının hayvanları, adıyla hayvan bulma, aşı takvimi (geçmiş + yaklaşan) |

Örnek: Randevu sayfasındaki boş saatler, `/api/veterinerler/uygun` uç noktası ve MCP'deki `uygun_saatler` aracı **aynı metodu** (`RandevuService.UygunSaatleriGetirAsync`) kullanır.

---

## 7. Randevu Kuralları ve Çakışma Kontrolü

Bir randevu talebi `RandevuService.UygunlukKontrolAsync` metodunda sırayla şu kontrollerden geçer. Biri başarısız olursa kullanıcıya **nedeni** gösterilir:

1. Hekim seçilen hizmeti veriyor mu?
2. Tarih geçmişte mi?
3. Randevu (başlangıç + **hizmet süresi**) kliniğin çalışma saatlerine sığıyor mu?
4. Hekim o gün o saatler arasında çalışıyor mu?
5. Hekimin başka bir randevusuyla çakışıyor mu?
6. Aynı hayvanın o saatte başka randevusu var mı?

**Çakışma formülü:** İki zaman aralığı çakışır, eğer yeni randevu mevcut randevu bitmeden başlıyorsa **ve** mevcut randevu, yeni randevu bitmeden başlıyorsa:

```csharp
yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis
```

```
Mevcut:   |■■■■■■■■■|            10:00 - 10:45
İstek A:        |■■■■■■|         10:30 - 11:00  → çakışıyor
İstek B:              |■■■■■■|   10:45 - 11:15  → uygun (tam bittiği an başlıyor)
```

Sadece "Bekliyor" ve "Onaylandı" durumundaki randevular saati doldurur; reddedilen veya iptal edilen randevuların saati tekrar boşa çıkar.

---

## 8. Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | **Kayıt ve doğrulama** ![Kayıt](docs/ekran-goruntuleri/02-kayit.png) |
| **Admin paneli** ![Admin paneli](docs/ekran-goruntuleri/03-admin-paneli.png) | **Veteriner yönetimi** ![Veteriner yönetimi](docs/ekran-goruntuleri/04-veteriner-yonetimi.png) |
| **Hayvanlarım** ![Hayvanlarım](docs/ekran-goruntuleri/05-hayvanlarim.png) | **Aşı kayıtları** ![Aşı kayıtları](docs/ekran-goruntuleri/06-hayvan-detay-asilar.png) |
| **Randevu alma (boş saatler)** ![Randevu alma](docs/ekran-goruntuleri/07-randevu-al.png) | **Çakışma uyarısı** ![Çakışma uyarısı](docs/ekran-goruntuleri/08-cakisma-uyarisi.png) |
| **Veteriner paneli** ![Veteriner paneli](docs/ekran-goruntuleri/09-veteriner-paneli.png) | **Raporlar (REST API ile)** ![Raporlar](docs/ekran-goruntuleri/10-raporlar-api.png) |

---

## 9. REST API

Tüm uç noktalar **DTO** döndürür (veritabanı sınıfları doğrudan dışarı verilmez) ve uygun HTTP durum kodlarını kullanır.

| Metot | Adres | Açıklama | Yetki | Durum kodları |
|---|---|---|---|---|
| GET | `/api/veterinerler` | Tüm hekimler. `?uzmanlik=Cerrahi` ve `?hizmetId=2` ile LINQ filtresi | Herkes | 200 |
| GET | `/api/veterinerler/{id}` | Tek hekim | Herkes | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=2&tarih=2026-12-15` | Belirli tarihte seçilen hizmet için uygun hekim ve saatler | Herkes | 200, 400, 404 |
| GET | `/api/hayvanlar/{id}/asilar` | Hayvanın aşı geçmişi ve yaklaşan aşıları | Üye (sadece kendi hayvanı) | 200, 401, 403, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=...&bitis=...` | Hizmet türüne göre randevu sayısı ve ciro | Admin | 200, 400, 401, 403 |
| GET | `/api/randevular/{id}` | Tek randevu | Admin, randevunun sahibi veya hekimi | 200, 401, 404 |
| POST | `/api/randevular` | "Bekliyor" durumunda randevu oluşturur | Üye | 201, 400, 401, 403 |

**Örnek istek / cevap: uygun hekimler**

```http
GET /api/veterinerler/uygun?hizmetId=2&tarih=2026-12-15
```
```json
[
  { "veterinerId": 1, "veterinerAdi": "Dr. Ayşe Yılmaz", "baslangic": "2026-12-15T09:00:00", "bitis": "2026-12-15T09:15:00" },
  { "veterinerId": 1, "veterinerAdi": "Dr. Ayşe Yılmaz", "baslangic": "2026-12-15T09:15:00", "bitis": "2026-12-15T09:30:00" }
]
```

**Örnek istek / cevap: randevu oluşturma**

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 2, "veterinerId": 1, "baslangic": "2026-12-16T11:00" }
```
```http
HTTP/1.1 201 Created
Location: /api/randevular/4
```
```json
{
  "id": 4, "evcilHayvan": "Pamuk", "veteriner": "Dr. Ayşe Yılmaz", "hizmet": "Aşı",
  "baslangic": "2026-12-16T11:00:00", "bitis": "2026-12-16T11:15:00",
  "ucret": 350.0, "durum": "Bekliyor", "muayeneNotu": null
}
```

Uygun değilse `400 Bad Request` ve neden döner:
```json
{ "hata": "Pamuk için bu saatte zaten bir randevu var." }
```

**Hata örnekleri:** Olmayan hekim için `404 { "hata": "Veteriner bulunamadı." }`, geçmiş tarih için `400`, giriş yapmadan rapor isteyince `401`.

![API cevabı](docs/ekran-goruntuleri/11-api-json.png)

---

## 10. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

Uygulama, `/mcp` adresinde **Streamable HTTP** üzerinden çalışan bir MCP sunucusu içerir. Böylece hayvan sahibi bir yapay zekâ asistanına *"Pamuk'un bir sonraki aşısı ne zaman?"* diye sorduğunda asistan cevabı doğrudan bu uygulamadan alır.

### Araçlar

| Araç | Parametreler | Ne yapar? | Kullandığı servis |
|---|---|---|---|
| `hizmetleri_listele` | - | Hizmetleri Id, süre ve ücretleriyle listeler | - |
| `hayvanlarim` | - | Kullanıcının evcil hayvanlarını listeler | `HayvanService` |
| `uygun_saatler` | `hizmetId`, `tarih` | O gün boş olan hekim ve saatleri listeler | `RandevuService` |
| `asi_takvimi` | `hayvanAdi` | Geçmiş ve yaklaşan aşıları döner | `HayvanService` |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat` | **Veri yazar:** "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini açıklar | `RandevuService` |

### Yetkilendirme
- Üye, sitede **MCP Anahtarım** sayfasından kişisel anahtar oluşturur (`vk_...`). Anahtarın kendisi saklanmaz, sadece **SHA-256 özeti** tutulur. İstenildiği an yenilenebilir veya iptal edilebilir.
- İstemci her istekte `Authorization: Bearer <anahtar>` başlığını gönderir. Özel kimlik doğrulama işleyicisi (`Mcp/McpAnahtarHandler.cs`) anahtarı doğrular.
- `/mcp` ucu `RequireAuthorization` ile korunur. Anahtar yoksa ya da geçersizse **401** döner.
- Araçlar isteği yapan kullanıcının kimliğiyle çalışır ve **sadece onun** hayvanlarını ve randevularını görür.

### Bağlanma (MCP Inspector)
```bash
npx @modelcontextprotocol/inspector
```
- **Transport:** Streamable HTTP
- **URL:** `http://localhost:5019/mcp`
- **Custom Header:** `Authorization: Bearer vk_...`

### MCP istemcisinden çağrılma

| | |
|---|---|
| **asi_takvimi("Pamuk")** ![asi_takvimi](docs/ekran-goruntuleri/12-mcp-asi-takvimi.png) | **randevu_olustur ve çakışma** ![randevu_olustur](docs/ekran-goruntuleri/13-mcp-randevu-olustur.png) |
| **Anahtarsız bağlantı reddedilir (401)** ![yetkisiz](docs/ekran-goruntuleri/14-mcp-yetkisiz.png) | **Yük testi: 10 saniyede ~5 000 istek, %0 hata** ![yük testi](docs/ekran-goruntuleri/15-mcp-yuk-testi.png) |

---

## 11. Güvenlik ve Yetkilendirme

- **Rol bazlı yetkilendirme:** `[Authorize(Roles = "Admin")]` gibi niteliklerle her sayfa ve API ucu korunur. Yetkisiz erişimde "Erişim Engellendi" sayfası (API'de 401/403) gösterilir.
- **Kayıt düzeyinde yetki:** Üyenin her sorgusu `SahipId` ile filtrelenir. Adres çubuğunda id değiştirilse bile başka üyenin hayvanı veya randevusu **bulunamaz** (404). Veteriner yalnızca kendi randevularını görür ve değiştirir.
- **Doğrulama:** Model niteliklerine (`[Required]`, `[Range]`, `[StringLength]`, `[Compare]`) ek olarak sunucuda özel kontroller yapılır. İstemci tarafında jQuery Validation çalışır.
- **CSRF koruması:** Tüm formlarda `[ValidateAntiForgeryToken]` kullanılır.
- **Açık yönlendirme koruması:** Girişten sonra sadece site içi adreslere yönlendirilir (`Url.IsLocalUrl`).
- **Dosya yükleme:** Sadece JPG/PNG/WEBP ve en fazla 2 MB kabul edilir. Dosya adı sunucuda rastgele üretilir. Fotoğraflar `wwwroot` dışında saklanır ve sadece sahibine gösterilir.
- Hazır gelen İngilizce Identity sayfaları kapatılmıştır. Kayıt, giriş ve çıkış Türkçe `HesapController` ile yapılır ve kayıt olan herkes **Üye** rolü alır.

---

## 12. Proje Yapısı

```
VetKlinik/
├── Areas/Admin/            Admin paneli (Klinik, Hizmet, Veteriner, Randevu, Rapor)
├── Controllers/            Ana site (Home, Hesap, EvcilHayvan, AsiKaydi, Randevu, VeterinerPanel, McpAnahtar)
│   └── Api/                REST API (Veterinerler, Hayvanlar, Randevular, Raporlar)
├── Data/                   ApplicationDbContext, SeedData, Migrations
├── Dtos/                   API'nin döndürdüğü veri nesneleri
├── Mcp/                    MCP araçları ve anahtar doğrulama
├── Models/                 Veritabanı varlıkları
├── Services/               İş kuralları (RandevuService, HayvanService)
├── ViewModels/             Form modelleri
├── Views/                  Sayfalar (Razor)
├── wwwroot/css/site.css    Bootstrap 5 özel teması
└── Program.cs              Uygulama ayarları
```
