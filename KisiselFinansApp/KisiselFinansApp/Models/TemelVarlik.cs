using System;
using System.Collections.Generic;

namespace KisiselFinansApp.Models
{
    /// <summary>
    /// Veritabanında saklanan tüm varlıkların ortak atası.
    /// Her alt sınıf kendi iş kurallarını <see cref="DogrulamaKurallariniUygula"/> metodunu
    /// ezerek (override) tanımlar; kayıttan önce <see cref="Dogrula"/> çağrılır (çok biçimlilik).
    /// </summary>
    public abstract class TemelVarlik
    {
        public int Id { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        /// <summary>Varlığı doğrular; kural ihlali varsa <see cref="DogrulamaHatasi"/> fırlatır.</summary>
        public void Dogrula()
        {
            var hatalar = new List<string>();
            DogrulamaKurallariniUygula(hatalar);
            if (hatalar.Count > 0)
                throw new DogrulamaHatasi(VarlikAdi, hatalar);
        }

        /// <summary>Kullanıcıya gösterilecek varlık türü adı (ör. "İşlem").</summary>
        public abstract string VarlikAdi { get; }

        protected abstract void DogrulamaKurallariniUygula(List<string> hatalar);

        protected static void ZorunluMetin(List<string> hatalar, string? deger, string alanAdi, int enFazla)
        {
            if (string.IsNullOrWhiteSpace(deger))
                hatalar.Add($"{alanAdi} boş bırakılamaz.");
            else if (deger.Trim().Length > enFazla)
                hatalar.Add($"{alanAdi} en fazla {enFazla} karakter olabilir.");
        }

        protected static void GecerliTur(List<string> hatalar, string? tur)
        {
            if (tur != IslemTuru.Gelir && tur != IslemTuru.Gider)
                hatalar.Add("Tür yalnızca 'Gelir' veya 'Gider' olabilir.");
        }
    }

    /// <summary>Gelir/gider türü sabitleri.</summary>
    public static class IslemTuru
    {
        public const string Gelir = "Gelir";
        public const string Gider = "Gider";
    }

    public enum OdemeYontemi
    {
        Nakit = 1,
        BankaKarti = 2,
        KrediKarti = 3
    }

    /// <summary>Doğrulama kuralları ihlal edildiğinde fırlatılan özel istisna.</summary>
    public sealed class DogrulamaHatasi : Exception
    {
        public IReadOnlyList<string> Hatalar { get; }

        public DogrulamaHatasi(string varlikAdi, IReadOnlyList<string> hatalar)
            : base($"{varlikAdi} kaydedilemedi:{Environment.NewLine}• {string.Join(Environment.NewLine + "• ", hatalar)}")
        {
            Hatalar = hatalar;
        }
    }
}
