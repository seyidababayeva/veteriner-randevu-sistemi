using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerDbContext _veritabani;

    public VeterinerlerApiController(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(int? klinikId, string? ad)
    {
        var sorgu = _veritabani.Veterinerler.AsQueryable();

        if (klinikId != null)
        {
            sorgu = sorgu.Where(veterinerKaydi => veterinerKaydi.KlinikId == klinikId);
        }

        if (!string.IsNullOrWhiteSpace(ad))
        {
            
            sorgu = sorgu.Where(veterinerKaydi => EF.Functions.ILike(veterinerKaydi.AdSoyad, $"%{ad.Trim()}%"));
        }

        var liste = await sorgu
            .OrderBy(veterinerKaydi => veterinerKaydi.AdSoyad)
            .Select(veterinerKaydi => new VeterinerDto
            {
                Id = veterinerKaydi.Id,
                AdSoyad = veterinerKaydi.AdSoyad,
                KlinikId = veterinerKaydi.KlinikId,
                KlinikAdi = veterinerKaydi.Klinik!.Ad
            })
            .ToListAsync();

        return Ok(liste);
    }

   
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _veritabani.Veterinerler
            .Where(veterinerKaydi => veterinerKaydi.Id == id)
            .Select(veterinerKaydi => new VeterinerDto
            {
                Id = veterinerKaydi.Id,
                AdSoyad = veterinerKaydi.AdSoyad,
                KlinikId = veterinerKaydi.KlinikId,
                KlinikAdi = veterinerKaydi.Klinik!.Ad
            })
            .FirstOrDefaultAsync();

        if (veteriner == null) return NotFound(new { mesaj = "Veteriner bulunamadı." });

        return Ok(veteriner);
    }
}