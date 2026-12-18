using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class GirisViewModel{
   
    [Required(ErrorMessage = "E-posta zorunludur.")]//e posta 
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
}