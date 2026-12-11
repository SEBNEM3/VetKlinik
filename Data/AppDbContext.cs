using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Veritabanı bağlamı (Code First). IdentityDbContext'ten türediği için
/// AspNetUsers, AspNetRoles vb. Identity tabloları da burada oluşur.
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // Identity tabloları için şart

        // Veteriner <-> Hizmet (çoka-çok)
        b.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Veteriner <-> UzmanlikAlani (çoka-çok)
        b.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        // Veteriner -> Kullanıcı hesabı (opsiyonel, 1-1)
        b.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);
        b.Entity<Veteriner>().HasIndex(v => v.KullaniciId).IsUnique();

        // Veteriner -> Müsaitlik saatleri (hekim silinirse saatleri de silinir)
        b.Entity<MusaitlikSaati>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.MusaitlikSaatleri)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Üye -> Evcil hayvanlar
        b.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Evcil hayvan -> Aşı kayıtları
        b.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(h => h.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevu ilişkileri: Restrict => randevusu olan hayvan/hekim/hizmet silinemez (geçmiş korunur)
        b.Entity<Randevu>(e =>
        {
            e.HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Hizmet).WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

            // Durum veritabanında okunabilir metin olarak tutulur ("Bekliyor", "Onaylandi"...)
            e.Property(r => r.Durum).HasConversion<string>().HasMaxLength(20);

            // Çakışma sorgusu hızlı çalışsın diye indeks
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
        });

        b.Entity<Hizmet>().HasIndex(h => h.Ad).IsUnique();
        b.Entity<UzmanlikAlani>().HasIndex(u => u.Ad).IsUnique();
    }
}
