using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Uzmanlik { get; set; } = string.Empty;

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    // Giriş yapan kullanıcıyla bağlantı (Identity kurulunca doldurulacak)
    public string? KullaniciId { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new List<VeterinerHizmet>();

    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();
}