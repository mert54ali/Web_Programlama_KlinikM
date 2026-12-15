# Klinik M - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci 1:** [B231210008] - Mert Ali Özbek
- **Öğrenci 2:** [B241210082] - Mehmet Ali Işık
- **Ders Grubu:** [2_A]
- **GitHub Bağlantısı:** https://github.com/mert54ali/Web_Programlama_KlinikM

## Proje Hakkında

Klinik M, bir veteriner kliniğinin randevu, hizmet, hekim ve hasta kayıt süreçlerini yönetmek için geliştirilmiş web uygulamasıdır. Üyeler evcil hayvanlarını sisteme kaydeder, aşı takvimlerini izler ve hekimlerin boş saatlerine göre çevrimiçi randevu alır.

Klinik yöneticileri klinik bilgilerini, hizmet kataloğunu, veteriner hekim kadrosunu ve gelir raporlarını yönetir. Veteriner hekimler ise kendilerine atanmış randevuları onaylar, muayene notu girer, haftalık çalışma saatlerini düzenler ve hasta aşı kayıtlarını günceller.

### Kullanılan Teknolojiler

- .NET 10
- ASP.NET Core MVC
- Entity Framework Core
- SQLite
- ASP.NET Core Identity
- Bootstrap 5 ve Bootstrap Icons
- jQuery
- Swashbuckle.AspNetCore
- ModelContextProtocol.AspNetCore

### Roller ve Yetkilendirme

Sistemde `Admin`, `Veteriner` ve `Uye` olmak üzere üç rol bulunur. `Admin` tüm klinik ayarlarına, hizmetlere, hekimlere, randevulara, aşı kayıtlarına ve ciro raporlarına erişir. `Veteriner` yalnızca kendi çalışma saatlerini ve kendisine atanmış randevuları yönetir, ayrıca hasta aşı kayıtlarını düzenleyebilir. `Uye` ise sadece kendi eklediği evcil hayvanlara, bu hayvanların aşı kayıtlarına ve kendi randevularına erişebilir. Başka bir kullanıcıya ait kayıt kimliği gönderildiğinde erişim servis katmanında engellenir.

### Ortak Servis Katmanı

Uygulamadaki MVC denetleyicileri, REST API uçları ve MCP araçları veritabanına doğrudan erişmez. Tüm iş kuralları, çakışma denetimleri ve sahiplik kontrolleri `Services/` klasöründeki ortak servis katmanında yazılmıştır. Böylece web arayüzünden, REST API üzerinden veya MCP istemcisinden gelen tüm istekler aynı kurallarla işlenir.

### Hazır Test Hesapları

İlk çalıştırmada veritabanına eklenen test hesapları aşağıdadır.

| Rol | E-posta | Şifre |
| --- | --- | --- |
| Admin | `ogrencinumarasi@sakarya.edu.tr` | `sau` |
| Veteriner | `vet1@klinikm.com` | `sau` |
| Veteriner | `vet2@klinikm.com` | `sau` |
| Üye | `uye@klinikm.com` | `sau` |
| Üye | `uye2@klinikm.com` | `sau` |

## Veritabanı Modeli

Uygulama SQLite üzerinde ASP.NET Core Identity tabloları ile klinik domain tablolarını birlikte kullanır.

```mermaid
erDiagram
    AspNetUsers {
        string Id PK
        string FullName
        string Email
        string McpApiKey UK
    }

    AspNetRoles {
        string Id PK
        string Name
    }

    AspNetUserRoles {
        string UserId PK,FK
        string RoleId PK,FK
    }

    ClinicInfos {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
    }

    Services {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Veterinarians {
        int Id PK
        string UserId FK,UK
        string FullName
        string Title
        string Specialties
        bool IsActive
    }

    VeterinarianServices {
        int VeterinarianId PK,FK
        int ServiceId PK,FK
    }

    VeterinarianAvailabilities {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }

    Pets {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        double WeightKg
        string PhotoPath
    }

    VaccineRecords {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
    }

    Appointments {
        int Id PK
        int PetId FK
        string OwnerId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime AppointmentDateTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNotes
        datetime CreatedAt
    }

    AspNetUsers ||--o{ AspNetUserRoles : "rol atanir"
    AspNetRoles ||--o{ AspNetUserRoles : "tanimlar"
    AspNetUsers ||--o| Veterinarians : "hekim profili"
    AspNetUsers ||--o{ Pets : "sahiptir"
    AspNetUsers ||--o{ Appointments : "olusturur"
    Veterinarians ||--o{ VeterinarianServices : "hizmet verir"
    Services ||--o{ VeterinarianServices : "atanir"
    Veterinarians ||--o{ VeterinarianAvailabilities : "calisma saatleri"
    Veterinarians ||--o{ Appointments : "muayene eder"
    Services ||--o{ Appointments : "kapsar"
    Pets ||--o{ VaccineRecords : "asi gecmisi"
    Pets ||--o{ Appointments : "randevu alir"
```

Tabloların görevleri:

