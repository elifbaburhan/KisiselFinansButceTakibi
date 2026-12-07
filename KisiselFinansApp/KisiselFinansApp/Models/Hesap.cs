using System.Collections.Generic;

namespace KisiselFinansApp.Models
{
    public class Hesap
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public decimal Bakiye { get; set; }

        public ICollection<Islem> Islemler { get; set; } = new List<Islem>();

        public override string ToString() => $"{Ad} ({Bakiye:N2} TL)";
    }
}