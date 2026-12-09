# 🐾 Pati Dostu — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje başlığı** | Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci numarası** | b241200379 |
| **Adı soyadı** | Şebnem Şahin |
| **Ders grubu** | _DERS GRUBUNU YAZ_ |
| **GitHub bağlantısı** | https://github.com/SEBNEM3/VetKlinik |

Sakarya Üniversitesi · Web Programlama Dersi · 2026-2027 Güz Dönemi Proje Ödevi

---

## 1. Projenin Tanıtımı

**Pati Dostu**, ASP.NET Core MVC (.NET 10) ile geliştirilmiş bir veteriner kliniği yönetim sistemidir.

- **Hayvan sahipleri** üye olur, evcil hayvanlarını (fotoğrafıyla) kaydeder, aşı takvimini izler ve uygun hekim/saat seçerek online randevu alır.
- **Veteriner hekimler** kendilerine gelen randevuları onaylar/reddeder, muayene notu girer, çalışma saatlerini yönetir.
- **Admin** kliniğin çalışma saatlerini, hizmetleri (süre/ücret), uzmanlık alanlarını ve hekimleri yönetir; tüm randevuları görür ve ciro raporu alır.
- Uygulama bir **REST API** ve bir **MCP (Model Context Protocol) sunucusu** sunar. Böylece bir yapay zekâ asistanına *"Pamuk'un bir sonraki aşısı ne zaman?"* diye sorulduğunda asistan cevabı doğrudan bu uygulamadan alır, hatta randevu oluşturabilir.

### Öne çıkan özellikler
- Randevu alırken **hekimin müsaitlik saatleri, klinik çalışma saatleri, hizmet süresi ve mevcut randevular** birlikte kontrol edilir. Uygun değilse kullanıcıya **nedeni** açıkça söylenir (ör. *"Ayşe Yılmaz 10:00-10:30 arasında başka bir randevudadır. Kısırlaştırma 90 dk sürdüğü için 09:45-11:15 aralığı bununla çakışıyor."*).
- Randevu **"Bekliyor"** durumunda oluşur → Admin veya ilgili hekim **onaylar/reddeder** → hekim muayene notu girince **"Tamamlandı"** olur.
- Randevu oluşturulurken hizmetin o anki **süresi ve ücreti randevuya kopyalanır**; fiyat sonradan değişse bile geçmiş kayıtlar bozulmaz.
- **İş kuralları tek yerde** (`Services/`): MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır.
- **Yetkilendirme tek yerde** (`ErisimService`): Kullanıcı adres çubuğunda id değiştirse bile başkasının hayvanını/randevusunu göremez (404 alır).

