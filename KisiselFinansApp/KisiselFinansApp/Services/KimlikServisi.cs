using System;
using System.Linq;
using System.Security.Cryptography;
using KisiselFinansApp.Data;
using KisiselFinansApp.Models;

namespace KisiselFinansApp.Services
{
    /// <summary>Uygulama giriş şifresinin oluşturulması ve doğrulanması.</summary>
    public interface IKimlikServisi
    {
        /// <summary>Kayıtlı kullanıcının adı; henüz şifre oluşturulmadıysa null.</summary>
        string? KullaniciAdiGetir();
        void SifreOlustur(string ad, string sifre);
        bool Dogrula(string sifre);
        void SifreDegistir(string eskiSifre, string yeniSifre);
    }

    /// <summary>
    /// Şifre hiçbir zaman düz metin saklanmaz: rastgele tuz + PBKDF2 (SHA-256) özeti veritabanına yazılır.
    /// </summary>
    public sealed class KimlikServisi : IKimlikServisi
    {
        public const int EnKisaSifre = 6;
        private const int TuzUzunlugu = 16;
        private const int OzetUzunlugu = 32;
        private const int TekrarSayisi = 600_000;

        private readonly Func<FinansDbContext> _baglamFabrikasi;

        public KimlikServisi() : this(() => new FinansDbContext())
        {
        }

        public KimlikServisi(Func<FinansDbContext> baglamFabrikasi)
        {
            _baglamFabrikasi = baglamFabrikasi ?? throw new ArgumentNullException(nameof(baglamFabrikasi));
        }

        public string? KullaniciAdiGetir()
        {
            using var db = _baglamFabrikasi();
            return db.Kullanicilar.OrderBy(k => k.Id).Select(k => k.Ad).FirstOrDefault();
        }

        public void SifreOlustur(string ad, string sifre)
        {
            using var db = _baglamFabrikasi();
            if (db.Kullanicilar.Any())
                throw new InvalidOperationException("Giriş şifresi zaten oluşturulmuş.");

            var kullanici = new Kullanici { Ad = (ad ?? string.Empty).Trim() };
            SifreAta(kullanici, sifre);
            db.Kullanicilar.Add(kullanici);
            db.SaveChanges();
        }

        public bool Dogrula(string sifre)
        {
            using var db = _baglamFabrikasi();
            var kullanici = db.Kullanicilar.OrderBy(k => k.Id).FirstOrDefault();
            return kullanici != null && Eslesiyor(kullanici, sifre);
        }

        public void SifreDegistir(string eskiSifre, string yeniSifre)
        {
            using var db = _baglamFabrikasi();
            var kullanici = db.Kullanicilar.OrderBy(k => k.Id).FirstOrDefault()
                            ?? throw new InvalidOperationException("Henüz bir giriş şifresi oluşturulmamış.");
            if (!Eslesiyor(kullanici, eskiSifre))
                throw new InvalidOperationException("Mevcut şifre yanlış.");
            SifreAta(kullanici, yeniSifre);
            db.SaveChanges();
        }

        private static void SifreAta(Kullanici kullanici, string sifre)
        {
            if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < EnKisaSifre)
                throw new InvalidOperationException($"Şifre en az {EnKisaSifre} karakter olmalıdır.");
            kullanici.SifreTuzu = RandomNumberGenerator.GetBytes(TuzUzunlugu);
            kullanici.TekrarSayisi = TekrarSayisi;
            kullanici.SifreOzeti = Ozetle(sifre, kullanici.SifreTuzu, TekrarSayisi);
        }

        private static bool Eslesiyor(Kullanici kullanici, string sifre) =>
            CryptographicOperations.FixedTimeEquals(
                Ozetle(sifre ?? string.Empty, kullanici.SifreTuzu, kullanici.TekrarSayisi), kullanici.SifreOzeti);

        private static byte[] Ozetle(string sifre, byte[] tuz, int tekrar) =>
            Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, tekrar, HashAlgorithmName.SHA256, OzetUzunlugu);
    }
}