- **AspNetUsers:** Sisteme kayıtlı kullanıcı hesaplarını, ad soyad bilgisini ve her kullanıcıya özel benzersiz `McpApiKey` değerini tutar.
- **AspNetRoles ve AspNetUserRoles:** `Admin`, `Veteriner` ve `Uye` rollerini ve kullanıcı-rol eşleştirmelerini saklar.
- **ClinicInfos:** Kliniğin adı, adresi, telefonu ve açılış-kapanış saatlerini tutar.
- **Services:** Klinikte sunulan veterinerlik hizmetlerini, işlem sürelerini, ücretlerini ve aktiflik durumlarını saklar.
- **Veterinarians:** Veteriner hekimlerin profil bilgilerini tutar ve her hekimi kendi `AspNetUsers` kaydına bire-bir bağlar.
- **VeterinarianServices:** Hangi veteriner hekimin hangi hizmetleri verebildiğini çoka-çok ilişkiyle tutar.
- **VeterinarianAvailabilities:** Veteriner hekimlerin haftanın günlerine göre çalışma başlangıç ve bitiş saatlerini saklar.
- **Pets:** Üyelere ait evcil hayvanların tür, ırk, doğum tarihi, ağırlık ve fotoğraf yolu bilgilerini tutar.
- **VaccineRecords:** Evcil hayvanlara uygulanan aşıları, uygulama tarihlerini ve sonraki hatırlatma tarihlerini saklar.
- **Appointments:** Alınan randevuların tarih-saat, süre, randevu anındaki ücret, durum ve muayene notu bilgilerini tutar.

## Kurulum ve Çalıştırma

Projeyi yerel bilgisayarda çalıştırmak için .NET 10 SDK kurulu olmalıdır.

1. Depoyu bilgisayarınıza klonlayın ve proje klasörüne geçin:
   ```bash
   git clone https://github.com/mert54ali/Web_Programlama_KlinikM.git
   cd Web_Programlama_KlinikM
   ```
2. Uygulamayı başlatın:
   ```bash
   dotnet run
   ```
3. İlk çalıştırmada `DbInitializer` bekleyen EF Core migration kayıtlarını uygular, `klinikm.db` SQLite dosyasını oluşturur ve örnek klinik, hizmet, hekim, üye, evcil hayvan ve aşı kayıtlarını otomatik olarak ekler.
4. Tarayıcıdan `http://localhost:5024` adresine giderek uygulamayı, `http://localhost:5024/swagger` adresinden ise API dokümantasyonunu açabilirsiniz.

## Ekran Görüntüleri

![Ana Sayfa](docs/screenshots/01-anasayfa.png)
Ana sayfada klinik çalışma saatleri, iletişim bilgileri, aktif hizmet kartları ve veteriner hekim kadrosu gösterilir.

![Admin Paneli](docs/screenshots/02-admin-panel.png)
Admin panelinde hizmet, hekim, bekleyen randevu ve toplam ciro özet kartları ile yönetim menüsü yer alır.

![Veteriner Paneli](docs/screenshots/03-veteriner-panel.png)
Veteriner paneli hekimin kendi randevu durumlarını, haftalık müsaitlik sayısını ve son randevularını listeler.

![Evcil Hayvanlarım](docs/screenshots/04-evcil-hayvanlar.png)
Üyeler kendi evcil hayvanlarını kart görünümünde takip eder, yeni hayvan ekler ve aşı takvimine geçiş yapar.

![Randevu Al](docs/screenshots/05-randevu-al.png)
Randevu alma ekranı seçilen hizmet ve tarihe göre `/api/appointments/available` ucundan uygun hekim ve boş saatleri dinamik olarak getirir.

![Swagger API](docs/screenshots/06-swagger-api.png)
Geliştirme ortamında tüm REST API uçları Swagger arayüzü üzerinden incelenebilir ve test edilebilir.

## REST API

`/api` ön ekine sahip isteklerde oturum açılmamışsa login sayfasına yönlendirme yapılmaz, doğrudan `401 Unauthorized` döner. Rol yetkisi yetersizse `403 Forbidden` döner. Tüm uçlar entity sınıfları yerine `DTOs/` altındaki modelleri döndürür.

| Metot | Adres | Yetki | Açıklama | Durum Kodları |
| --- | --- | --- | --- | --- |
| `GET` | `/api/services` | Anonim | Aktif klinik hizmetlerini listeler. | `200` |
| `GET` | `/api/veterinarians` | Anonim | Aktif veteriner hekimleri listeler. İsteğe bağlı `serviceId` ve `specialty` filtreleri alır. | `200`, `404` |
| `GET` | `/api/veterinarians/{id}` | Anonim | Tek bir veteriner hekimin profilini, hizmetlerini ve müsaitlik saatlerini döner. | `200`, `404` |
| `GET` | `/api/appointments/available` | Anonim | `serviceId` ve `date` parametreleriyle uygun hekimleri ve boş saatleri döner. | `200`, `400`, `404` |
| `GET` | `/api/appointments` | Giriş Yapmış | Rol bazlı olarak kullanıcının erişebildiği randevuları listeler. | `200`, `401`, `403` |
| `GET` | `/api/appointments/{id}` | Giriş Yapmış | Belirtilen randevunun detayını döner. | `200`, `401`, `403`, `404` |
| `POST` | `/api/appointments` | `Uye`, `Admin` | Çakışma ve müsaitlik kontrolüyle yeni randevu oluşturur. | `201`, `400`, `401`, `403`, `404`, `409` |
| `GET` | `/api/pets/{petId}/vaccines` | Giriş Yapmış | Seçilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner. | `200`, `401`, `403`, `404` |
| `GET` | `/api/reports/revenue` | `Admin` | İsteğe bağlı `startDate` ve `endDate` filtreleriyle hizmet bazlı randevu ve ciro raporu döner. | `200`, `400`, `401`, `403` |

