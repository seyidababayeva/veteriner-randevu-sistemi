using System.Security.Cryptography;
using System.Text;

namespace VeterinerKlinigi.Servisler;

public class McpAnahtarServisi
{
    private readonly byte[] _gizliParola;

    public McpAnahtarServisi(IConfiguration ayarlar)
    {
        string gizli = ayarlar["Mcp:GizliAnahtar"] ?? string.Empty;
        _gizliParola = Encoding.UTF8.GetBytes(gizli);
    }

    public bool Hazir => _gizliParola.Length >= 16;

    public string Uret(string kullaniciId)
    {
        if (!Hazir)
        {
            throw new InvalidOperationException("Mcp:GizliAnahtar ayarlanmamış.");
        }
        return kullaniciId + "." + Imzala(kullaniciId);
    }

    public string? KullaniciIdCoz(string? anahtar)
    {
        if (!Hazir || string.IsNullOrWhiteSpace(anahtar)) return null;

        int noktaKonumu = anahtar.LastIndexOf('.');
        if (noktaKonumu <= 0 || noktaKonumu == anahtar.Length - 1) return null;

        string kullaniciId = anahtar.Substring(0, noktaKonumu);
        string gelenImza = anahtar.Substring(noktaKonumu + 1);
        string beklenenImza = Imzala(kullaniciId);

        bool dogruMu = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(gelenImza),
            Encoding.UTF8.GetBytes(beklenenImza));

        return dogruMu ? kullaniciId : null;
    }

    private string Imzala(string kullaniciId)
    {
        using var hmac = new HMACSHA256(_gizliParola);
        byte[] ozet = hmac.ComputeHash(Encoding.UTF8.GetBytes(kullaniciId));
        return Convert.ToBase64String(ozet).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}