using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Data;

[Authorize(Roles = Roller.Admin)]
public class CalismaSaatleriController : Controller
{
    private readonly VeterinerDbContext _veritabani;

    public CalismaSaatleriController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

   
    private async Task SecenekleriHazirla(int? seciliVeterinerId = null)
    {
        var veterinerHekimler = await _veritabani.Veterinerler
            .OrderBy(veterinerKaydi => veterinerKaydi.AdSoyad)
            .ToListAsync();
        ViewData["VeterinerSecenekleri"] = new SelectList(veterinerHekimler, "Id", "AdSoyad", seciliVeterinerId);

    
        var gunSirasi = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };
        ViewData["GunSecenekleri"] = gunSirasi
            .Select(gun => new SelectListItem { Value = gun.ToString(), Text = CalismaSaati.GunAdiGetir(gun) })
            .ToList();
    }

    private async Task KurallariKontrolEt(CalismaSaati calismaSaati)
    {
        var veterinerHekim = await _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == calismaSaati.VeterinerId);

        if (veterinerHekim == null)
        {
            ModelState.AddModelError(string.Empty, "Lütfen bir veteriner hekim seçiniz.");
            return;
        }

        if (calismaSaati.BitisSaati <= calismaSaati.BaslangicSaati)
        {
            ModelState.AddModelError(string.Empty, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

       
        var klinik = veterinerHekim.Klinik;
        if (klinik != null &&
            (calismaSaati.BaslangicSaati < klinik.AcilisSaati || calismaSaati.BitisSaati > klinik.KapanisSaati))
        {
            ModelState.AddModelError(string.Empty,
                $"Çalışma saatleri kliniğin çalışma saatleri ({klinik.AcilisSaati.ToString("HH\\:mm")} - {klinik.KapanisSaati.ToString("HH\\:mm")}) içinde olmalıdır.");
        }

      
        bool cakisanVar = await _veritabani.CalismaSaatleri.AnyAsync(kayitSatiri =>
            kayitSatiri.VeterinerId == calismaSaati.VeterinerId &&
            kayitSatiri.Gun == calismaSaati.Gun &&
            kayitSatiri.Id != calismaSaati.Id &&
            calismaSaati.BaslangicSaati < kayitSatiri.BitisSaati &&
            calismaSaati.BitisSaati > kayitSatiri.BaslangicSaati);
        if (cakisanVar)
        {
            ModelState.AddModelError(string.Empty,
                "Bu veteriner hekimin aynı günde bu saatlerle çakışan başka bir çalışma saati var.");
        }
    }

    
    public async Task<IActionResult> Index()
    {
        var calismaSaatleri = await _veritabani.CalismaSaatleri
            .Include(kayitSatiri => kayitSatiri.Veteriner)
            .ToListAsync();

        var siraliListe = calismaSaatleri
            .OrderBy(kayitSatiri => kayitSatiri.Veteriner?.AdSoyad)
            .ThenBy(kayitSatiri => ((int)kayitSatiri.Gun + 6) % 7)
            .ThenBy(kayitSatiri => kayitSatiri.BaslangicSaati)
            .ToList();

        return View(siraliListe);
    }

    
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var calismaSaati = await _veritabani.CalismaSaatleri
            .Include(kayitSatiri => kayitSatiri.Veteriner)
            .FirstOrDefaultAsync(kayitSatiri => kayitSatiri.Id == id);
        if (calismaSaati == null) return NotFound();

        return View(calismaSaati);
    }

    public async Task<IActionResult> Create()
    {
        await SecenekleriHazirla();

        return View(new CalismaSaati { Gun = DayOfWeek.Monday });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] CalismaSaati calismaSaati)
    {
        await KurallariKontrolEt(calismaSaati);

        if (ModelState.IsValid)
        {
            _veritabani.Add(calismaSaati);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await SecenekleriHazirla(calismaSaati.VeterinerId);
        return View(calismaSaati);
    }

  
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var calismaSaati = await _veritabani.CalismaSaatleri.FindAsync(id);
        if (calismaSaati == null) return NotFound();

        await SecenekleriHazirla(calismaSaati.VeterinerId);
        return View(calismaSaati);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] CalismaSaati calismaSaati)
    {
        if (id != calismaSaati.Id) return NotFound();

        await KurallariKontrolEt(calismaSaati);

        if (ModelState.IsValid)
        {
            try
            {
                _veritabani.Update(calismaSaati);
                await _veritabani.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CalismaSaatiVarMi(calismaSaati.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        await SecenekleriHazirla(calismaSaati.VeterinerId);
        return View(calismaSaati);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var calismaSaati = await _veritabani.CalismaSaatleri
            .Include(kayitSatiri => kayitSatiri.Veteriner)
            .FirstOrDefaultAsync(kayitSatiri => kayitSatiri.Id == id);
        if (calismaSaati == null) return NotFound();

        return View(calismaSaati);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var calismaSaati = await _veritabani.CalismaSaatleri.FindAsync(id);
        if (calismaSaati != null)
        {
            _veritabani.CalismaSaatleri.Remove(calismaSaati);
        }
        await _veritabani.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool CalismaSaatiVarMi(int calismaSaatiId)
    {
        return _veritabani.CalismaSaatleri.Any(kayitSatiri => kayitSatiri.Id == calismaSaatiId);
    }
}