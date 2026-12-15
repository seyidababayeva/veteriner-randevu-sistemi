using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Data;

public class VeterinerlerController : Controller
{
    private readonly VeterinerDbContext _veritabani;

    public VeterinerlerController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    // Formdaki klinik seçim listesini hazırlar ("Id" arka planda giden değer, "Ad" ekranda görünen yazı).
    private void KlinikSecenekleriniHazirla(int? seciliKlinikId = null)
    {
        ViewData["KlinikSecenekleri"] = new SelectList(_veritabani.Klinikler, "Id", "Ad", seciliKlinikId);
    }

    // GET: Veterinerler (liste sayfası)
    public async Task<IActionResult> Index()
    {
        var veterinerler = _veritabani.Veterinerler.Include(veterinerKaydi => veterinerKaydi.Klinik);
        return View(await veterinerler.ToListAsync());
    }

    // GET: Veterinerler/Details/5 (detay sayfası)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    // GET: Veterinerler/Create (boş form)
    public IActionResult Create()
    {
        KlinikSecenekleriniHazirla();
        return View();
    }

    // POST: Veterinerler/Create (kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,AdSoyad,Uzmanlik,KlinikId")] Veteriner veteriner)
    {
        if (ModelState.IsValid)
        {
            _veritabani.Add(veteriner);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        KlinikSecenekleriniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    // GET: Veterinerler/Edit/5 (düzenleme formu)
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _veritabani.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        KlinikSecenekleriniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    // POST: Veterinerler/Edit/5 (değişiklikleri kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,Uzmanlik,KlinikId")] Veteriner veteriner)
    {
        if (id != veteriner.Id) return NotFound();

        if (ModelState.IsValid)
        {
            // Kaydı veritabanından yükleyip sadece formdaki alanları kopyalıyoruz.
            // Böylece formda olmayan KullaniciId alanı (Identity hesabı bağlantısı) silinmez.
            var mevcutVeteriner = await _veritabani.Veterinerler.FindAsync(id);
            if (mevcutVeteriner == null) return NotFound();

            mevcutVeteriner.AdSoyad = veteriner.AdSoyad;
            mevcutVeteriner.Uzmanlik = veteriner.Uzmanlik;
            mevcutVeteriner.KlinikId = veteriner.KlinikId;

            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        KlinikSecenekleriniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    // GET: Veterinerler/Delete/5 ("emin misiniz?" sayfası)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    // POST: Veterinerler/Delete/5 (silmeyi onayla)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _veritabani.Veterinerler.FindAsync(id);
        if (veteriner == null) return RedirectToAction(nameof(Index));

        try
        {
            _veritabani.Veterinerler.Remove(veteriner);
            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            // Veterinerin randevusu varsa veritabanı silmeyi reddeder (DbContext'te Restrict koymuştuk).
            // Hata sayfası yerine silme sayfasında Türkçe bir mesaj gösteriyoruz.
            var veterinerBilgisi = await _veritabani.Veterinerler
                .AsNoTracking()
                .Include(veterinerKaydi => veterinerKaydi.Klinik)
                .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);

            ViewData["Hata"] = "Bu veteriner hekimin randevuları olduğu için silinemez.";
            return View("Delete", veterinerBilgisi);
        }
    }
}