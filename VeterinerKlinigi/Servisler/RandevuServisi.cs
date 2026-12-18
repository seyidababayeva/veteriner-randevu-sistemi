using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtolar;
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

   
    public IQueryable<Randevu> ErisilebilirRandevular(KullaniciBilgisi kullanici)
    {
        IQueryable<Randevu> sorgu = _veritabani.Randevular
            .Include(randevuKaydi => randevuKaydi.Hizmet)
            .Include(randevuKaydi => randevuKaydi.Veteriner)
            .Include(randevuKaydi => randevuKaydi.EvcilHayvan)
                .ThenInclude(hayvanKaydi => hayvanKaydi!.Sahip);

        if (kullanici.AdminMi) return sorgu;

        string kullaniciId = kullanici.Id;

        if (kullanici.VeterinerMi)
        {
            return sorgu.Where(randevuKaydi => randevuKaydi.Veteriner!.KullaniciId == kullaniciId);
        }

        return sorgu.Where(randevuKaydi => randevuKaydi.EvcilHayvan!.SahipId == kullaniciId);
    }

    public static RandevuDto DtoyaCevir(Randevu randevuKaydi)
    {
        return new RandevuDto
        {
            Id = randevuKaydi.Id,
            BaslangicZamani = randevuKaydi.BaslangicZamani,
            BitisZamani = randevuKaydi.BitisZamani,
            HizmetAdi = randevuKaydi.Hizmet?.Ad ?? "",
            VeterinerAdSoyad = randevuKaydi.Veteriner?.AdSoyad ?? "",
            EvcilHayvanAdi = randevuKaydi.EvcilHayvan?.Ad ?? "",
            Ucret = randevuKaydi.Ucret,
            Durum = RandevuDurumuYardimcisi.Metin(randevuKaydi.Durum),
            RedNedeni = randevuKaydi.RedNedeni,
            MuayeneNotu = randevuKaydi.MuayeneNotu
        };
    }

    // ---- Randevu oluşturma ----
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

        var baslangic = KesinBaslangicZamani(istek.BaslangicZamani);

        string? hata = await ZamanKurallariniDenetleAsync(hizmet, hekim, hayvan, baslangic, haricRandevuId: null);
        if (hata != null) return RandevuSonucu.Hatali(hata);

        var randevu = new Randevu
        {
            HizmetId = hizmet.Id,
            VeterinerId = hekim.Id,
            EvcilHayvanId = hayvan.Id,
            BaslangicZamani = baslangic,
            BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _veritabani.Add(randevu);
        await _veritabani.SaveChangesAsync();

        return RandevuSonucu.BasariylaOlustu(randevu);
    }

    
    public async Task<RandevuSonucu> RandevuZamaniniGuncelleAsync(
        int randevuId, DateTime yeniBaslangicZamani, KullaniciBilgisi kullanici)
    {
        var randevu = await ErisilebilirRandevular(kullanici)
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == randevuId);
        if (randevu == null) return RandevuSonucu.Hatali("Randevu bulunamadı.");

        if (kullanici.VeterinerMi && !kullanici.AdminMi)
        {
            return RandevuSonucu.Hatali("Veteriner hekim randevu zamanını değiştiremez.");
        }

        bool degistirilebilirMi = kullanici.AdminMi
            ? randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi
            : randevu.Durum == RandevuDurumu.Bekliyor;
        if (!degistirilebilirMi)
        {
            return RandevuSonucu.Hatali("Bu randevu şu anki durumunda değiştirilemez.");
        }

        var hizmet = await _veritabani.Hizmetler
            .Include(hizmetKaydi => hizmetKaydi.Klinik)
            .FirstAsync(hizmetKaydi => hizmetKaydi.Id == randevu.HizmetId);
        var hekim = await _veritabani.Veterinerler.FirstAsync(veterinerKaydi => veterinerKaydi.Id == randevu.VeterinerId);
        var hayvan = await _veritabani.EvcilHayvanlar.FirstAsync(hayvanKaydi => hayvanKaydi.Id == randevu.EvcilHayvanId);

        var baslangic = KesinBaslangicZamani(yeniBaslangicZamani);

        string? hata = await ZamanKurallariniDenetleAsync(hizmet, hekim, hayvan, baslangic, haricRandevuId: randevu.Id);
        if (hata != null) return RandevuSonucu.Hatali(hata);

        randevu.BaslangicZamani = baslangic;
        randevu.BitisZamani = baslangic.AddMinutes(hizmet.SureDakika);
        randevu.Durum = RandevuDurumu.Bekliyor;
        randevu.RedNedeni = null;
        await _veritabani.SaveChangesAsync();

        return RandevuSonucu.BasariylaOlustu(randevu);
    }

    // ---- Randevu silme / iptal ----
    public async Task<RandevuSonucu> RandevuSilAsync(int randevuId, KullaniciBilgisi kullanici)
    {
        var randevu = await ErisilebilirRandevular(kullanici)
            .FirstOrDefaultAsync(randevuKaydi => randevuKaydi.Id == randevuId);
        if (randevu == null) return RandevuSonucu.Hatali("Randevu bulunamadı.");

        if (!kullanici.AdminMi)
        {
            if (kullanici.VeterinerMi)
            {
                return RandevuSonucu.Hatali("Veteriner hekim randevu silemez; isterse reddedebilir.");
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuSonucu.Hatali("Sadece onay bekleyen randevu iptal edilebilir.");
            }
        }

        _veritabani.Randevular.Remove(randevu);
        await _veritabani.SaveChangesAsync();

        return RandevuSonucu.BasariylaOlustu(randevu);
    }

    private static DateTime KesinBaslangicZamani(DateTime istenen)
    {
        return new DateTime(istenen.Year, istenen.Month, istenen.Day, istenen.Hour, istenen.Minute, 0);
    }

   
    private async Task<string?> ZamanKurallariniDenetleAsync(
        Hizmet hizmet, Veteriner hekim, EvcilHayvan hayvan, DateTime baslangic, int? haricRandevuId)
    {
        bool hekimHizmetiVeriyor = hekim.KlinikId == hizmet.KlinikId &&
            await _veritabani.VeterinerHizmetleri.AnyAsync(eslesme =>
                eslesme.VeterinerId == hekim.Id && eslesme.HizmetId == hizmet.Id);
        if (!hekimHizmetiVeriyor)
        {
            return "Seçilen veteriner hekim bu hizmeti vermiyor.";
        }

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= DateTime.Now)
        {
            return "Geçmiş bir zamana randevu alınamaz.";
        }

        var klinik = hizmet.Klinik!;
        var baslangicSaati = TimeOnly.FromDateTime(baslangic);
        var bitisSaati = TimeOnly.FromDateTime(bitis);

        if (bitis.Date != baslangic.Date ||
            baslangicSaati < klinik.AcilisSaati ||
            bitisSaati > klinik.KapanisSaati)
        {
            return $"Randevu kliniğin çalışma saatleri ({klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}) " +
                   $"içinde bitmelidir. Bu hizmet {hizmet.SureDakika} dakika sürüyor.";
        }

        var gunAraliklari = await _veritabani.CalismaSaatleri
            .Where(calismaSaati => calismaSaati.VeterinerId == hekim.Id && calismaSaati.Gun == baslangic.DayOfWeek)
            .ToListAsync();

        bool musaitlikIcinde = gunAraliklari.Any(aralik =>
            baslangicSaati >= aralik.BaslangicSaati && bitisSaati <= aralik.BitisSaati);
        if (!musaitlikIcinde)
        {
            return $"Veteriner hekim bu gün ve saatte müsait değil. Randevu {baslangicSaati:HH\\:mm}-{bitisSaati:HH\\:mm} " +
                   "arasında sürecek ve hekimin tanımlı çalışma saatlerinin içinde kalmalı.";
        }

        bool hekimMesgulMu = await _veritabani.Randevular.AnyAsync(randevu =>
            randevu.Id != haricRandevuId &&
            randevu.VeterinerId == hekim.Id &&
            randevu.Durum != RandevuDurumu.Reddedildi &&
            baslangic < randevu.BitisZamani &&
            bitis > randevu.BaslangicZamani);
        if (hekimMesgulMu)
        {
            return "Bu saatte veteriner hekimin başka bir randevusu var.";
        }

        bool hayvanMesgulMu = await _veritabani.Randevular.AnyAsync(randevu =>
            randevu.Id != haricRandevuId &&
            randevu.EvcilHayvanId == hayvan.Id &&
            randevu.Durum != RandevuDurumu.Reddedildi &&
            baslangic < randevu.BitisZamani &&
            bitis > randevu.BaslangicZamani);
        if (hayvanMesgulMu)
        {
            return "Bu evcil hayvanın aynı saatte başka bir randevusu var.";
        }

        return null;
    }
}