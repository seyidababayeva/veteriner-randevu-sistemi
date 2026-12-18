# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210573
- **Ad Soyad:** Seyida Babayeva
- **Ders Grubu:** 1.B
- **GitHub:** https://github.com/seyidababayeva/veteriner-randevu-sistemi

## Projenin Tanıtımı

Veteriner kliniklerinde hasta sahiplerinin evcil hayvanları için randevu alabildiği, veteriner hekimlerin randevuları onaylayıp muayene notu girebildiği, yöneticinin de tüm kayıtları yönettiği bir web uygulamasıdır. Kullanılan teknolojiler: ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First), PostgreSQL, ASP.NET Core Identity, Bootstrap 5, REST API ve MCP sunucusu.

Sistemde 3 rol vardır:

| Rol | Yapabilecekleri |
|---|---|
| Admin | Klinik, hizmet, veteriner hekim, çalışma saati ve tüm kayıtları yönetir. Yönetim panelini görür. |
| Veteriner | Kendisine gelen randevuları onaylar ya da reddeder, muayene notu yazar. |
| Üye | Kendi evcil hayvanlarını ve aşı kayıtlarını görür, randevu alır. Başka üyenin verisine erişemez. |

Kayıt Ol sayfası yalnızca Üye hesabı açar. Veteriner hesapları yönetici tarafından, veteriner hekim eklenirken oluşturulur.

Randevu kuralları:
- Randevu saatleri 15 dakikalık aralıklarla, veteriner hekimin çalışma saatlerine göre listelenir.
- Aynı hekime aynı saatte ikinci bir randevu alınamaz.
- Geçmiş bir tarihe randevu alınamaz.
- Randevu "Bekliyor" olarak açılır, hekim "Onaylandı" ya da "Reddedildi" yapar, muayene sonrası "Tamamlandı" olur.

## Veritabanı Modeli (ER Diyagramı)

![ER diyagramı](docs/ekran-goruntuleri/er-diyagrami.png)

- Bir **klinik**in birden fazla **hizmeti** ve **veteriner hekimi** olabilir.
- Veteriner hekimler ile hizmetler arasında çoktan çoğa ilişki vardır, bu ilişki **VeterinerHizmetleri** tablosuyla kurulur.
- **CalismaSaatleri** tablosu her hekimin hangi gün hangi saatler arasında çalıştığını tutar.
- Bir **kullanıcı**nın birden fazla **evcil hayvanı** olabilir, bir evcil hayvanın birden fazla **aşı kaydı** olabilir.
- **Randevu** tablosu evcil hayvan, veteriner hekim ve hizmeti birbirine bağlar. Ücret, durum (Bekliyor, Onaylandı, Reddedildi, Tamamlandı), ret nedeni ve muayene notunu da tutar.
- Kullanıcı, rol ve giriş işlemleri ASP.NET Core Identity tablolarıyla yönetilir (diyagrama eklenmemiştir).

## Ekran Görüntüleri

Ana sayfa:

![Ana sayfa](docs/ekran-goruntuleri/ana-sayfa.png)

Yönetim paneli:

![Yönetim paneli](docs/ekran-goruntuleri/yonetim-paneli.png)

Randevu alma:

![Randevu alma](docs/ekran-goruntuleri/randevu-alma.png)

Randevular:

![Randevular](docs/ekran-goruntuleri/randevular.png)

Aşı kayıtları:

![Aşı kayıtları](docs/ekran-goruntuleri/asi-kayitlari.png)

## REST API

Cevaplar entity yerine DTO ile döner. Kullanılan HTTP durum kodları: 200 (başarılı), 201 (oluşturuldu), 400 (hatalı istek), 401 (giriş yok), 403 (yetki yok), 404 (bulunamadı). Giriş gerektiren uçlarda yetki, siteye giriş yapılmış oturumla (çerez) sağlanır.

| Metot | Adres | Açıklama | Yetki |
|---|---|---|---|
| GET | `/api/veterinerler?klinikId=&ad=` | Veteriner hekimleri listeler, isteğe bağlı filtreler (LINQ) | Herkes |
| GET | `/api/veterinerler/{id}` | Tek veteriner hekim | Herkes |
| GET | `/api/randevular/uygun-hekimler?hizmetId=&tarih=` | Belirli tarihte, seçilen hizmet için uygun hekimler ve boş saatler | Herkes |
| GET | `/api/randevular` | Kullanıcının görebildiği randevular | Giriş yapmış kullanıcı |
| GET | `/api/randevular/{id}` | Tek randevu | Giriş yapmış kullanıcı |
| POST | `/api/randevular` | "Bekliyor" durumunda randevu oluşturur (201) | Admin, Üye |
| GET | `/api/evcil-hayvanlar/{id}/asilar` | Evcil hayvanın aşı geçmişi ve yaklaşan aşıları | Giriş yapmış kullanıcı |
| GET | `/api/istatistikler/hizmete-gore` | Hizmet türüne göre randevu sayısı ve gelir | Admin |