## 2. Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Web çatısı | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı | SQLite + Entity Framework Core 10 (Code First, Migration), LINQ |
| Kimlik / Yetki | ASP.NET Core Identity, rol bazlı yetkilendirme, Bearer anahtar şeması |
| API | ASP.NET Core Web API (`[ApiController]`), DTO, HTTP durum kodları |
| Yapay zekâ | `ModelContextProtocol.AspNetCore` (resmî MCP C# SDK), Streamable HTTP |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation (unobtrusive) |

## 3. Kurulum ve Çalıştırma

```bash
git clone https://github.com/SEBNEM3/VetKlinik.git
cd VetKlinik
dotnet tool install --global dotnet-ef      # bir kez
dotnet ef database update                   # migration'ları uygular (uygulama açılırken de otomatik uygulanır)
dotnet run
```
Tarayıcıda `http://localhost:5080` açılır. İlk açılışta roller, admin hesabı ve örnek veriler otomatik eklenir.

### Demo hesaplar (tüm şifreler: `sau`)
| Rol | E-posta |
|---|---|
| Admin | `b241200379@sakarya.edu.tr` |
| Veteriner | `ayse@vetklinik.com`, `mehmet@vetklinik.com`, `zeynep@vetklinik.com` |
| Üye | `uye@vetklinik.com` (Pamuk, Karabaş), `uye2@vetklinik.com` (Boncuk) |

> Bağlantı dizesinde parola yoktur (SQLite dosyası). Parola/anahtar gerektiren ayarlar `appsettings.Development.json` veya *User Secrets* içinde tutulur ve `.gitignore` ile depoya alınmaz.

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AppUser ||--o{ EvcilHayvan : "sahibidir"
    AppUser |o--o| Veteriner : "giriş hesabı"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmeti"
    Veteriner ||--o{ MusaitlikSaati : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"

    AppUser {
        string Id PK
        string Email
        string AdSoyad
        string McpTokenHash
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Unvan
        string Email
        string KullaniciId FK
    }
    MusaitlikSaati {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika
        decimal Ucret
        string Durum
        string MuayeneNotu
    }
```

**Açıklamalar**
- `Veteriner ↔ Hizmet` ve `Veteriner ↔ UzmanlikAlani` **çoka-çok** ilişkilerdir; EF Core ara tabloları (`VeterinerHizmetleri`, `VeterinerUzmanliklari`) otomatik oluşturur.
- `Randevu` → `EvcilHayvan / Veteriner / Hizmet` ilişkileri **Restrict**: randevusu olan hekim/hizmet silinemez (geçmiş korunur).
- `EvcilHayvan → AsiKaydi` ve `Veteriner → MusaitlikSaati` **Cascade**: üst kayıt silinince alt kayıtlar da silinir.
- `Randevu.Durum`: `Bekliyor → Onaylandi / Reddedildi → Tamamlandi` veya `IptalEdildi` (veritabanında metin olarak saklanır).
- `Klinik` tek kayıttır (tek klinik üzerinde çalışılmaktadır).
- Identity tabloları (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` …) `IdentityDbContext` üzerinden gelir.

## 5. Roller ve Yetkilendirme

| Yetki | Admin | Veteriner | Üye |
|---|:-:|:-:|:-:|
| Klinik, hizmet, uzmanlık, hekim CRUD | ✔ | | |
| Müsaitlik saatleri | tüm hekimler | sadece kendisi | |
| Evcil hayvan CRUD | ✔ (tümü) | görüntüleme (kendi hastaları) | ✔ (kendi hayvanları) |
| Aşı kaydı CRUD | ✔ | kendi hastaları | kendi hayvanları |
| Randevu alma | | | ✔ |
| Randevu onay/red, muayene notu | ✔ | kendi randevuları | |
| Randevu iptal | ✔ | | kendi randevuları |
| Rapor (ciro) | ✔ | | |

`ErisimService` her sorguyu kullanıcıya göre süzer (ör. üye için `Where(h => h.SahipId == kullaniciId)`). Bu yüzden `/EvcilHayvanlar/Details/3` adresine başka bir üye girerse kayıt sorguya hiç girmez ve **404** döner.

## 6. Ekran Görüntüleri

> `docs/ekran/` klasörüne görüntüleri ekleyin.

| | |
|---|---|
| Ana sayfa ![](docs/ekran/anasayfa.png) | Randevu alma (uygun saatler) ![](docs/ekran/randevu-al.png) |
| Çakışma uyarısı ![](docs/ekran/cakisma.png) | Hekim onay ekranı ![](docs/ekran/onay.png) |
| Evcil hayvan + aşı geçmişi ![](docs/ekran/hayvan-detay.png) | Admin paneli ![](docs/ekran/admin.png) |
| Rapor (REST API) ![](docs/ekran/rapor.png) | Profil / MCP anahtarı ![](docs/ekran/mcp-anahtar.png) |

## 7. REST API

Tüm uçlar DTO döndürür (entity değil) ve uygun HTTP durum kodlarını kullanır. Giriş gerektiren uçlar tarayıcı çerezini **veya** `Authorization: Bearer <anahtar>` başlığını kabul eder (anahtar Profil sayfasından üretilir).

| Metot | Uç | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=Cerrahi&hizmetId=1` | herkes | Tüm hekimler, LINQ ile uzmanlık/hizmet filtresi | 200 |
| GET | `/api/veterinerler/{id}` | herkes | Tek hekim | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15` | herkes | O tarihte, seçilen hizmet için uygun hekimler ve boş saatler | 200, 400, 404 |
| GET | `/api/evcilhayvanlar/{id}/asi-takvimi` | giriş | Aşı geçmişi, yaklaşan ve geciken dozlar | 200, 401, 404 |
| GET | `/api/randevular?durum=Bekliyor` | giriş | Kullanıcının randevuları | 200, 400, 401 |
| GET | `/api/randevular/{id}` | giriş | Tek randevu | 200, 401, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur ("Bekliyor") | 201, 400, 401, 403 |
| GET | `/api/raporlar/hizmet?baslangic=2026-12-01&bitis=2026-12-31` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 400, 401, 403 |

### Örnek istek / cevap

**İstek**
```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15 HTTP/1.1
Host: localhost:5080
```
**Cevap — 200 OK**
```json
[
  {
    "veterinerId": 1,
    "veterinerAdi": "Uzm. Vet. Hek. Ayşe Yılmaz",
    "saatler": ["09:00", "09:15", "09:30", "10:30", "10:45", "..."]
  },
  {
    "veterinerId": 3,
    "veterinerAdi": "Vet. Hek. Zeynep Demir",
    "saatler": ["10:00", "10:15", "..."]
  }
]
```

**İstek (çakışan randevu)**
```http
POST /api/randevular HTTP/1.1
Authorization: Bearer vk_xxxxxxxxxxxxxxxx
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 3, "veterinerId": 2, "baslangic": "2026-12-16T16:00:00" }
```
**Cevap — 400 Bad Request**
```json
{ "mesaj": "Op. Vet. Hek. Mehmet Kaya Çarşamba günü sadece şu saatlerde müsaittir: 09:00-17:00. Seçilen 16:00-17:30 aralığı (90 dk) bu saatlere sığmıyor." }
```

**Başarılı oluşturma — 201 Created** (`Location: /api/randevular/5`)
```json
{ "id": 5, "evcilHayvan": "Pamuk", "veteriner": "Op. Vet. Hek. Mehmet Kaya", "hizmet": "Kısırlaştırma",
  "baslangic": "2026-12-16T10:00:00", "bitis": "2026-12-16T11:30:00", "sureDakika": 90, "ucret": 3500, "durum": "Bekliyor" }
```

## 8. Yapay Zekâ Entegrasyonu — MCP Sunucusu

Uç: **`/mcp`** (Streamable HTTP). Sadece geçerli bir kişisel anahtarla erişilebilir (`Authorization: Bearer <anahtar>`); anahtar yoksa **401** döner. Araçlar `ClaimsPrincipal` üzerinden kullanıcıyı tanır ve **yalnızca o kullanıcının verisini** döndürür. Araçlar, MVC ve REST API ile **aynı servis katmanını** (`IRandevuService`, `IAsiService`, `IErisimService`) kullanır.

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetleri_listele()` | okuma | Aktif hizmetler (id, ad, süre, ücret) |
| `evcil_hayvanlarim()` | okuma | Kullanıcının hayvanları |
| `uygun_saatler(hizmetId, tarih)` | okuma | O gün boş olan hekim ve saatler |
| `asi_takvimi(hayvanAdi)` | okuma | Geçmiş, yaklaşan ve geciken aşılar |
| `randevularim()` | okuma | Kullanıcının randevuları |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarih, saat, not?)` | **yazma** | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

### Bağlanma
1. Uygulamada üye olarak giriş yapın → **Profil** → **Anahtar Oluştur**.
2. **MCP Inspector:** `npx @modelcontextprotocol/inspector` → Transport: *Streamable HTTP*, URL: `http://localhost:5080/mcp`, Header: `Authorization: Bearer <anahtar>`.
3. **Claude Desktop** (`claude_desktop_config.json`):
```json
{
  "mcpServers": {
    "vetklinik": {
      "command": "npx",
      "args": ["-y", "mcp-remote", "http://localhost:5080/mcp",
               "--header", "Authorization: Bearer <anahtar>"]
    }
  }
}
```

### MCP istemcisinden çağrı ekran görüntüleri
| | |
|---|---|
| Araç listesi ![](docs/ekran/mcp-araclar.png) | `asi_takvimi("Pamuk")` ![](docs/ekran/mcp-asi.png) |
| `uygun_saatler` ![](docs/ekran/mcp-uygun.png) | `randevu_olustur` (çakışma + başarı) ![](docs/ekran/mcp-randevu.png) |

## 9. Proje Yapısı

```
VetKlinik/
├── Auth/            McpTokenAuthHandler (Bearer anahtar kimlik doğrulaması)
├── Controllers/     MVC controller'ları (Account, Admin, Hizmetler, Veterinerler, Musaitlik,
│   └── Api/         EvcilHayvanlar, AsiKayitlari, Randevular, Profil) + REST API controller'ları
├── Data/            AppDbContext (Code First), SeedData (rol, admin, örnek veri)
├── Dtos/            API'nin döndürdüğü DTO sınıfları
├── Mcp/             VetKlinikAraclari (MCP araçları)
├── Migrations/      EF Core migration dosyaları
├── Models/          Entity sınıfları + doğrulama kuralları
├── Services/        İş kuralları: RandevuService, AsiService, RaporService, ErisimService
├── ViewModels/      Form/sayfa modelleri
├── Views/           Razor görünümleri (Bootstrap 5)
└── wwwroot/         css, js (randevu.js: API'den uygun saatleri çeker), lib, uploads
```

## 10. Doğrulama (Validation)
- **Sunucu tarafı:** DataAnnotations (`[Required]`, `[Range]`, `[EmailAddress]`, `[Compare]` …) + `IValidatableObject` (ör. doğum tarihi gelecekte olamaz, sonraki doz tarihi yapıldığı tarihten sonra olmalı, bitiş saati başlangıçtan sonra olmalı) + servis katmanındaki iş kuralları (müsaitlik/çakışma).
- **İstemci tarafı:** jQuery Validation Unobtrusive; ayrıca randevu formunda saat seçilmeden gönderim engellenir.
