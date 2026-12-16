using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public static class VeriBaslatici
{

    private const string AdminEposta = "b241210573@sakarya.edu.tr";
    private const string AdminSifre = "sau";   

    public static async Task BaslatAsync(IServiceProvider servisSaglayici)
    {
        var rolYoneticisi = servisSaglayici.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = servisSaglayici.GetRequiredService<UserManager<Kullanici>>();

        
        foreach (var rolAdi in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rolAdi))
            {
                await rolYoneticisi.CreateAsync(new IdentityRole(rolAdi));
            }
        }

        var adminKullanici = await kullaniciYoneticisi.FindByEmailAsync(AdminEposta);
        if (adminKullanici == null)
        {
            adminKullanici = new Kullanici
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true,
                AdSoyad = "Yönetici"
            };

            var sonuc = await kullaniciYoneticisi.CreateAsync(adminKullanici, AdminSifre);
            if (!sonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    "Admin oluşturulamadı: " + string.Join("; ", sonuc.Errors.Select(hata => hata.Description)));
            }
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(adminKullanici, Roller.Admin))
        {
            await kullaniciYoneticisi.AddToRoleAsync(adminKullanici, Roller.Admin);
        }
    }
}