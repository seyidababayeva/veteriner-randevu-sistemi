using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Servisler;
using VeterinerKlinigi.ViewModels;

// Admin paneli: özet sayılar, onay bekleyen randevular, hizmet istatistiği ve yönetim sayfalarına kısayollar.
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly VeterinerDbContext _veritabani;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly IstatistikServisi _istatistikServisi;

    public AdminController(
        VeterinerDbContext veritabani,
        UserManager<Kullanici> kullaniciYoneticisi,
        IstatistikServisi istatistikServisi)
    {
        _veritabani = veritabani;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _istatistikServisi = istatistikServisi;
    }

    public async Task<IActionResult> Index()
    {
        var uyeler = await _kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye);

        var model = new AdminPaneliViewModel
        {
            KlinikSayisi = await _veritabani.Klinikler.CountAsync(),
            HizmetSayisi = await _veritabani.Hizmetler.CountAsync(),
            VeterinerSayisi = await _veritabani.Veterinerler.CountAsync(),
            UyeSayisi = uyeler.Count,
            EvcilHayvanSayisi = await _veritabani.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _veritabani.Randevular.CountAsync(randevuKaydi => randevuKaydi.Durum == RandevuDurumu.Bekliyor),
            BekleyenRandevular = await _veritabani.Randevular
                .Include(randevuKaydi => randevuKaydi.Hizmet)
                .Include(randevuKaydi => randevuKaydi.Veteriner)
                .Include(randevuKaydi => randevuKaydi.EvcilHayvan)
                .Where(randevuKaydi => randevuKaydi.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(randevuKaydi => randevuKaydi.BaslangicZamani)
                .Take(10)
                .ToListAsync(),
            HizmetIstatistikleri = await _istatistikServisi.HizmeteGoreAsync()
        };

        return View(model);
    }
}