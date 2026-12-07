using System.Collections.Generic;

namespace KisiselFinansApp.Models
{
    public class Kategori
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = "Gider";

        public ICollection<Islem> Islemler { get; set; } = new List<Islem>();
        public ICollection<ButceHedefi> ButceHedefleri { get; set; } = new List<ButceHedefi>();

        public override string ToString() => $"{Ad} ({Tur})";
    }
}