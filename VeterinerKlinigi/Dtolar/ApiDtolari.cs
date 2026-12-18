using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Dtolar;

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public int KlinikId { get; set; }
    public string KlinikAdi { get; set; } = "";
}

public class UygunHekimDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = "";
    public string KlinikAdi { get; set; } = "";
    public List<string> UygunSaatler { get; set; } = new();   
}

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Hizmet numarası geçersiz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner numarası geçersiz.")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan numarası geçersiz.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? BaslangicZamani { get; set; }
}

public class RandevuDto
{
    public int Id { get; set; }
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public string HizmetAdi { get; set; } = "";
    public string VeterinerAdSoyad { get; set; } = "";
    public string EvcilHayvanAdi { get; set; } = "";
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = "";
    public string? RedNedeni { get; set; }
    public string? MuayeneNotu { get; set; }
}

public class HizmetIstatistikDto
{
    public string HizmetAdi { get; set; } = "";
    public int RandevuSayisi { get; set; }
    public decimal Gelir { get; set; }
}
public class AsiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = "";
    public DateOnly YapilmaTarihi { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
}

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = "";
    public List<AsiDto> GecmisAsilar { get; set; } = new();     
    public List<AsiDto> YaklasanAsilar { get; set; } = new();    
}