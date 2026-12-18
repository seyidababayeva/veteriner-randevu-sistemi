using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class AdminPaneliViewModel{
    public int KlinikSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UyeSayisi { get; set; }
     public int EvcilHayvanSayisi { get; set; }//evcil hayvan bilgisi 
    public int BekleyenRandevuSayisi { get; set; }
    public List<Randevu> BekleyenRandevular { get; set; } = new();
    public List<HizmetIstatistikDto> HizmetIstatistikleri { get; set; } = new();
}