using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

[Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
public class EvcilHayvanlarController : Controller
{
    private readonly VeterinerDbContext _veritabani;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public EvcilHayvanlarController(VeterinerDbContext veritabani, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _veritabani = veritabani;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private string GirisYapanKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool AdminMi => User.IsInRole(Roller.Admin);

    
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        IQueryable<EvcilHayvan> sorgu = _veritabani.EvcilHayvanlar
            .Include(hayvanKaydi => hayvanKaydi.Sahip);

        if (!AdminMi)
        {
            string kullaniciId = GirisYapanKullaniciId;
            sorgu = sorgu.Where(hayvanKaydi => hayvanKaydi.SahipId == kullaniciId);
        }

        return sorgu;
    }

   
    private async Task SahipSecenekleriniHazirla(string? seciliSahipId = null)
    {
        var uyeler = await _kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye);
        var secenekler = uyeler
            .OrderBy(uye => uye.AdSoyad)
            .Select(uye => new { uye.Id, GorunenAd = uye.AdSoyad + " (" + uye.Email + ")" })
            .ToList();

        ViewData["SahipSecenekleri"] = new SelectList(secenekler, "Id", "GorunenAd", seciliSahipId);
    }

    private void DogumTarihiniKontrolEt(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        }
    }

   
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await ErisilebilirHayvanlar()
            .OrderBy(hayvanKaydi => hayvanKaydi.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }


    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilirHayvanlar()
            .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

 
    public async Task<IActionResult> Create()
    {
        if (AdminMi) await SahipSecenekleriniHazirla();
        return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today) });
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan hayvan)
    {
        if (!AdminMi)
        {
            
            hayvan.SahipId = GirisYapanKullaniciId;
          
            ModelState.Remove(nameof(EvcilHayvan.SahipId));
        }
        else if (!string.IsNullOrEmpty(hayvan.SahipId) &&
                 !await _veritabani.Users.AnyAsync(kullanici => kullanici.Id == hayvan.SahipId))
        {
            ModelState.AddModelError(nameof(EvcilHayvan.SahipId), "Seçilen sahip bulunamadı.");
        }

        DogumTarihiniKontrolEt(hayvan);

        if (ModelState.IsValid)
        {
            _veritabani.Add(hayvan);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        if (AdminMi) await SahipSecenekleriniHazirla(hayvan.SahipId);
        return View(hayvan);
    }

   
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilirHayvanlar()
            .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
    {
        if (id != hayvan.Id) return NotFound();

        ModelState.Remove(nameof(EvcilHayvan.SahipId));  
        DogumTarihiniKontrolEt(hayvan);

        if (ModelState.IsValid)
        {
            
            var mevcutHayvan = await ErisilebilirHayvanlar()
                .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == id);
            if (mevcutHayvan == null) return NotFound();

            mevcutHayvan.Ad = hayvan.Ad;
            mevcutHayvan.Tur = hayvan.Tur;
            mevcutHayvan.Irk = hayvan.Irk;
            mevcutHayvan.DogumTarihi = hayvan.DogumTarihi;
            mevcutHayvan.Kilo = hayvan.Kilo;

            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        return View(hayvan);
    }

  
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilirHayvanlar()
            .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }


    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await ErisilebilirHayvanlar()
            .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == id);
        if (hayvan == null) return RedirectToAction(nameof(Index));

        try
        {
            _veritabani.EvcilHayvanlar.Remove(hayvan);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            
            _veritabani.Entry(hayvan).State = EntityState.Unchanged;
            ViewData["Hata"] = "Bu evcil hayvanın randevuları olduğu için silinemez.";
            return View("Delete", hayvan);
        }
    }
}