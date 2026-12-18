using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;

[ApiController]
[Route("api/istatistikler")]
[Authorize(Roles = Roller.Admin)]
public class IstatistiklerApiController : ControllerBase
{
    private readonly VeterinerDbContext _veritabani;

    public IstatistiklerApiController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

   
    [HttpGet("hizmete-gore")]
    public async Task<ActionResult<List<HizmetIstatistikDto>>> HizmeteGore()
    {
        var istatistikler = await _veritabani.Randevular
            .Where(randevuKaydi => randevuKaydi.Durum != RandevuDurumu.Reddedildi)
            .GroupBy(randevuKaydi => randevuKaydi.Hizmet!.Ad)
            .Select(grup => new HizmetIstatistikDto
            {
                HizmetAdi = grup.Key,
                RandevuSayisi = grup.Count(),
                Gelir = grup
                    .Where(randevuKaydi => randevuKaydi.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(randevuKaydi => randevuKaydi.Ucret)
            })
            .OrderByDescending(istatistik => istatistik.RandevuSayisi)
            .ToListAsync();

        return Ok(istatistikler);
    }
}