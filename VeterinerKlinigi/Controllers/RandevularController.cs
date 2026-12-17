using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Servisler;
using VeterinerKlinigi.ViewModels;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class RandevularController : Controller
{
    private readonly VeterinerDbContext _veritabani;
    private readonly RandevuServisi _randevuServisi;

    public RandevularController(VeterinerDbContext veritabani, RandevuServisi randevuServisi)
    {
        _veritabani = veritabani;
        _randevuServisi = randevuServisi;
    }

    // Giriş yapan kullanıcının Id'si 
    private string GirisYapanKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

 
    private IQueryable<Randevu> ErisilebilirRandevular()
    {
        IQueryable<Randevu> sorgu = _veritabani.Randevular
            .Include(randevuKaydi => randevuKaydi.Hizmet)
            .Include(randevuKaydi => randevuKaydi.Veteriner)
            .Include(randevuKaydi => randevuKaydi.EvcilHayvan)
                .ThenInclude(hayvanKaydi => hayvanKaydi!.Sahip);

        if (AdminMi) return sorgu;

        string kullaniciId = GirisYapanKullaniciId;

        if (VeterinerMi)
        {
            return sorgu.Where(randevuKaydi => randevuKaydi.Veteriner!.KullaniciId == kullaniciId);
        }

        return sorgu.Where(randevuKaydi => randevuKaydi.EvcilHayvan!.SahipId == kullaniciId);
    }

    
    private async Task FormuHazirla(RandevuOlusturViewModel model)
    {
        var hizmetler = await _veritabani.Hizmetler
            .Include(hizmetKaydi => hizmetKaydi.Klinik)
            .OrderBy(hizmetKaydi => hizmetKaydi.Klinik!.Ad)
            .ThenBy(hizmetKaydi => hizmetKaydi.Ad)
            .ToListAsync();

        model.HizmetSecenekleri = hizmetler
            .Select(hizmetKaydi => new SelectListItem
            {
                Value = hizmetKaydi.Id.ToString(),
                Text = $"{hizmetKaydi.Ad} - {hizmetKaydi.Klinik?.Ad} ({hizmetKaydi.SureDakika} dk, {hizmetKaydi.Ucret:0.##} ₺)",
                Selected = hizmetKaydi.Id == model.HizmetId
            })
            .ToList();

       
        IQueryable<EvcilHayvan> hayvanSorgusu = _veritabani.EvcilHayvanlar
            .Include(hayvanKaydi => hayvanKaydi.Sahip);

        if (!AdminMi)
        {
            string kullaniciId = GirisYapanKullaniciId;
            hayvanSorgusu = hayvanSorgusu.Where(hayvanKaydi => hayvanKaydi.SahipId == kullaniciId);
        }

        var hayvanlar = await hayvanSorgusu
            .OrderBy(hayvanKaydi => hayvanKaydi.Ad)
            .ToListAsync();

        model.HayvanSecenekleri = hayvanlar
            .Select(hayvanKaydi => new SelectListItem
            {
                Value = hayvanKaydi.Id.ToString(),
                Text = AdminMi
                    ? $"{hayvanKaydi.Ad} ({hayvanKaydi.Tur}) - {hayvanKaydi.Sahip?.AdSoyad}"
                    : $"{hayvanKaydi.Ad} ({hayvanKaydi.Tur})",
                Selected = hayvanKaydi.Id == model.EvcilHayvanId
            })
            .ToList();

        if (model.HizmetId != null && model.Tarih != null)
        {
            if (model.Tarih.Value < DateOnly.FromDateTime(DateTime.Today))
            {
                ViewData["AramaHatasi"] = "Geçmiş bir tarih seçilemez.";
            }
            else
            {
                model.SecilenHizmet = hizmetler.FirstOrDefault(hizmetKaydi => hizmetKaydi.Id == model.HizmetId);
                if (model.SecilenHizmet != null)
                {
                    model.UygunHekimler = await _randevuServisi.UygunSaatleriGetirAsync(
                        model.HizmetId.Value, model.Tarih.Value);
                    model.AramaYapildi = true;
                }
            }
        }
    }

   
    private static bool SecimiCoz(string? secim, out int veterinerId, out TimeOnly saat)
    {
        veterinerId = 0;
        saat = default;

        if (string.IsNullOrWhiteSpace(secim)) return false;

        var parcalar = secim.Split('|');
        return parcalar.Length == 2
            && int.TryParse(parcalar[0], out veterinerId)
            && TimeOnly.TryParseExact(parcalar[1], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out saat);
    }

    
    public async Task<IActionResult> Index()
    {
    
        var randevular = await ErisilebilirRandevular()
            .OrderBy(randevuKaydi => randevuKaydi.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
            .ThenByDescending(randevuKaydi => randevuKaydi.BaslangicZamani)
            .ToListAsync();

        return View(randevular);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);
        if (randevu == null) return NotFound();

        return View(randevu);
    }

  
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Create(int? hizmetId, DateOnly? tarih, int? evcilHayvanId)
    {
        var model = new RandevuOlusturViewModel
        {
            HizmetId = hizmetId,
            Tarih = tarih,
            EvcilHayvanId = evcilHayvanId
        };

        await FormuHazirla(model);
        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Create(int hizmetId, DateOnly tarih, int evcilHayvanId, string? secim)
    {
        string tarihMetni = tarih.ToString("yyyy-MM-dd");

        if (!SecimiCoz(secim, out int veterinerId, out TimeOnly saat))
        {
            TempData["Hata"] = "Lütfen bir saat seçiniz.";
            return RedirectToAction(nameof(Create), new { hizmetId, tarih = tarihMetni, evcilHayvanId });
        }

        var istek = new RandevuIstegi
        {
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            EvcilHayvanId = evcilHayvanId,
            BaslangicZamani = tarih.ToDateTime(saat)
        };

       
        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, GirisYapanKullaniciId, AdminMi);

        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Create), new { hizmetId, tarih = tarihMetni, evcilHayvanId });
        }

        TempData["Basari"] = "Randevunuz oluşturuldu ve onay bekliyor.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Onayla(int id)
    {
        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular onaylanabilir.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurumu.Onaylandi;
        randevu.RedNedeni = null;
        await _veritabani.SaveChangesAsync();

        TempData["Basari"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Index));
    }

 
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Reddet(int? id)
    {
        if (id == null) return NotFound();

        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular reddedilebilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(randevu);
    }

  
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Reddet(int id, string? redNedeni)
    {
        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular reddedilebilir.";
            return RedirectToAction(nameof(Index));
        }

        redNedeni = redNedeni?.Trim();
        if (string.IsNullOrEmpty(redNedeni))
        {
            ViewData["Hata"] = "Lütfen red nedenini yazınız.";
            return View(randevu);
        }
        if (redNedeni.Length > 500)
        {
            ViewData["Hata"] = "Red nedeni en fazla 500 karakter olabilir.";
            ViewData["RedNedeni"] = redNedeni;
            return View(randevu);
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = redNedeni;
        await _veritabani.SaveChangesAsync();

        TempData["Basari"] = "Randevu reddedildi.";
        return RedirectToAction(nameof(Index));
    }

   
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> NotGir(int? id)
    {
        if (id == null) return NotFound();

        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu sadece onaylanmış randevulara girilebilir.";
            return RedirectToAction(nameof(Index));
        }

        ViewData["MuayeneNotu"] = randevu.MuayeneNotu;
        return View(randevu);
    }

  
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> NotGir(int id, string? muayeneNotu)
    {
        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu sadece onaylanmış randevulara girilebilir.";
            return RedirectToAction(nameof(Index));
        }

        muayeneNotu = muayeneNotu?.Trim();
        if (string.IsNullOrEmpty(muayeneNotu))
        {
            ViewData["Hata"] = "Lütfen muayene notunu yazınız.";
            return View(randevu);
        }
        if (muayeneNotu.Length > 2000)
        {
            ViewData["Hata"] = "Muayene notu en fazla 2000 karakter olabilir.";
            ViewData["MuayeneNotu"] = muayeneNotu;
            return View(randevu);
        }

        randevu.MuayeneNotu = muayeneNotu;
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _veritabani.SaveChangesAsync();

        TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Index));
    }
}