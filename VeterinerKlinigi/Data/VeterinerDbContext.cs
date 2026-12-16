using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class VeterinerDbContext : IdentityDbContext<Kullanici>
{
    public VeterinerDbContext(DbContextOptions<VeterinerDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        
        base.OnModelCreating(modelBuilder);

    
        modelBuilder.Entity<Kullanici>().ToTable("Kullanicilar");
        modelBuilder.Entity<IdentityRole>().ToTable("Roller");
        modelBuilder.Entity<IdentityUserRole<string>>().ToTable("KullaniciRolleri");
        modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("KullaniciIddialari");
        modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("KullaniciGirisleri");
        modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("RolIddialari");
        modelBuilder.Entity<IdentityUserToken<string>>().ToTable("KullaniciJetonlari");

        modelBuilder.Entity<VeterinerHizmet>()
            .HasIndex(eslesme => new { eslesme.VeterinerId, eslesme.HizmetId })
            .IsUnique();

      
        modelBuilder.Entity<Randevu>()
            .HasOne(randevu => randevu.Hizmet).WithMany().HasForeignKey(randevu => randevu.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(randevu => randevu.Veteriner).WithMany().HasForeignKey(randevu => randevu.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(randevu => randevu.EvcilHayvan).WithMany().HasForeignKey(randevu => randevu.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

      
        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(evcilHayvan => evcilHayvan.Sahip).WithMany().HasForeignKey(evcilHayvan => evcilHayvan.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

       
        modelBuilder.Entity<Veteriner>()
            .HasOne(veteriner => veteriner.Hesap).WithMany().HasForeignKey(veteriner => veteriner.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}