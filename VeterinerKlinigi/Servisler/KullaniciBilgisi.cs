using System.Security.Claims;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Servisler;

public class KullaniciBilgisi
{
    public string Id { get; private set; } = string.Empty;
    public bool AdminMi { get; private set; }
    public bool VeterinerMi { get; private set; }

    public bool Taniniyor => !string.IsNullOrEmpty(Id);

    public static KullaniciBilgisi Olustur(ClaimsPrincipal? kullanici)
    {
        return new KullaniciBilgisi
        {
            Id = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            AdminMi = kullanici?.IsInRole(Roller.Admin) ?? false,
            VeterinerMi = kullanici?.IsInRole(Roller.Veteriner) ?? false
        };
    }
}