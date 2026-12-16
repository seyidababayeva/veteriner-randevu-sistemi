using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public HesapController(
        UserManager<Kullanici> kullaniciYoneticisi,
        SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel kayitBilgileri)
    {
        if (!ModelState.IsValid) return View(kayitBilgileri);

        var yeniKullanici = new Kullanici
        {
            UserName = kayitBilgileri.Eposta,  
            Email = kayitBilgileri.Eposta,
            AdSoyad = kayitBilgileri.AdSoyad
        };

       
        var sonuc = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, kayitBilgileri.Sifre);

        if (sonuc.Succeeded)
        {
            
            await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, Roller.Uye);
            await _girisYoneticisi.SignInAsync(yeniKullanici, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var hataMesaji in sonuc.Errors.Select(HataMesajiniCevir).Distinct())
        {
            ModelState.AddModelError(string.Empty, hataMesaji);
        }
        return View(kayitBilgileri);
    }

    
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel girisBilgileri, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(girisBilgileri);

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            girisBilgileri.Eposta,
            girisBilgileri.Sifre,
            girisBilgileri.BeniHatirla,
            lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
         
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        
        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(girisBilgileri);
    }

  
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    
    public IActionResult ErisimEngellendi()
    {
        return View();
    }

    
    private static string HataMesajiniCevir(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap var.",
        "InvalidEmail" or "InvalidUserName" => "Geçerli bir e-posta adresi giriniz.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => hata.Description
    };
}