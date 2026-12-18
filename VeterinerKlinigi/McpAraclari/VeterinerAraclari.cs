using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Servisler;

namespace VeterinerKlinigi.McpAraclari;

public class HizmetOzetiDto{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string KlinikAdi { get; set; } = "";
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
}

[McpServerToolType]
public class VeterinerAraclari{
    private readonly VeterinerDbContext _veritabani;
    private readonly RandevuServisi _randevuServisi;
    private readonly HayvanServisi _hayvanServisi;
     private readonly IHttpContextAccessor _baglamErisimi;

    public VeterinerAraclari(
        VeterinerDbContext veritabani,
        RandevuServisi randevuServisi,
        HayvanServisi hayvanServisi,
        IHttpContextAccessor baglamErisimi)
    {
         _veritabani = veritabani;
         _randevuServisi = randevuServisi;
        _hayvanServisi = hayvanServisi;
        _baglamErisimi = baglamErisimi;
    }

    private KullaniciBilgisi KullaniciyiBul(ClaimsPrincipal? sdkKullanicisi)
    {
        var bilgi = KullaniciBilgisi.Olustur(sdkKullanicisi);
        if (!bilgi.Taniniyor)
        {
            bilgi = KullaniciBilgisi.Olustur(_baglamErisimi.HttpContext?.User);
        }
        if (!bilgi.Taniniyor)
        {
            throw new McpException("Kullanıcı doğrulanamadı. Geçerli bir MCP anahtarı kullanın.");
        }
        return bilgi;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan hizmetleri listeler (herkese açık bilgi). Diğer araçlar için gereken hizmet numaralarını buradan alınır.")]
    public async Task<List<HizmetOzetiDto>> HizmetleriListele(ClaimsPrincipal? kullanici){
        KullaniciyiBul(kullanici);

        return await _veritabani.Hizmetler
            .OrderBy(hizmetKaydi => hizmetKaydi.Klinik!.Ad)
            .ThenBy(hizmetKaydi => hizmetKaydi.Ad)
            .Select(hizmetKaydi => new HizmetOzetiDto{
                Id = hizmetKaydi.Id,
                Ad = hizmetKaydi.Ad,
                KlinikAdi = hizmetKaydi.Klinik!.Ad,
                SureDakika = hizmetKaydi.SureDakika,
                Ucret = hizmetKaydi.Ucret
            })
            .ToListAsync();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih için veteriner hekimlerin boş randevu saatlerini döndürür.")]
    public async Task<List<UygunHekimDto>> UygunSaatler(
        ClaimsPrincipal? kullanici,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        KullaniciyiBul(kullanici);

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly secilenTarih))
        {
            throw new McpException("Tarih yyyy-MM-dd biçiminde olmalı. Örnek: 2026-12-21");
        }

        if (secilenTarih < DateOnly.FromDateTime(DateTime.Today))
        {
            throw new McpException("Geçmiş bir tarih seçilemez.");
        }

        bool hizmetVarMi = await _veritabani.Hizmetler.AnyAsync(hizmetKaydi => hizmetKaydi.Id == hizmetId);
        if (!hizmetVarMi)
        {
            throw new McpException("Hizmet bulunamadı. Önce hizmetleri_listele aracını kullanın.");
        }

        var hekimler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, secilenTarih);

        return hekimler
            .Select(hekim => new UygunHekimDto
            {
                VeterinerId = hekim.VeterinerId,
                VeterinerAdSoyad = hekim.VeterinerAdSoyad,
                KlinikAdi = hekim.KlinikAdi,
                UygunSaatler = hekim.UygunSaatler.Select(saat => saat.ToString("HH:mm")).ToList()
            })
            .ToList();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Evcil hayvanın adıyla geçmiş aşılarını ve yaklaşan aşılarını döndürür. Örnek soru: 'Pamuk'un bir sonraki aşısı ne zaman?'. Sadece anahtar sahibinin erişebildiği hayvanlar aranır.")]
    public async Task<List<AsiTakvimiDto>> AsiTakvimi(
        ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        var girisYapan = KullaniciyiBul(kullanici);

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            throw new McpException("Evcil hayvanın adını yazın.");
        }

        var hayvanlar = await _hayvanServisi.HayvanlariAdlaBulAsync(hayvanAdi, girisYapan);
        if (hayvanlar.Count == 0)
        {
            throw new McpException($"'{hayvanAdi.Trim()}' adında, erişebildiğiniz bir evcil hayvan bulunamadı.");
        }

        var sonuclar = new List<AsiTakvimiDto>();
        foreach (var hayvan in hayvanlar)
        {
            sonuclar.Add(await _hayvanServisi.AsiTakvimiOlusturAsync(hayvan));
        }
        return sonuclar;
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Anahtar sahibinin görebildiği randevuları listeler (üye: kendi hayvanları, veteriner: kendisine gelenler, admin: hepsi).")]
    public async Task<List<RandevuDto>> Randevularim(ClaimsPrincipal? kullanici)
    {
        var girisYapan = KullaniciyiBul(kullanici);

        var randevular = await _randevuServisi.ErisilebilirRandevular(girisYapan)
            .OrderByDescending(randevuKaydi => randevuKaydi.BaslangicZamani)
            .ToListAsync();

        return randevular.Select(RandevuServisi.DtoyaCevir).ToList();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Evcil hayvan için randevu oluşturur (yazma aracı). Randevu 'Bekliyor' durumunda açılır. Çakışma ve çalışma saati kuralları uygulanır; hata olursa nedeni söylenir.")]
    public async Task<RandevuDto> RandevuOlustur(
        ClaimsPrincipal? kullanici,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Veteriner hekim numarası (uygun_saatler sonucundan alınır)")] int veterinerId,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Başlangıç zamanı, yyyy-MM-ddTHH:mm biçiminde. Örnek: 2026-12-21T10:00")] string baslangicZamani)
    {
        var girisYapan = KullaniciyiBul(kullanici);

        if (girisYapan.VeterinerMi && !girisYapan.AdminMi){
            throw new McpException("Veteriner hesabıyla randevu oluşturulamaz. Üye veya admin anahtarı kullanın.");
        }

        string[] gecerliBicimler = { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd HH:mm" };
        if (!DateTime.TryParseExact(baslangicZamani, gecerliBicimler, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime baslangic))
        {
          
            throw new McpException("Başlangıç zamanı yyyy-MM-ddTHH:mm biçiminde olmalı. Örnek: 2026-12-21T10:00");
        }

           var hayvanlar = await _hayvanServisi.HayvanlariAdlaBulAsync(hayvanAdi ?? "", girisYapan);
        
        if (hayvanlar.Count == 0){
           
            throw new McpException($"'{hayvanAdi}' adında, erişebildiğiniz bir evcil hayvan bulunamadı.");
        }
        if (hayvanlar.Count > 1)
        {
            throw new McpException($"'{hayvanAdi}' adında birden fazla hayvan var. Hangisi olduğunu netleştirin.");
        }




        var istek = new RandevuIstegi
        {
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            EvcilHayvanId = hayvanlar[0].Id,
            BaslangicZamani = baslangic
        };

  
         var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, girisYapan.Id, girisYapan.AdminMi);

        if (!sonuc.Basarili)
        {
            throw new McpException(sonuc.HataMesaji ?? "Randevu oluşturulamadı.");
        }

        var yeniRandevu = await _randevuServisi.ErisilebilirRandevular(girisYapan)
            .FirstAsync(randevuKaydi => randevuKaydi.Id == sonuc.Randevu!.Id);

        return RandevuServisi.DtoyaCevir(yeniRandevu);
    }
}