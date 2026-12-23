using System;
using System.IO;
using System.Linq;
using KisiselFinansApp.Models;
using Microsoft.EntityFrameworkCore;

namespace KisiselFinansApp.Data
{
    /// <summary>
    /// SQLite veritabanı bağlamı. Tablolar: Kategoriler, Hesaplar, Islemler, ButceHedefleri,
    /// TekrarlayanIslemler, Kumbaralar, Kullanicilar.
    /// </summary>
    public class FinansDbContext : DbContext
    {
        /// <summary>Veritabanı dosyasının yolunu değiştirmek için kullanılabilecek ortam değişkeni.</summary>
        public const string DbYoluOrtamDegiskeni = "FINANS_DB_YOLU";

        public DbSet<Kategori> Kategoriler => Set<Kategori>();
        public DbSet<Hesap> Hesaplar => Set<Hesap>();
        public DbSet<Islem> Islemler => Set<Islem>();
        public DbSet<ButceHedefi> ButceHedefleri => Set<ButceHedefi>();
        public DbSet<TekrarlayanIslem> TekrarlayanIslemler => Set<TekrarlayanIslem>();
        public DbSet<BirikimKumbarasi> Kumbaralar => Set<BirikimKumbarasi>();
        public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

        public FinansDbContext()
        {
        }

        public FinansDbContext(DbContextOptions<FinansDbContext> options) : base(options)
        {
        }

        public static string VarsayilanDbYolu =>
            Environment.GetEnvironmentVariable(DbYoluOrtamDegiskeni) is { Length: > 0 } yol
                ? yol
                : Path.Combine(AppContext.BaseDirectory, "finans.db");

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseSqlite($"Data Source={VarsayilanDbYolu}");
        }

        /// <summary>Kaydetmeden önce eklenen/değişen tüm varlıkları doğrular.</summary>
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            var degisenler = ChangeTracker.Entries<TemelVarlik>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
                .Select(e => e.Entity);

            foreach (var varlik in degisenler)
                varlik.Dogrula();

            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Kategori>(e =>
            {
                e.Property(k => k.Ad).HasMaxLength(50).IsRequired();
                e.Property(k => k.Tur).HasMaxLength(10).IsRequired();
                e.HasIndex(k => new { k.Ad, k.Tur }).IsUnique();
            });

            modelBuilder.Entity<Hesap>(e =>
            {
                e.Property(h => h.Ad).HasMaxLength(50).IsRequired();
                e.Property(h => h.Banka).HasMaxLength(50).IsRequired();
                e.Property(h => h.Tip).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(h => h.Ad).IsUnique();
            });

