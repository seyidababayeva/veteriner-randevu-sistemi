using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Servisler;

public class HayvanServisi
{
    private readonly VeterinerDbContext _veritabani;

    public HayvanServisi(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    public IQueryable<EvcilHayvan> ErisilebilirHayvanlar(KullaniciBilgisi kullanici)
    {
        IQueryable<EvcilHayvan> sorgu = _veritabani.EvcilHayvanlar.Include(hayvanKaydi => hayvanKaydi.Sahip);

        if (kullanici.AdminMi) return sorgu;

        string kullaniciId = kullanici.Id;

        if (kullanici.VeterinerMi)
        {
            return sorgu.Where(hayvanKaydi =>
                _veritabani.Randevular.Any(randevuKaydi =>
                    randevuKaydi.EvcilHayvanId == hayvanKaydi.Id &&
                    randevuKaydi.Veteriner!.KullaniciId == kullaniciId));
        }

        return sorgu.Where(hayvanKaydi => hayvanKaydi.SahipId == kullaniciId);
    }

    public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, KullaniciBilgisi kullanici)
    {
        var hayvan = await ErisilebilirHayvanlar(kullanici)
            .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == evcilHayvanId);
        if (hayvan == null) return null;

        return await AsiTakvimiOlusturAsync(hayvan);
    }

    public async Task<List<EvcilHayvan>> HayvanlariAdlaBulAsync(string hayvanAdi, KullaniciBilgisi kullanici)
    {
        string aranan = hayvanAdi.Trim();

        return await ErisilebilirHayvanlar(kullanici)
            .Where(hayvanKaydi => EF.Functions.ILike(hayvanKaydi.Ad, aranan))
            .OrderBy(hayvanKaydi => hayvanKaydi.Id)
            .ToListAsync();
    }

    public async Task<AsiTakvimiDto> AsiTakvimiOlusturAsync(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var tumAsilar = await _veritabani.AsiKayitlari
            .Where(asiKaydi => asiKaydi.EvcilHayvanId == hayvan.Id)
            .ToListAsync();

        return new AsiTakvimiDto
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