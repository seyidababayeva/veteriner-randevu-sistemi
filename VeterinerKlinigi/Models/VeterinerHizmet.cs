using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class VeterinerHizmet
{
    public int Id { get; set; }

    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Display(Name = "Veteriner Hekim")]
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Display(Name = "Hizmet")]
    public Hizmet? Hizmet { get; set; }
}