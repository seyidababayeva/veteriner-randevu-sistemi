using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
     public Hizmet? Hizmet { get; set; }

    [Display(Name = "Veteriner")]
     public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Randevu zamanı zorunludur.")]
    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    // Başlangıç + hizmet süresi (çakışma kontrolünde kullanılacak)
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Randevu anındaki ücret (hizmet fiyatı sonra değişse bile bu sabit kalır)
    [Column(TypeName = "decimal(10,2)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }
}