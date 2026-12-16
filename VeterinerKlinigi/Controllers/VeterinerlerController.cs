using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly VeterinerDbContext _veritabani;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VeterinerlerController(VeterinerDbContext veritabani, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _veritabani = veritabani;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

  
    private void KlinikSecenekleriniHazirla(int? seciliKlinikId = null)
    {
        ViewData["KlinikSecenekleri"] = new SelectList(_veritabani.Klinikler, "Id", "Ad", seciliKlinikId);
    }

    
    private static string HataMesajiniCevir(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap var.",
        "InvalidEmail" or "InvalidUserName" => "Geçerli bir e-posta adresi giriniz.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => hata.Description
    };


    public async Task<IActionResult> Index()
    {
        var veterinerler = _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .Include(veterinerKaydi => veterinerKaydi.Hesap);
        return View(await veterinerler.ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

   
    public IActionResult Create()
    {
        KlinikSecenekleriniHazirla();
        return View(new VeterinerOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerOlusturViewModel formBilgileri)
    {
        // Seçilen klinik gerçekten var mı?
        bool klinikVar = await _veritabani.Klinikler.AnyAsync(klinik => klinik.Id == formBilgileri.KlinikId);
        if (!klinikVar)
        {
            ModelState.AddModelError(nameof(formBilgileri.KlinikId), "Lütfen bir klinik seçiniz.");
        }

        if (ModelState.IsValid)
        {
            
            var yeniHesap = new Kullanici
            {
                UserName = formBilgileri.Eposta,
                Email = formBilgileri.Eposta,
                EmailConfirmed = true,
                AdSoyad = formBilgileri.AdSoyad
            };

            var hesapSonucu = await _kullaniciYoneticisi.CreateAsync(yeniHesap, formBilgileri.Sifre);
            if (hesapSonucu.Succeeded)
            {
               
                await _kullaniciYoneticisi.AddToRoleAsync(yeniHesap, Roller.Veteriner);

                var veteriner = new Veteriner
                {
                    AdSoyad = formBilgileri.AdSoyad,
                    Uzmanlik = formBilgileri.Uzmanlik,
                    KlinikId = formBilgileri.KlinikId,
                    KullaniciId = yeniHesap.Id
                };

                try
                {
                    _veritabani.Add(veteriner);
                    await _veritabani.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch
                {
                  
                    _veritabani.Entry(veteriner).State = EntityState.Detached;
                    await _kullaniciYoneticisi.DeleteAsync(yeniHesap);
                    throw;
                }
            }

            foreach (var hataMesaji in hesapSonucu.Errors.Select(HataMesajiniCevir).Distinct())
            {
                ModelState.AddModelError(string.Empty, hataMesaji);
            }
        }

        KlinikSecenekleriniHazirla(formBilgileri.KlinikId);
        return View(formBilgileri);
    }

   
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _veritabani.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        KlinikSecenekleriniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,Uzmanlik,KlinikId")] Veteriner veteriner)
    {
        if (id != veteriner.Id) return NotFound();

        if (ModelState.IsValid)
        {
           
            var mevcutVeteriner = await _veritabani.Veterinerler.FindAsync(id);
            if (mevcutVeteriner == null) return NotFound();

            mevcutVeteriner.AdSoyad = veteriner.AdSoyad;
            mevcutVeteriner.Uzmanlik = veteriner.Uzmanlik;
            mevcutVeteriner.KlinikId = veteriner.KlinikId;

            if (mevcutVeteriner.KullaniciId != null)
            {
                var hesap = await _kullaniciYoneticisi.FindByIdAsync(mevcutVeteriner.KullaniciId);
                if (hesap != null)
                {
                    hesap.AdSoyad = veteriner.AdSoyad;
                    await _kullaniciYoneticisi.UpdateAsync(hesap);
                }
            }

            await _veritabani.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        KlinikSecenekleriniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _veritabani.Veterinerler.FindAsync(id);
        if (veteriner == null) return RedirectToAction(nameof(Index));

        string? bagliHesapId = veteriner.KullaniciId;

        try
        {
            _veritabani.Veterinerler.Remove(veteriner);
            await _veritabani.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
           
            var veterinerBilgisi = await _veritabani.Veterinerler
                .AsNoTracking()
                .Include(veterinerKaydi => veterinerKaydi.Klinik)
                .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);

            ViewData["Hata"] = "Bu veteriner hekimin randevuları olduğu için silinemez.";
            return View("Delete", veterinerBilgisi);
        }

       
        if (bagliHesapId != null)
        {
            var hesap = await _kullaniciYoneticisi.FindByIdAsync(bagliHesapId);
            if (hesap != null)
            {
                await _kullaniciYoneticisi.DeleteAsync(hesap);
            }
        }

        return RedirectToAction(nameof(Index));
    }
}