            modelBuilder.Entity<Islem>(e =>
            {
                e.Property(i => i.Tur).HasMaxLength(10).IsRequired();
                e.Property(i => i.Aciklama).HasMaxLength(250);
                e.Property(i => i.OdemeYontemi).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(i => i.Tarih);

                e.HasOne(i => i.Hesap).WithMany(h => h.Islemler)
                    .HasForeignKey(i => i.HesapId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(i => i.Kategori).WithMany(k => k.Islemler)
                    .HasForeignKey(i => i.KategoriId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(i => i.TekrarlayanIslem).WithMany(t => t.OlusturulanIslemler)
                    .HasForeignKey(i => i.TekrarlayanIslemId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ButceHedefi>(e =>
            {
                e.HasOne(b => b.Kategori).WithMany(k => k.ButceHedefleri)
                    .HasForeignKey(b => b.KategoriId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(b => new { b.KategoriId, b.Yil, b.Ay }).IsUnique();
            });

            modelBuilder.Entity<TekrarlayanIslem>(e =>
            {
                e.ToTable("TekrarlayanIslemler");
                e.Property(t => t.Baslik).HasMaxLength(60).IsRequired();
                e.Property(t => t.Tur).HasMaxLength(10).IsRequired();
                e.Property(t => t.OdemeYontemi).HasConversion<string>().HasMaxLength(20);
                e.HasOne(t => t.Kategori).WithMany()
                    .HasForeignKey(t => t.KategoriId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(t => t.Hesap).WithMany()
                    .HasForeignKey(t => t.HesapId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BirikimKumbarasi>(e =>
            {
                e.ToTable("Kumbaralar");
                e.Property(k => k.Ad).HasMaxLength(50).IsRequired();
                e.HasIndex(k => k.Ad).IsUnique();
            });

            modelBuilder.Entity<Kullanici>(e =>
            {
                e.ToTable("Kullanicilar");
                e.Property(k => k.Ad).HasMaxLength(50).IsRequired();
            });

            BaslangicVerileriniEkle(modelBuilder);
        }

        private static void BaslangicVerileriniEkle(ModelBuilder modelBuilder)
        {
            var t = new DateTime(2026, 12, 1);

            modelBuilder.Entity<Kategori>().HasData(
                new Kategori { Id = 1, Ad = "Kira / Faturalar", Tur = IslemTuru.Gider, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 2, Ad = "Market / Gıda", Tur = IslemTuru.Gider, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 3, Ad = "Ulaşım", Tur = IslemTuru.Gider, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 4, Ad = "Eğitim / Kitap", Tur = IslemTuru.Gider, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 5, Ad = "Sosyal / Kafe", Tur = IslemTuru.Gider, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 6, Ad = "Sağlık", Tur = IslemTuru.Gider, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 7, Ad = "Maaş", Tur = IslemTuru.Gelir, VarsayilanMi = true, OlusturmaTarihi = t },
                new Kategori { Id = 8, Ad = "Ek Gelir", Tur = IslemTuru.Gelir, VarsayilanMi = true, OlusturmaTarihi = t });

            modelBuilder.Entity<Hesap>().HasData(
                new Hesap { Id = 1, Ad = "Nakit", Tip = HesapTipi.Nakit, AcilisBakiyesi = 2500m, OlusturmaTarihi = t },
                new Hesap { Id = 2, Ad = "Vadesiz Hesap", AcilisBakiyesi = 18500m, OlusturmaTarihi = t },
                new Hesap { Id = 3, Ad = "Kredi Kartı", Tip = HesapTipi.KrediKarti, AcilisBakiyesi = 0m, OlusturmaTarihi = t },
                new Hesap { Id = 4, Ad = "Birikim Hesabı", Tip = HesapTipi.Birikim, AcilisBakiyesi = 35000m, OlusturmaTarihi = t });

            modelBuilder.Entity<TekrarlayanIslem>().HasData(
                new TekrarlayanIslem { Id = 1, Baslik = "Aylık Maaş", Tur = IslemTuru.Gelir, KategoriId = 7, HesapId = 2, OdemeYontemi = OdemeYontemi.BankaKarti, Tutar = 45000m, AyinGunu = 15, OlusturmaTarihi = t },
                new TekrarlayanIslem { Id = 2, Baslik = "İnternet & Abonelik", Tur = IslemTuru.Gider, KategoriId = 1, HesapId = 2, OdemeYontemi = OdemeYontemi.BankaKarti, Tutar = 950m, AyinGunu = 10, OlusturmaTarihi = t });

            modelBuilder.Entity<BirikimKumbarasi>().HasData(
                new BirikimKumbarasi { Id = 1, Ad = "Acil Durum Fonu", MevcutTutar = 22000m, HedefTutar = 50000m, OlusturmaTarihi = t },
                new BirikimKumbarasi { Id = 2, Ad = "Bilgisayar / Ekipman", MevcutTutar = 14500m, HedefTutar = 40000m, OlusturmaTarihi = t },
                new BirikimKumbarasi { Id = 3, Ad = "Tatil Kumbarası", MevcutTutar = 6000m, HedefTutar = 20000m, OlusturmaTarihi = t });

            modelBuilder.Entity<ButceHedefi>().HasData(
                new ButceHedefi { Id = 1, KategoriId = 5, Ay = 1, Yil = 2026, AylikLimit = 2500m, OlusturmaTarihi = t },
                new ButceHedefi { Id = 2, KategoriId = 2, Ay = 1, Yil = 2026, AylikLimit = 8000m, OlusturmaTarihi = t },
                new ButceHedefi { Id = 3, KategoriId = 3, Ay = 1, Yil = 2026, AylikLimit = 3000m, OlusturmaTarihi = t });
        }
    }
}
