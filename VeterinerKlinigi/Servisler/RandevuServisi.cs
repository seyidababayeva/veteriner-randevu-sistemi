using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Servisler;

public class RandevuServisi
{
    
    private const int SlotAdimiDakika = 15;

    private readonly VeterinerDbContext _veritabani;

    public RandevuServisi(VeterinerDbContext veritabani)
    {
        _veritabani = veritabani;
    }

    public async Task<List<UygunHekimSaatleri>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _veritabani.Hizmetler
            .FirstOrDefaultAsync(hizmetKaydi => hizmetKaydi.Id == hizmetId);
        if (hizmet == null) return new List<UygunHekimSaatleri>();

       
        var hekimler = await _veritabani.Veterinerler
            .Include(veterinerKaydi => veterinerKaydi.Klinik)
            .Include(veterinerKaydi => veterinerKaydi.CalismaSaatleri)
            .Where(veterinerKaydi =>
                veterinerKaydi.KlinikId == hizmet.KlinikId &&
                veterinerKaydi.VeterinerHizmetleri.Any(eslesme => eslesme.HizmetId == hizmetId))
            .OrderBy(veterinerKaydi => veterinerKaydi.AdSoyad)
            .ToListAsync();

      
        var gunBaslangici = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBaslangici.AddDays(1);
        var hekimNumaralari = hekimler.Select(veterinerKaydi => veterinerKaydi.Id).ToList();

        var doluRandevular = await _veritabani.Randevular
            .Where(randevu =>
                hekimNumaralari.Contains(randevu.VeterinerId) &&
                randevu.Durum != RandevuDurumu.Reddedildi &&
                randevu.BaslangicZamani < gunSonu &&
                randevu.BitisZamani > gunBaslangici)
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuclar = new List<UygunHekimSaatleri>();

        foreach (var hekim in hekimler)
        {
            var uygunSaatler = new List<TimeOnly>();

           
            var gunAraliklari = hekim.CalismaSaatleri
                .Where(calismaSaati => calismaSaati.Gun == tarih.DayOfWeek)
                .OrderBy(calismaSaati => calismaSaati.BaslangicSaati);

            foreach (var aralik in gunAraliklari)
            {
                var denenenSaat = aralik.BaslangicSaati;

                while (true)
                {
                    var baslangic = tarih.ToDateTime(denenenSaat);
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                   
                    if (bitis.Date != baslangic.Date || TimeOnly.FromDateTime(bitis) > aralik.BitisSaati) break;

                    bool gecmisteMi = baslangic <= simdi;
                    bool cakisiyorMu = doluRandevular.Any(randevu =>
                        randevu.VeterinerId == hekim.Id &&
                        baslangic < randevu.BitisZamani &&
                        bitis > randevu.BaslangicZamani);

                    if (!gecmisteMi && !cakisiyorMu)
                    {
                        uygunSaatler.Add(denenenSaat);
                    }

                    var sonrakiSaat = denenenSaat.AddMinutes(SlotAdimiDakika);
                    if (sonrakiSaat <= denenenSaat) break;   
                    denenenSaat = sonrakiSaat;
                }
            }

            if (uygunSaatler.Count > 0)
            {
                sonuclar.Add(new UygunHekimSaatleri
                {
                    VeterinerId = hekim.Id,
                    VeterinerAdSoyad = hekim.AdSoyad,
                    KlinikAdi = hekim.Klinik?.Ad ?? string.Empty,
                    UygunSaatler = uygunSaatler
                });
            }
        }

