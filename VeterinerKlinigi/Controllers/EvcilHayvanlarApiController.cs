using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;

[ApiController]
[Route("api/evcil-hayvanlar")]
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly VeterinerDbContext _veritabani;

    public EvcilHayvanlarApiController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    private string GirisYapanKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        IQueryable<EvcilHayvan> hayvanSorgusu = _veritabani.EvcilHayvanlar;

        if (!AdminMi)
        {
            string kullaniciId = GirisYapanKullaniciId;

            if (VeterinerMi)
            {
                hayvanSorgusu = hayvanSorgusu.Where(hayvanKaydi =>
                    _veritabani.Randevular.Any(randevuKaydi =>
                        randevuKaydi.EvcilHayvanId == hayvanKaydi.Id &&
                        randevuKaydi.Veteriner!.KullaniciId == kullaniciId));
            }
            else
            {
                hayvanSorgusu = hayvanSorgusu.Where(hayvanKaydi => hayvanKaydi.SahipId == kullaniciId);
            }
        }

        var hayvan = await hayvanSorgusu.FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == id);
        if (hayvan == null) return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var tumAsilar = await _veritabani.AsiKayitlari
            .Where(asiKaydi => asiKaydi.EvcilHayvanId == id)
            .ToListAsync();

        var sonuc = new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            EvcilHayvanAdi = hayvan.Ad,

            GecmisAsilar = tumAsilar
                .Where(asiKaydi => asiKaydi.YapilmaTarihi <= bugun)
                .OrderByDescending(asiKaydi => asiKaydi.YapilmaTarihi)
                .Select(AsiDtosunaCevir)
                .ToList(),

            YaklasanAsilar = tumAsilar
                .Where(asiKaydi => asiKaydi.SonrakiDozTarihi != null && asiKaydi.SonrakiDozTarihi >= bugun)
                .OrderBy(asiKaydi => asiKaydi.SonrakiDozTarihi)
                .Select(AsiDtosunaCevir)
                .ToList()
        };

        return Ok(sonuc);
    }

    private static AsiDto AsiDtosunaCevir(AsiKaydi asiKaydi)
    {
        return new AsiDto
        {
            Id = asiKaydi.Id,
            AsiAdi = asiKaydi.AsiAdi,
            YapilmaTarihi = asiKaydi.YapilmaTarihi,
            SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi
        };
    }
}