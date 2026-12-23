using System;
using System.Collections.Generic;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;

namespace KisiselFinansApp.Services
{
    /// <summary>Kategori, hesap, işlem, bütçe, sabit işlem ve kumbara kayıtlarının yönetimi (CRUD).</summary>
    public interface IFinansServisi
    {
        void VeritabaniniHazirla();

        List<Kategori> KategorileriGetir(string? tur = null);
        Kategori KategoriEkle(string ad, string tur);

        List<HesapOzeti> HesaplariGetir();
        Hesap HesapGetir(int id);
        void HesapKaydet(Hesap hesap);
        void HesapSil(int id);

        List<IslemSatiri> IslemleriGetir(DateTime? baslangic = null, DateTime? bitis = null, int? hesapId = null);
        Islem IslemGetir(int id);
        Islem? SonIslemiGetir();
        int IslemEkle(Islem islem);
        void IslemGuncelle(Islem islem);
        void IslemSil(int id);

        void LimitKaydet(int kategoriId, int ay, int yil, decimal aylikLimit);

        List<SabitSatiri> SabitleriGetir();
        void SabitEkle(TekrarlayanIslem sabit);
        int TekrarlayanlariOlustur(int ay, int yil);

        List<BirikimKumbarasi> KumbaralariGetir();
        void KumbaraEkleVeyaParaEkle(string ad, decimal hedefTutar, decimal eklenecekTutar);

        int JsonIceAktar(string dosyaYolu);
    }
}
