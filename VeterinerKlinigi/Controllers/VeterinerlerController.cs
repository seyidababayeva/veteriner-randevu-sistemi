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

    // Formdaki klinik seçim listesini hazırlar ("Id" arka planda giden değer, "Ad" ekranda görünen yazı).
    private void KlinikSecenekleriniHazirla(int? seciliKlinikId = null)
    {
        ViewData["KlinikSecenekleri"] = new SelectList(_veritabani.Klinikler, "Id", "Ad", seciliKlinikId);
    }

    // Identity'nin İngilizce hata mesajlarını Türkçeye çevirir.
    private static string HataMesajiniCevir(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap var.",
        "InvalidEmail" or "InvalidUserName" => "Geçerli bir e-posta adresi giriniz.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => hata.Description
    };

    // GET: Veterinerler (liste sayfası)
    public async Task<IActionResult> Index()
    {
        var veterinerler = _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .Include(veterinerKaydi => veterinerKaydi.Hesap);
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
        return View(new VeterinerOlusturViewModel());
    }

    // POST: Veterinerler/Create (hekimi ve giriş hesabını birlikte oluşturur)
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
            // 1. Giriş hesabını oluştur (şifre hash'lenerek saklanır).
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
                // 2. Hesaba Veteriner rolünü ver.
                await _kullaniciYoneticisi.AddToRoleAsync(yeniHesap, Roller.Veteriner);

                // 3. Hekim kaydını oluştur ve hesaba bağla.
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
                    // Hekim kaydı başarısız olduysa açtığımız hesabı da geri alıyoruz, sahipsiz hesap kalmasın.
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
            // Kaydı veritabanından yükleyip sadece formdaki alanları kopyalıyoruz,
            // böylece formda olmayan KullaniciId (hesap bağlantısı) silinmez.
            var mevcutVeteriner = await _veritabani.Veterinerler.FindAsync(id);
            if (mevcutVeteriner == null) return NotFound();

            mevcutVeteriner.AdSoyad = veteriner.AdSoyad;
            mevcutVeteriner.Uzmanlik = veteriner.Uzmanlik;
            mevcutVeteriner.KlinikId = veteriner.KlinikId;

            // Hekimin giriş hesabı varsa, menüde görünen adı da güncelleyelim.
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

        string? bagliHesapId = veteriner.KullaniciId;

        try
        {
            _veritabani.Veterinerler.Remove(veteriner);
            await _veritabani.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Veterinerin randevuları varsa veritabanı silmeyi reddeder (DbContext'te Restrict koymuştuk).
            var veterinerBilgisi = await _veritabani.Veterinerler
                .AsNoTracking()
                .Include(veterinerKaydi => veterinerKaydi.Klinik)
                .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == id);

            ViewData["Hata"] = "Bu veteriner hekimin randevuları olduğu için silinemez.";
            return View("Delete", veterinerBilgisi);
        }

        // Hekim silindi, giriş hesabı da boşta kalmasın.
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