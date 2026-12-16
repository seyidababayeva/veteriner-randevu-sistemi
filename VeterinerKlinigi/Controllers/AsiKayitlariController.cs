using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class AsiKayitlariController : Controller
{
    private readonly VeterinerDbContext _veritabani;

    public AsiKayitlariController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    private string GirisYapanKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

   
    private bool TumKayitlaraErisebilirMi => User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        IQueryable<EvcilHayvan> sorgu = _veritabani.EvcilHayvanlar
            .Include(hayvanKaydi => hayvanKaydi.Sahip);

        if (!TumKayitlaraErisebilirMi)
        {
            string kullaniciId = GirisYapanKullaniciId;
            sorgu = sorgu.Where(hayvanKaydi => hayvanKaydi.SahipId == kullaniciId);
        }

        return sorgu;
    }

    private IQueryable<AsiKaydi> ErisilebilirAsiKayitlari()
    {
        IQueryable<AsiKaydi> sorgu = _veritabani.AsiKayitlari
            .Include(asiSatiri => asiSatiri.EvcilHayvan)
                .ThenInclude(hayvanKaydi => hayvanKaydi!.Sahip);

        if (!TumKayitlaraErisebilirMi)
        {
            string kullaniciId = GirisYapanKullaniciId;
            sorgu = sorgu.Where(asiSatiri => asiSatiri.EvcilHayvan!.SahipId == kullaniciId);
        }

        return sorgu;
    }

    
    private async Task HayvanSecenekleriniHazirla(int? seciliHayvanId = null)
    {
        var hayvanlar = await ErisilebilirHayvanlar()
            .OrderBy(hayvanKaydi => hayvanKaydi.Ad)
            .ToListAsync();

        var secenekler = hayvanlar
            .Select(hayvanKaydi => new
            {
                hayvanKaydi.Id,
                GorunenAd = TumKayitlaraErisebilirMi
                    ? $"{hayvanKaydi.Ad} ({hayvanKaydi.Tur}) - {hayvanKaydi.Sahip?.AdSoyad}"
                    : $"{hayvanKaydi.Ad} ({hayvanKaydi.Tur})"
            })
            .ToList();

        ViewData["HayvanSecenekleri"] = new SelectList(secenekler, "Id", "GorunenAd", seciliHayvanId);
        ViewData["HayvanVarMi"] = secenekler.Any();
    }


    private async Task KurallariKontrolEt(AsiKaydi asiKaydi)
    {
        
        bool hayvanaErisebilir = await ErisilebilirHayvanlar()
            .AnyAsync(hayvanKaydi => hayvanKaydi.Id == asiKaydi.EvcilHayvanId);
        if (!hayvanaErisebilir)
        {
            ModelState.AddModelError(nameof(AsiKaydi.EvcilHayvanId), "Lütfen listeden bir evcil hayvan seçiniz.");
        }

        if (asiKaydi.YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(AsiKaydi.YapilmaTarihi), "Yapılma tarihi gelecekte olamaz.");
        }

        if (asiKaydi.SonrakiDozTarihi != null && asiKaydi.SonrakiDozTarihi <= asiKaydi.YapilmaTarihi)
        {
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi),
                "Sonraki doz tarihi, yapılma tarihinden sonra olmalıdır.");
        }
    }

    public async Task<IActionResult> Index()
    {
        var kayitlar = await ErisilebilirAsiKayitlari()
            .OrderByDescending(asiSatiri => asiSatiri.YapilmaTarihi)
            .ToListAsync();
        return View(kayitlar);
    }

  
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var asiKaydi = await ErisilebilirAsiKayitlari()
            .FirstOrDefaultAsync(asiSatiri => asiSatiri.Id == id);
        if (asiKaydi == null) return NotFound();

        return View(asiKaydi);
    }


    public async Task<IActionResult> Create()
    {
        await HayvanSecenekleriniHazirla();
        return View(new AsiKaydi { YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi asiKaydi)
    {
        await KurallariKontrolEt(asiKaydi);

        if (ModelState.IsValid)
        {
            _veritabani.Add(asiKaydi);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await HayvanSecenekleriniHazirla(asiKaydi.EvcilHayvanId);
        return View(asiKaydi);
    }

    
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var asiKaydi = await ErisilebilirAsiKayitlari()
            .FirstOrDefaultAsync(asiSatiri => asiSatiri.Id == id);
        if (asiKaydi == null) return NotFound();

        await HayvanSecenekleriniHazirla(asiKaydi.EvcilHayvanId);
        return View(asiKaydi);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi asiKaydi)
    {
        if (id != asiKaydi.Id) return NotFound();

        await KurallariKontrolEt(asiKaydi);

        if (ModelState.IsValid)
        {
            
            var mevcutKayit = await ErisilebilirAsiKayitlari()
                .FirstOrDefaultAsync(asiSatiri => asiSatiri.Id == id);
            if (mevcutKayit == null) return NotFound();

            mevcutKayit.EvcilHayvanId = asiKaydi.EvcilHayvanId;
            mevcutKayit.AsiAdi = asiKaydi.AsiAdi;
            mevcutKayit.YapilmaTarihi = asiKaydi.YapilmaTarihi;
            mevcutKayit.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;

            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await HayvanSecenekleriniHazirla(asiKaydi.EvcilHayvanId);
        return View(asiKaydi);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var asiKaydi = await ErisilebilirAsiKayitlari()
            .FirstOrDefaultAsync(asiSatiri => asiSatiri.Id == id);
        if (asiKaydi == null) return NotFound();

        return View(asiKaydi);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asiKaydi = await ErisilebilirAsiKayitlari()
            .FirstOrDefaultAsync(asiSatiri => asiSatiri.Id == id);

        if (asiKaydi != null)
        {
            _veritabani.AsiKayitlari.Remove(asiKaydi);
            await _veritabani.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}