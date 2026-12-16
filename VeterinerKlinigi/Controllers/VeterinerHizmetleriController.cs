using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Data;

[Authorize(Roles = Roller.Admin)]
public class VeterinerHizmetleriController : Controller
{
    private readonly VeterinerDbContext _veritabani;

    public VeterinerHizmetleriController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }


    private async Task SecenekleriHazirla(int? seciliVeterinerId = null, int? seciliHizmetId = null)
    {
        var veterinerSecenekleri = await _veritabani.Veterinerler
            .OrderBy(veterinerKaydi => veterinerKaydi.AdSoyad)
            .ToListAsync();
        ViewData["VeterinerSecenekleri"] = new SelectList(veterinerSecenekleri, "Id", "AdSoyad", seciliVeterinerId);

        var hizmetSecenekleri = await _veritabani.Hizmetler
            .OrderBy(hizmetKaydi => hizmetKaydi.Ad)
            .Select(hizmetKaydi => new
            {
                hizmetKaydi.Id,
                GorunenAd = hizmetKaydi.Ad + " - " + hizmetKaydi.Klinik!.Ad
            })
            .ToListAsync();
        ViewData["HizmetSecenekleri"] = new SelectList(hizmetSecenekleri, "Id", "GorunenAd", seciliHizmetId);
    }

    private async Task KurallariKontrolEt(VeterinerHizmet eslesme)
    {
        var veterinerHekim = await _veritabani.Veterinerler.FindAsync(eslesme.VeterinerId);
        var hizmet = await _veritabani.Hizmetler.FindAsync(eslesme.HizmetId);

        if (veterinerHekim == null)
        {
            ModelState.AddModelError(string.Empty, "Lütfen bir veteriner hekim seçiniz.");
        }
        if (hizmet == null)
        {
            ModelState.AddModelError(string.Empty, "Lütfen bir hizmet seçiniz.");
        }

      
        if (veterinerHekim != null && hizmet != null && veterinerHekim.KlinikId != hizmet.KlinikId)
        {
            ModelState.AddModelError(string.Empty, "Bu hizmet, veteriner hekimin çalıştığı klinikte sunulmuyor.");
        }

        bool eslesmeZatenVar = await _veritabani.VeterinerHizmetleri.AnyAsync(kayitSatiri =>
            kayitSatiri.VeterinerId == eslesme.VeterinerId &&
            kayitSatiri.HizmetId == eslesme.HizmetId &&
            kayitSatiri.Id != eslesme.Id);
        if (eslesmeZatenVar)
        {
            ModelState.AddModelError(string.Empty, "Bu veteriner hekim bu hizmeti zaten veriyor.");
        }
    }

    public async Task<IActionResult> Index()
    {
        var eslesmeler = _veritabani.VeterinerHizmetleri
            .Include(kayitSatiri => kayitSatiri.Veteriner)
            .Include(kayitSatiri => kayitSatiri.Hizmet);
        return View(await eslesmeler.ToListAsync());
    }

    
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var eslesme = await _veritabani.VeterinerHizmetleri
            .Include(kayitSatiri => kayitSatiri.Veteriner)
            .Include(kayitSatiri => kayitSatiri.Hizmet)
            .FirstOrDefaultAsync(kayitSatiri => kayitSatiri.Id == id);
        if (eslesme == null) return NotFound();

        return View(eslesme);
    }

  
    public async Task<IActionResult> Create()
    {
        await SecenekleriHazirla();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,VeterinerId,HizmetId")] VeterinerHizmet eslesme)
    {
        await KurallariKontrolEt(eslesme);

        if (ModelState.IsValid)
        {
            _veritabani.Add(eslesme);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await SecenekleriHazirla(eslesme.VeterinerId, eslesme.HizmetId);
        return View(eslesme);
    }

   
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var eslesme = await _veritabani.VeterinerHizmetleri.FindAsync(id);
        if (eslesme == null) return NotFound();

        await SecenekleriHazirla(eslesme.VeterinerId, eslesme.HizmetId);
        return View(eslesme);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VeterinerId,HizmetId")] VeterinerHizmet eslesme)
    {
        if (id != eslesme.Id) return NotFound();

        await KurallariKontrolEt(eslesme);

        if (ModelState.IsValid)
        {
            try
            {
                _veritabani.Update(eslesme);
                await _veritabani.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EslesmeVarMi(eslesme.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        await SecenekleriHazirla(eslesme.VeterinerId, eslesme.HizmetId);
        return View(eslesme);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var eslesme = await _veritabani.VeterinerHizmetleri
            .Include(kayitSatiri => kayitSatiri.Veteriner)
            .Include(kayitSatiri => kayitSatiri.Hizmet)
            .FirstOrDefaultAsync(kayitSatiri => kayitSatiri.Id == id);
        if (eslesme == null) return NotFound();

        return View(eslesme);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var eslesme = await _veritabani.VeterinerHizmetleri.FindAsync(id);
        if (eslesme != null)
        {
            _veritabani.VeterinerHizmetleri.Remove(eslesme);
        }
        await _veritabani.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool EslesmeVarMi(int eslesmeId)
    {
        return _veritabani.VeterinerHizmetleri.Any(kayitSatiri => kayitSatiri.Id == eslesmeId);
    }
}