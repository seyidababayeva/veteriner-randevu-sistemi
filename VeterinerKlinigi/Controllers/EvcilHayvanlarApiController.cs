using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Servisler;

[ApiController]
[Route("api/evcil-hayvanlar")]
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly HayvanServisi _hayvanServisi;

    public EvcilHayvanlarApiController(HayvanServisi hayvanServisi)
    {
        _hayvanServisi = hayvanServisi;
    }

    
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var sonuc = await _hayvanServisi.AsiTakvimiGetirAsync(id, KullaniciBilgisi.Olustur(User));
        if (sonuc == null) return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

        return Ok(sonuc);
    }
}