        return sonuclar;
    }

   
    public async Task<RandevuSonucu> RandevuOlusturAsync(
        RandevuIstegi istek, string istekYapanKullaniciId, bool yoneticiMi)
    {
        var hizmet = await _veritabani.Hizmetler
            .Include(hizmetKaydi => hizmetKaydi.Klinik)
            .FirstOrDefaultAsync(hizmetKaydi => hizmetKaydi.Id == istek.HizmetId);
        if (hizmet == null) return RandevuSonucu.Hatali("Seçilen hizmet bulunamadı.");

        var hekim = await _veritabani.Veterinerler
            .FirstOrDefaultAsync(veterinerKaydi => veterinerKaydi.Id == istek.VeterinerId);
        if (hekim == null) return RandevuSonucu.Hatali("Seçilen veteriner hekim bulunamadı.");

     
        var hayvan = await _veritabani.EvcilHayvanlar
            .FirstOrDefaultAsync(hayvanKaydi => hayvanKaydi.Id == istek.EvcilHayvanId);
        if (hayvan == null || (!yoneticiMi && hayvan.SahipId != istekYapanKullaniciId))
        {
            return RandevuSonucu.Hatali("Seçilen evcil hayvan bulunamadı.");
        }

       
        bool hekimHizmetiVeriyor = hekim.KlinikId == hizmet.KlinikId &&
            await _veritabani.VeterinerHizmetleri.AnyAsync(eslesme =>
                eslesme.VeterinerId == hekim.Id && eslesme.HizmetId == hizmet.Id);
        if (!hekimHizmetiVeriyor)
        {
            return RandevuSonucu.Hatali("Seçilen veteriner hekim bu hizmeti vermiyor.");
        }

        var baslangic = new DateTime(
            istek.BaslangicZamani.Year, istek.BaslangicZamani.Month, istek.BaslangicZamani.Day,
            istek.BaslangicZamani.Hour, istek.BaslangicZamani.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= DateTime.Now)
        {
            return RandevuSonucu.Hatali("Geçmiş bir zamana randevu alınamaz.");
        }

        var klinik = hizmet.Klinik!;
        var baslangicSaati = TimeOnly.FromDateTime(baslangic);
        var bitisSaati = TimeOnly.FromDateTime(bitis);

        if (bitis.Date != baslangic.Date ||
            baslangicSaati < klinik.AcilisSaati ||
            bitisSaati > klinik.KapanisSaati)
        {
            return RandevuSonucu.Hatali(
                $"Randevu kliniğin çalışma saatleri ({klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}) " +
                $"içinde bitmelidir. Bu hizmet {hizmet.SureDakika} dakika sürüyor.");
        }

       
        var gunAraliklari = await _veritabani.CalismaSaatleri
            .Where(calismaSaati => calismaSaati.VeterinerId == hekim.Id && calismaSaati.Gun == baslangic.DayOfWeek)
            .ToListAsync();

        bool musaitlikIcinde = gunAraliklari.Any(aralik =>
            baslangicSaati >= aralik.BaslangicSaati && bitisSaati <= aralik.BitisSaati);
        if (!musaitlikIcinde)
        {
            return RandevuSonucu.Hatali(
                $"Veteriner hekim bu gün ve saatte müsait değil. Randevu {baslangicSaati:HH\\:mm}-{bitisSaati:HH\\:mm} " +
                "arasında sürecek ve hekimin tanımlı çalışma saatlerinin içinde kalmalı.");
        }

     
        bool hekimMesgulMu = await _veritabani.Randevular.AnyAsync(randevu =>
            randevu.VeterinerId == hekim.Id &&
            randevu.Durum != RandevuDurumu.Reddedildi &&
            baslangic < randevu.BitisZamani &&
            bitis > randevu.BaslangicZamani);
        if (hekimMesgulMu)
        {
            return RandevuSonucu.Hatali("Bu saatte veteriner hekimin başka bir randevusu var.");
        }

       
        bool hayvanMesgulMu = await _veritabani.Randevular.AnyAsync(randevu =>
            randevu.EvcilHayvanId == hayvan.Id &&
            randevu.Durum != RandevuDurumu.Reddedildi &&
            baslangic < randevu.BitisZamani &&
            bitis > randevu.BaslangicZamani);
        if (hayvanMesgulMu)
        {
            return RandevuSonucu.Hatali("Bu evcil hayvanın aynı saatte başka bir randevusu var.");
        }

        
        var randevu = new Randevu
        {
            HizmetId = hizmet.Id,
            VeterinerId = hekim.Id,
            EvcilHayvanId = hayvan.Id,
            BaslangicZamani = baslangic,
            BitisZamani = bitis,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _veritabani.Add(randevu);
        await _veritabani.SaveChangesAsync();

        return RandevuSonucu.BasariylaOlustu(randevu);
    }
}