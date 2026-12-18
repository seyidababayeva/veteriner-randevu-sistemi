using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Servisler;

[ApiController]
[Route("api/randevular")]
public class RandevularApiController : ControllerBase
{
    private readonly VeterinerDbContext _veritabani;
    private readonly RandevuServisi _randevuServisi;

    public RandevularApiController(VeterinerDbContext veritabani, RandevuServisi randevuServisi)
    {
        _veritabani = veritabani;
        _randevuServisi = randevuServisi;
    }

    private string GirisYapanKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private KullaniciBilgisi GirisYapan => KullaniciBilgisi.Olustur(User);

   
    private IQueryable<Randevu> ErisilebilirRandevular() => _randevuServisi.ErisilebilirRandevular(GirisYapan);

    
    [HttpGet("uygun-hekimler")]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimler(int hizmetId, DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return BadRequest(new { mesaj = "Geçmiş bir tarih seçilemez." });
        }

        bool hizmetVarMi = await _veritabani.Hizmetler.AnyAsync(hizmetKaydi => hizmetKaydi.Id == hizmetId);
        if (!hizmetVarMi) return NotFound(new { mesaj = "Hizmet bulunamadı." });

        var hekimler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);

        var sonuc = hekimler
            .Select(hekim => new UygunHekimDto
            {
                VeterinerId = hekim.VeterinerId,
                VeterinerAdSoyad = hekim.VeterinerAdSoyad,
                KlinikAdi = hekim.KlinikAdi,
                UygunSaatler = hekim.UygunSaatler.Select(saat => saat.ToString("HH:mm")).ToList()
            })
            .ToList();

        return Ok(sonuc);
    }

   
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele()
    {
        var randevular = await ErisilebilirRandevular()
            .OrderByDescending(randevuKaydi => randevuKaydi.BaslangicZamani)
            .ToListAsync();

        return Ok(randevular.Select(RandevuServisi.DtoyaCevir).ToList());
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);

        if (randevu == null) return NotFound(new { mesaj = "Randevu bulunamadı." });

        return Ok(RandevuServisi.DtoyaCevir(randevu));
    }

    
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istekGovdesi)
    {
        var istek = new RandevuIstegi
        {
            HizmetId = istekGovdesi.HizmetId,
            VeterinerId = istekGovdesi.VeterinerId,
            EvcilHayvanId = istekGovdesi.EvcilHayvanId,
            BaslangicZamani = istekGovdesi.BaslangicZamani!.Value
        };

        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, GirisYapanKullaniciId, GirisYapan.AdminMi);

        if (!sonuc.Basarili)
        {
            return BadRequest(new { mesaj = sonuc.HataMesaji });
        }

        var yeniRandevu = await ErisilebilirRandevular()
            .FirstAsync(randevuKaydi => randevuKaydi.Id == sonuc.Randevu!.Id);

        return CreatedAtAction(nameof(Getir), new { id = yeniRandevu.Id }, RandevuServisi.DtoyaCevir(yeniRandevu));
    }
}