### Örnek: veteriner hekimleri listele

İstek:
```
GET /api/veterinerler
```
Cevap (200):
```json
[
  {
    "id": 7,
    "adSoyad": "Elif Kaya",
    "klinikId": 7,
    "klinikAdi": "Pati Veteriner Kliniği"
  },
  {
    "id": 8,
    "adSoyad": "Mehmet Demir",
    "klinikId": 7,
    "klinikAdi": "Pati Veteriner Kliniği"
  }
]
```

### Örnek: belirli tarihte uygun hekimler

İstek:
```
GET /api/randevular/uygun-hekimler?hizmetId=6D&tarih=2026-12-21
```
Cevap (200), hekimin o gün boş olan saatleri (dolu saatler listede yoktur):
```json
[
  {
    "veterinerId": 7,
    "veterinerAdSoyad": "Elif Kaya",
    "klinikAdi": "Pati Veteriner Kliniği",
    "uygunSaatler": ["10:00", "10:15", "10:30", "10:45", "11:00", "11:15", "..."]
  }
]
```

### Örnek: evcil hayvanın aşı geçmişi ve yaklaşan aşıları

İstek:
```
GET /api/evcil-hayvanlar/4/asilar
```
Cevap (200):
```json
{
  "evcilHayvanId": 4,
  "evcilHayvanAdi": "Duman",
  "gecmisAsilar": [
    {
      "id": 2,
      "asiAdi": "Kuduz",
      "yapilmaTarihi": "2026-07-29",
      "sonrakiDozTarihi": "2027-12-24"
    }
  ],
  "yaklasanAsilar": [
    {
      "id": 2,
      "asiAdi": "Kuduz",
      "yapilmaTarihi": "2026-07-29",
      "sonrakiDozTarihi": "2027-12-24"
    }
  ]
}
```

### Örnek: hizmete göre randevu sayısı ve gelir

İstek:
```
GET /api/istatistikler/hizmete-gore
```
Cevap (200). Reddedilen randevular sayılmaz, gelir sadece tamamlanan randevulardan hesaplanır:
```json
[
  { "hizmetAdi": "Aşı Uygulaması", "randevuSayisi": 2, "gelir": 300 },
  { "hizmetAdi": "Genel Muayene", "randevuSayisi": 1, "gelir": 0 }
]
```

## MCP Sunucusu

Uygulama, `/mcp` adresinde MCP sunucusu sunar. Araçlar REST API ile aynı servis katmanını (`RandevuServisi`, `HayvanServisi`) kullanır, iş kuralları tekrar yazılmamıştır.

**Yetkilendirme:** Her istekte `Authorization: Bearer <kişisel anahtar>` başlığı gerekir. Anahtar her kullanıcıya özeldir, giriş yaptıktan sonra sitedeki "MCP Anahtarı" sayfasından alınır. Araçlar yalnızca anahtar sahibinin verisini döndürür: üye kendi hayvanlarını ve randevularını, veteriner kendisine gelen randevuları görür. Anahtarsız ya da yanlış anahtarlı istekler reddedilir.

| Araç | Parametreler | Açıklama | Tür |
|---|---|---|---|
| `hizmetleri_listele` | yok | Kliniklerde sunulan hizmetleri listeler | Okuma |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | Seçilen hizmet ve tarih için hekimlerin boş saatleri | Okuma |
| `asi_takvimi` | `hayvanAdi` | Evcil hayvanın geçmiş ve yaklaşan aşıları | Okuma |
| `randevularim` | yok | Anahtar sahibinin görebildiği randevular | Okuma |
| `randevu_olustur` | `hizmetId`, `veterinerId`, `hayvanAdi`, `baslangicZamani` (yyyy-MM-ddTHH:mm) | "Bekliyor" durumunda randevu oluşturur. Çakışma ve çalışma saati kuralları uygulanır | Yazma |

### MCP istemcisinden araç çağırma (MCP Inspector)

Araç listesi:

![MCP araç listesi](docs/ekran-goruntuleri/mcp-arac-listesi.png)

`asi_takvimi` aracı ile evcil hayvan "Duman" için aşı takvimi:

![asi_takvimi](docs/ekran-goruntuleri/mcp-asi-takvimi.png)

`randevu_olustur` yazma aracı ile randevu oluşturma:

![randevu_olustur](docs/ekran-goruntuleri/mcp-randevu-olustur.png)