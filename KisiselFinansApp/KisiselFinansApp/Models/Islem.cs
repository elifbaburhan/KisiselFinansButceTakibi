using System;

namespace KisiselFinansApp.Models
{
    public class Islem
    {
        public int Id { get; set; }
        public int HesapId { get; set; }
        public int KategoriId { get; set; }
        public decimal Tutar { get; set; }
        public string Tur { get; set; } = "Gider";
        public DateTime Tarih { get; set; } = DateTime.Today;
        public string Aciklama { get; set; } = string.Empty;

        public Hesap? Hesap { get; set; }
        public Kategori? Kategori { get; set; }
    }
}