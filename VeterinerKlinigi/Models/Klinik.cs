using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }

    // Bu kliniğin sunduğu hizmetler
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
}