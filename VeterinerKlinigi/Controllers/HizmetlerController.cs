using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Data;

[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly VeterinerDbContext _veritabani;

    public HizmetlerController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    private void KlinikSecenekleriniHazirla(int? seciliKlinikId = null)
    {
        ViewData["KlinikSecenekleri"] = new SelectList(_veritabani.Klinikler, "Id", "Ad", seciliKlinikId);
    }

    //  Hizmetler (liste sayfası)
    public async Task<IActionResult> Index()
    {
        var hizmetler = _veritabani.Hizmetler.Include(hizmetKaydi => hizmetKaydi.Klinik);
        return View(await hizmetler.ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var hizmet = await _veritabani.Hizmetler
            .Include(hizmetKaydi => hizmetKaydi.Klinik)
            .FirstOrDefaultAsync(hizmetKaydi => hizmetKaydi.Id == id);
        if (hizmet == null) return NotFound();

        return View(hizmet);
    }
    public IActionResult Create()
    {
        KlinikSecenekleriniHazirla();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Ad,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (ModelState.IsValid)
        {
            _veritabani.Add(hizmet);
            await _veritabani.SaveChangesAsync(); 
            return RedirectToAction(nameof(Index));
        }
        KlinikSecenekleriniHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        // FindAsync: primary key (Id) ile hızlıca kayıt bulur.
        var hizmet = await _veritabani.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        KlinikSecenekleriniHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _veritabani.Update(hizmet);
                await _veritabani.SaveChangesAsync(); 
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!HizmetVarMi(hizmet.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        KlinikSecenekleriniHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

   
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _veritabani.Hizmetler
            .Include(hizmetKaydi => hizmetKaydi.Klinik)
            .FirstOrDefaultAsync(hizmetKaydi => hizmetKaydi.Id == id);
        if (hizmet == null) return NotFound();

        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _veritabani.Hizmetler.FindAsync(id);
        if (hizmet != null)
        {
            _veritabani.Hizmetler.Remove(hizmet);
        }
        await _veritabani.SaveChangesAsync(); 
        return RedirectToAction(nameof(Index));
    }

    private bool HizmetVarMi(int hizmetId)
    {
        return _veritabani.Hizmetler.Any(hizmetKaydi => hizmetKaydi.Id == hizmetId);
    }
}