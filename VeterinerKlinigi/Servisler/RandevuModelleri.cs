using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Servisler;


public class UygunHekimSaatleri
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public List<TimeOnly> UygunSaatler { get; set; } = new();
}


public class RandevuIstegi
{

    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public int EvcilHayvanId { get; set; }
    public DateTime BaslangicZamani { get; set; }
}

public class RandevuSonucu
{
    public bool Basarili { get; private set; }
    public string? HataMesaji { get; private set; }
    public Randevu? Randevu { get; private set; }

    public static RandevuSonucu BasariylaOlustu(Randevu randevu) =>
        new RandevuSonucu { Basarili = true, Randevu = randevu };

    public static RandevuSonucu Hatali(string hataMesaji) =>
        new RandevuSonucu { Basarili = false, HataMesaji = hataMesaji };
}