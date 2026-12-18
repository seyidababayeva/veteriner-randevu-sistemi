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
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    //  admin hepsini, hekim kendisine geleni, üye kendi hayvanlarınınkini görür.
    private IQueryable<Randevu> ErisilebilirRandevular()
    {
        IQueryable<Randevu> sorgu = _veritabani.Randevular
            .Include(randevuKaydi => randevuKaydi.Hizmet)
            .Include(randevuKaydi => randevuKaydi.Veteriner)
            .Include(randevuKaydi => randevuKaydi.EvcilHayvan);

        if (AdminMi) return sorgu;

        string kullaniciId = GirisYapanKullaniciId;

        if (VeterinerMi)
        {
            return sorgu.Where(randevuKaydi => randevuKaydi.Veteriner!.KullaniciId == kullaniciId);
        }

        return sorgu.Where(randevuKaydi => randevuKaydi.EvcilHayvan!.SahipId == kullaniciId);
    }

    private static RandevuDto DtoyaCevir(Randevu randevuKaydi)
    {
        return new RandevuDto
        {
            Id = randevuKaydi.Id,
            BaslangicZamani = randevuKaydi.BaslangicZamani,
            BitisZamani = randevuKaydi.BitisZamani,
            HizmetAdi = randevuKaydi.Hizmet?.Ad ?? "",
            VeterinerAdSoyad = randevuKaydi.Veteriner?.AdSoyad ?? "",
            EvcilHayvanAdi = randevuKaydi.EvcilHayvan?.Ad ?? "",
            Ucret = randevuKaydi.Ucret,
            Durum = RandevuDurumuYardimcisi.Metin(randevuKaydi.Durum),
            RedNedeni = randevuKaydi.RedNedeni,
            MuayeneNotu = randevuKaydi.MuayeneNotu
        };
    }

   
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

        return Ok(randevular.Select(DtoyaCevir).ToList());
    }

   
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await ErisilebilirRandevular()
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == id);

        if (randevu == null) return NotFound(new { mesaj = "Randevu bulunamadı." });

        return Ok(DtoyaCevir(randevu));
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

        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, GirisYapanKullaniciId, AdminMi);

        if (!sonuc.Basarili)
        {
            return BadRequest(new { mesaj = sonuc.HataMesaji });
        }

        
        var yeniRandevu = await ErisilebilirRandevular()
            .Where(randevuKaydi => randevuKaydi.VeterinerId == istek.VeterinerId
                                && randevuKaydi.EvcilHayvanId == istek.EvcilHayvanId
                                && randevuKaydi.BaslangicZamani == istek.BaslangicZamani)
            .OrderByDescending(randevuKaydi => randevuKaydi.Id)
            .FirstAsync();

        return CreatedAtAction(nameof(Getir), new { id = yeniRandevu.Id }, DtoyaCevir(yeniRandevu));
    }
}