using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Servisler;

namespace VeterinerKlinigi.ViewModels;

public class RandevuOlusturViewModel{
    public int? HizmetId { get; set; }
    public DateOnly? Tarih { get; set; }
    public int? EvcilHayvanId { get; set; }

    public List<SelectListItem> HizmetSecenekleri { get; set; } = new();
       public List<SelectListItem> HayvanSecenekleri { get; set; } = new();

    // Arama yapıldıysa dolar.
    public Hizmet? SecilenHizmet { get; set; }
     public bool AramaYapildi { get; set; }
    public List<UygunHekimSaatleri> UygunHekimler { get; set; } = new();
}