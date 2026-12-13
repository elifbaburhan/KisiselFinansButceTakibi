using System;
using System.Collections.Generic;
using KisiselFinansApp.Models;

namespace KisiselFinansApp.Services
{
    public interface IFinansServisi
    {
        void VeritabaniniHazirla();
        List<Kategori> KategorileriGetir(string? turFiltresi = null);
        List<Hesap> HesaplariGetir();
        List<Islem> IslemleriGetir(int? ay = null, int? yil = null);
        List<ButceHedefi> ButceHedefleriniGetir(int ay, int yil);

        void IslemEkle(int hesapId, int kategoriId, string tur, decimal tutar, DateTime tarih, string aciklama);
        void IslemGuncelle(int islemId, int hesapId, int kategoriId, string tur, decimal tutar, DateTime tarih, string aciklama);
        void IslemSil(int islemId);

        void ButceHedefiKaydet(int kategoriId, int ay, int yil, decimal aylikLimit);
        Dictionary<string, (decimal Harcanan, decimal Limit)> AylikButceDurumuGetir(int ay, int yil);
    }
}