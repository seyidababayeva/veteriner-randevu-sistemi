using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class VeterinerDbContext : DbContext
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

        // Aynı veteriner aynı hizmete iki kez eklenemesin
        modelBuilder.Entity<VeterinerHizmet>().HasIndex(vh => new { vh.VeterinerId, vh.HizmetId }).IsUnique();

        // Randevusu olan hizmet/veteriner/hayvan silinirse randevu geçmişi kaybolmasın
        modelBuilder.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany().HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany().HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan).WithMany().HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
    }
}