### Örnek 1: Uygun Randevu Saatlerini Sorgulama

İstek:

```http
GET /api/appointments/available?serviceId=1&date=2026-12-10 HTTP/1.1
Host: localhost:5024
```

Cevap (`200 OK`):

```json
[
  {
    "veterinarianId": 1,
    "veterinarianFullName": "Ayşe Yılmaz",
    "veterinarianTitle": "Uzm. Vet. Hek.",
    "date": "2026-12-10",
    "availableStartTimes": ["09:00:00", "09:30:00", "10:00:00"],
    "formattedStartTimes": ["09:00", "09:30", "10:00"]
  }
]
```

### Örnek 2: Yeni Randevu Oluşturma

İstek:

```http
POST /api/appointments HTTP/1.1
Host: localhost:5024
Content-Type: application/json
```

```json
{
  "petId": 1,
  "veterinarianId": 1,
  "serviceId": 1,
  "appointmentDateTime": "2026-12-10T10:30:00"
}
```

Cevap (`201 Created`):

```json
{
  "id": 1,
  "petId": 1,
  "petName": "Pamuk",
  "petSpecies": "Kedi",
  "ownerId": "...",
  "ownerFullName": "Zeynep Kaya",
  "ownerEmail": "uye@klinikm.com",
  "veterinarianId": 1,
  "veterinarianFullName": "Ayşe Yılmaz",
  "veterinarianTitle": "Uzm. Vet. Hek.",
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "appointmentDateTime": "2026-12-10T10:30:00",
  "endDateTime": "2026-12-10T11:00:00",
  "durationMinutes": 30,
  "price": 600.0,
  "status": 0,
  "statusDisplay": "Bekliyor",
  "examinationNotes": null,
  "createdAt": "2026-12-06T22:10:00"
}
```

Seçilen saat hekimin başka bir aktif randevusuyla çakışıyorsa sunucu `409 Conflict` durum kodu ve çakışan saat aralığını içeren JSON hata mesajı döner.

## MCP Sunucusu

Proje, `ModelContextProtocol.AspNetCore` paketi ile `/mcp` adresinde HTTP tabanlı bir MCP sunucusu barındırır. Bu uç `McpPolicy` ile korunur ve her istekte `X-Mcp-Api-Key` başlığı veya `Authorization: Bearer <KISISEL_MCP_ANAHTARI>` başlığı aranır. Başlık eksik ya da geçersizse doğrudan `401 Unauthorized` döner.

Kullanıcılar kendi benzersiz anahtarlarını web uygulamasında `/Profile` sayfasından görebilir ve yenileyebilir. Kimliği doğrulanan kullanıcı, `asi_takvimi` ve `randevu_olustur` araçlarında yalnızca kendi sahip olduğu evcil hayvan kayıtlarına erişebilir.

### Sunulan MCP Araçları

| Araç Adı | Parametreler | Açıklama |
| --- | --- | --- |
| `hizmetleri_listele` | Yok | Klinikte sunulan aktif hizmetleri ID, ad, açıklama, süre ve ücret bilgileriyle döner. |
| `uygun_saatler` | `hizmetId`, `tarih` | Seçilen hizmet ve `YYYY-MM-DD` tarihindeki uygun hekimleri ve boş saatleri listeler. |
| `asi_takvimi` | `hayvanAdi` | Doğrulanan kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşı kayıtlarını getirir. |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | Doğrulanan kullanıcının kendi hayvanı için `Bekliyor` durumunda yeni randevu oluşturur. |

### MCP Inspector ile Bağlanma

1. `dotnet run` komutuyla uygulamayı çalıştırın ve web arayüzünde `/Profile` sayfasından kişisel MCP anahtarınızı kopyalayın.
2. Yeni bir terminalde `npx @modelcontextprotocol/inspector` komutuyla MCP Inspector arayüzünü açın.
3. Transport türü olarak Streamable HTTP seçin, sunucu adresine `http://localhost:5024/mcp` yazın ve özel başlık olarak `X-Mcp-Api-Key: <KISISEL_MCP_ANAHTARI>` ekleyin.
4. Connect butonuna basıp Tools sekmesinden dört aracı listeleyebilir ve çağırabilirsiniz.

![MCP Inspector](docs/screenshots/07-mcp-inspector.png)
MCP Inspector üzerinden `X-Mcp-Api-Key` başlığı ile `/mcp` sunucusuna bağlanılarak araçların listelenmesi ve çağrılması test edilmiştir.
