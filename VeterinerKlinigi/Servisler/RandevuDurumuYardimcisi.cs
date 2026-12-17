using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Servisler;

public static class RandevuDurumuYardimcisi
{
    public static string Metin(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => durum.ToString()
    };

    public static string RozetSinifi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-success",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-secondary",
        _ => "text-bg-light"
    };
}