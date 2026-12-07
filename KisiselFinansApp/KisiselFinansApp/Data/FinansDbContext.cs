using System;
using System.IO;
using KisiselFinansApp.Models;
using Microsoft.EntityFrameworkCore;

namespace KisiselFinansApp.Data
{
    public class FinansDbContext : DbContext
    {
        public DbSet<Kategori> Kategoriler => Set<Kategori>();
        public DbSet<Hesap> Hesaplar => Set<Hesap>();
        public DbSet<Islem> Islemler => Set<Islem>();
        public DbSet<ButceHedefi> ButceHedefleri => Set<ButceHedefi>();

        public FinansDbContext()
        {
        }

        public FinansDbContext(DbContextOptions<FinansDbContext> options) : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string dbKlasoru = AppContext.BaseDirectory;
                string dbYolu = Path.Combine(dbKlasoru, "finans_takip.db");
                optionsBuilder.UseSqlite($"Data Source={dbYolu}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Islem>()
                .HasOne(i => i.Hesap)
                .WithMany(h => h.Islemler)
                .HasForeignKey(i => i.HesapId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Islem>()
                .HasOne(i => i.Kategori)
                .WithMany(k => k.Islemler)
                .HasForeignKey(i => i.KategoriId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ButceHedefi>()
                .HasOne(b => b.Kategori)
                .WithMany(k => k.ButceHedefleri)
                .HasForeignKey(b => b.KategoriId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Kategori>().HasData(
                new Kategori { Id = 1, Ad = "Maaş", Tur = "Gelir" },
                new Kategori { Id = 2, Ad = "Ek Gelir", Tur = "Gelir" },
                new Kategori { Id = 3, Ad = "Kira", Tur = "Gider" },
                new Kategori { Id = 4, Ad = "Market", Tur = "Gider" },
                new Kategori { Id = 5, Ad = "Ulaşım", Tur = "Gider" },
                new Kategori { Id = 6, Ad = "Fatura", Tur = "Gider" }
            );

            modelBuilder.Entity<Hesap>().HasData(
                new Hesap { Id = 1, Ad = "Nakit", Bakiye = 0m },
                new Hesap { Id = 2, Ad = "Banka Hesabı", Bakiye = 0m }
            );
        }
    }
}