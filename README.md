# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| **Öğrenci No** | b241210095 |
| **Ad Soyad** | Burak Akalın |
| **Ders Grubu** | 1.Öğretim B Grubu |
| **GitHub** | https://github.com/BurakAkalin07/WebProgramlamaProje |

Web Programlama dersi 2026-2027 Güz dönemi proje ödevidir.

## 1. Projenin Tanıtımı

Bir veteriner kliniğinin hizmetlerini, hekimlerini, evcil hayvan kayıtlarını, aşı takvimini ve randevularını yöneten web uygulamasıdır. Üç tür kullanıcı vardır:

| Rol | Yapabilecekleri |
|---|---|
| **Admin** | Hizmet, veteriner ve müsaitlik tanımlar. Tüm evcil hayvan, aşı ve randevuları yönetir. Randevuları onaylar, reddeder, siler. Hizmet raporunu görür. |
| **Veteriner** | Kendisine atanan randevuları onaylar veya reddeder, onaylı randevuyu tamamlayıp muayene notu yazar. Aşı kayıtlarını yönetir. |
| **Üye** | Kendi evcil hayvanlarını ekler, aşı geçmişini görür, hizmet/hekim/saat seçerek randevu alır, randevusunu iptal eder, tamamlanan randevunun muayene notunu görür. |

### Öne çıkan iş kuralları

- Randevu **"Bekliyor"** durumunda oluşur. Admin veya ilgili veteriner onaylar ya da reddeder. Onaylı randevu, randevu gününde veteriner tarafından tamamlanır ve muayene notu yazılır.
- Boş saatler, hekimin **müsaitlik aralıklarına** ve **hizmet süresine** göre hesaplanır. Aynı hekimin başka randevusuyla **hizmet süresi dahil çakışma** olamaz. Reddedilen ve iptal edilen randevular saati boşaltır.
- Bir üye, başka bir üyenin evcil hayvanını, aşılarını veya randevusunu göremez. Kontrol sunucu tarafında sorguda yapılır, bu kayıtlar için `404` döner.
- Formlarda hem tarayıcı tarafında (jQuery Validation) hem sunucu tarafında (`ModelState`) doğrulama vardır. İş kuralları ayrıca serviste kontrol edilir.

### Mimari

MVC sayfaları, REST API ve MCP araçları **aynı servis katmanını** kullanır, iş kuralları tek yerde yazılmıştır.

```
Controllers/        MVC sayfaları
Controllers/Api/    REST API uçları (DTO döndürür)
Mcp/                MCP araçları (KlinikAraclari)
Services/           RandevuServisi (çakışma, müsaitlik, sahiplik)
                    KlinikSorguServisi (LINQ sorguları, raporlar)
                    McpAnahtarServisi (MCP erişim anahtarı)
Data/               DbContext, tohum veri
Models/ ViewModels/ Dtos/
```

### Kullanılan teknolojiler

ASP.NET Core MVC (.NET 10), Entity Framework Core 10 (Code First, Migration), SQLite, ASP.NET Core Identity, Bootstrap 5, jQuery, ModelContextProtocol.AspNetCore 1.3.0.

## 2. Kurulum ve Çalıştırma

.NET 10 SDK gerekir.

```bash
git clone https://github.com/BurakAkalin07/WebProgramlamaProje.git
cd WebProgramlamaProje/WebProgramlamaProje
dotnet run
```

Konsolda yazan adresi tarayıcıda açın. İlk çalıştırmada veritabanı (`vetklinik.db`, SQLite) migration'larla **kendiliğinden oluşur** ve örnek veriler eklenir. Depoda parola veya API anahtarı yoktur.

### Örnek hesaplar

| Rol | E-posta | Şifre |

