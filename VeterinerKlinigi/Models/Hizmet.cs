using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret geçersiz.")]
    public decimal Ucret { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }
}