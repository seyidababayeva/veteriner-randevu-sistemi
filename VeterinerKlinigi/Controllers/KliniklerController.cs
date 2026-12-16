using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Data;

[Authorize(Roles = Roller.Admin)]
public class KliniklerController : Controller
{
    private readonly VeterinerDbContext _context;

    public KliniklerController(VeterinerDbContext context)
    {
        _context = context;
    }

  
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Klinikler.ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync(m => m.Id == id);
        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

   
    public IActionResult Create()
    {
        return View();
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati,Hizmetler")] Klinik klinik)
    {
        if (ModelState.IsValid)
        {
            _context.Add(klinik);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(klinik);
    }

  
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null)
        {
            return NotFound();
        }
        return View(klinik);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati,Hizmetler")] Klinik klinik)
    {
        if (id != klinik.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(klinik);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!KlinikExists(klinik.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(klinik);
    }

  
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync(m => m.Id == id);
        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

  
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik != null)
        {
            _context.Klinikler.Remove(klinik);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool KlinikExists(int? id)
    {
        return _context.Klinikler.Any(e => e.Id == id);
    }
}
