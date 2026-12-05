using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Her satır veritabanında bir tablo demek
    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<Uzmanlik> Uzmanliklar { get; set; }
    public DbSet<Musaitlik> Musaitlikler { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
    public DbSet<Randevu> Randevular { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Üyelik (Identity) tablolarının ayarları için bu satır şart
        base.OnModelCreating(builder);

        // Randevusu olan bir hizmet, veteriner ya da hayvan silinemesin,
        // yoksa geçmiş randevu kayıtları da kaybolur.
        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        // Evcil hayvan bir üyeye (sahibine) bağlı
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany()
            .HasForeignKey(e => e.SahipId);
    }
}