| Admin | b241210095@sakarya.edu.tr | sau |
| Veteriner | ayse.demir@vetklinik.com | vet123 |
| Üye | uye@vetklinik.com | uye123 |

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibi"
    KULLANICI |o--o| VETERINER : "giris hesabi"
    KLINIK ||--o{ HIZMET : "sunar"
    KLINIK ||--o{ VETERINER : "calisir"
    VETERINER }o--o{ HIZMET : "verir"
    VETERINER ||--o{ MUSAITLIK : "calisma araligi"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "asilari"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevulari"
    HIZMET ||--o{ RANDEVU : "icin"
    VETERINER ||--o{ RANDEVU : "hekim"

    KULLANICI {
        string Id PK
        string Email
        string AdSoyad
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
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        int KlinikId FK
        string KullaniciId FK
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
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string SahipId FK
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
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

- `Kullanici`, Identity'nin `IdentityUser` sınıfını genişletir. Roller (`Admin`, `Veteriner`, `Uye`) Identity rol tablosundadır.
- `Veteriner` ile `Hizmet` arasındaki çoktan-çoğa ilişki için EF Core ara tabloyu kendisi oluşturur.
- `Randevu`, oluşturulduğu andaki **süre ve ücreti** kendi içinde saklar, hizmet fiyatı sonradan değişse de geçmiş randevu bozulmaz.
- `Randevu.Durum`: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal.
- Randevusu olan hizmet, veteriner veya evcil hayvan silinemez (`Restrict`).

## 4. Ekran Görüntüleri

### Genel

![Ana sayfa](docs/01-ana-sayfa.png)

![Kayıt](docs/02-kayit.png)

### Admin

![Yönetim paneli](docs/03-yonetim-paneli.png)

![Hizmetler](docs/04-hizmetler.png)

![Veterinerler](docs/05-veterinerler.png)

![Müsaitlik](docs/06-musaitlik.png)

![Rapor](docs/12-rapor.png)

### Üye

![Evcil hayvanlar](docs/07-evcil-hayvanlar.png)

![Aşı kayıtları](docs/08-asi-kayitlari.png)

![Randevu al](docs/09-randevu-al.png)

![Randevularım](docs/10-randevularim.png)

### Veteriner

![Veteriner paneli](docs/11-veteriner-paneli.png)

## 5. REST API

API, entity yerine **DTO** döndürür. Kimlik doğrulama için uygulamaya giriş yapmış oturum çerezi kullanılır. Giriş yapılmamışsa `401`, rolü yetmiyorsa `403` döner.

| Yöntem | Uç nokta | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/veterinerler` | Giriş yapmış | Tüm veterinerler ve verdikleri hizmetler | 200 |
| GET | `/api/veterinerler/uygun?hizmetId=2&tarih=2026-12-21` | Giriş yapmış | Seçilen gün ve hizmet için uygun hekimler ve boş saatler | 200, 400 (geçmiş tarih), 404 (hizmet yok) |
| GET | `/api/evcil-hayvanlar/{id}/asi-takvimi` | Giriş yapmış (üye yalnızca kendi hayvanı) | Aşı geçmişi ve yaklaşan aşılar | 200, 404 |
| GET | `/api/raporlar/hizmetler` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 401, 403 |
| GET | `/api/randevular/{id}` | Giriş yapmış (yalnızca kendi randevusu) | Randevu ayrıntısı | 200, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur ("Bekliyor") | 201, 400 |

Hizmet raporunda randevu sayısına iptal ve reddedilenler dahil değildir, ciro yalnızca **tamamlanan** randevuların ücret toplamıdır.

### Örnek istek ve cevap: randevu oluşturma

İstek:

```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 2,
  "veterinerId": 1,
  "baslangic": "2026-12-21T10:00:00"
}
```

Cevap `201 Created` (`Location: /api/randevular/8`):

```json
{
  "id": 8,
  "evcilHayvan": "Pamuk",
  "hizmet": "Aşı",
  "veteriner": "Dr. Ayşe Demir",
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:15:00",
  "sureDakika": 15,
  "ucret": 250.00,
  "durum": "Bekliyor"
}
```

Aynı saat ikinci kez istenirse `400 Bad Request`:

```json
{ "hata": "Bu saatte veterinerin başka bir randevusu var." }
```

### Örnek istek ve cevap: uygun hekimler (LINQ ile filtreleme)

```http
GET /api/veterinerler/uygun?hizmetId=2&tarih=2026-12-21
```

```json
[
  {
    "veterinerId": 1,
    "adSoyad": "Dr. Ayşe Demir",
    "uzmanlikAlani": "Küçük Hayvan",
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00", "11:30", "14:00", "14:30", "15:00", "15:30", "16:00", "16:30", "17:00", "17:30"]
  }
]
```

![API JSON çıktısı](docs/13-api-json.png)

## 6. MCP Sunucusu

Uygulama, `/mcp` adresinde **Streamable HTTP** üzerinden çalışan bir MCP sunucusu içerir (resmî `ModelContextProtocol.AspNetCore` paketi). Araçlar MVC ve REST API ile aynı servisleri (`RandevuServisi`, `KlinikSorguServisi`) çağırır.

### Araçlar

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetleri_listele` | Okuma | Hizmetleri numara, süre ve ücretle listeler |
| `uygun_saatler(hizmetId, tarih)` | Okuma | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic)` | **Yazma** | "Bekliyor" durumunda randevu oluşturur, çakışma veya uygunsuz saat varsa nedenini açıklar |

### Yetkilendirme

- `/mcp` ucu **anahtarsız çağrıya `401`** döner.
- Giriş yapan kullanıcı sitedeki **"MCP Anahtarı"** sayfasından 30 gün geçerli bir erişim anahtarı üretir. MCP istemcisi bunu `Authorization: Bearer <anahtar>` başlığıyla gönderir. Anahtar, ASP.NET Core Data Protection ile imzalanmış ve süre sınırlıdır, depoda veya veritabanında tutulmaz.
- Araçlar hayvanı ada göre **yalnızca anahtar sahibinin hayvanları arasında** arar. Başkasının hayvanı için "size ait bir evcil hayvan bulunamadı" cevabı döner. Randevu oluştururken sahiplik serviste bir kez daha doğrulanır.

### MCP Inspector ile test

1. Uygulamayı `http` profiliyle çalıştırın, siteye giriş yapıp **MCP Anahtarı** sayfasından anahtar üretin.
2. `npx @modelcontextprotocol/inspector` komutuyla Inspector'ı açın.
3. Sunucu ekleyin: Streamable HTTP, URL `http://localhost:5155/mcp`, başlık `Authorization: Bearer <anahtar>`.
4. **Tools** bölümünde araçları listeleyip çalıştırın.

Araç listesi ve `asi_takvimi` çağrısı:

![MCP Inspector, asi_takvimi](docs/mcp-asi-takvimi.png)

`randevu_olustur` ile çakışma durumunda açıklayıcı cevap:

![MCP Inspector, randevu çakışması](docs/mcp-randevu-cakisma.png)

## 7. Bilinen Sınırlamalar

- Gerçek zamanlı kilit olmadığı için iki kişi aynı saniyede aynı saati alırsa teorik olarak ikisi de geçebilir.
- MCP anahtarları veritabanında tutulmadığı için tek tek iptal edilemez, süresi dolana kadar geçerlidir.
- `SQLitePCLRaw.lib.e_sqlite3` ve `System.Security.Cryptography.Pkcs` paketleri için NuGet güvenlik uyarıları bastırılmıştır (yerel çalışan ödev uygulaması, dışarıdan SQL girdisi alınmıyor).
- Fotoğraf yükleme eklenmedi.