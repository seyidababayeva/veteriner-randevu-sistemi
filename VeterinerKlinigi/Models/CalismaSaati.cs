using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class CalismaSaati
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }
}