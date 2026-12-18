using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Servisler;

public class IstatistikServisi
{
    private readonly VeterinerDbContext _veritabani;

    public IstatistikServisi(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    public async Task<List<HizmetIstatistikDto>> HizmeteGoreAsync()
    {
        return await _veritabani.Randevular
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
    }
}