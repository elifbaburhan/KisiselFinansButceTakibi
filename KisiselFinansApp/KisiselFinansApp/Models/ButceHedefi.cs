namespace KisiselFinansApp.Models
{
    public class ButceHedefi
    {
        public int Id { get; set; }
        public int KategoriId { get; set; }
        public int Ay { get; set; }
        public int Yil { get; set; }
        public decimal AylikLimit { get; set; }

        public Kategori? Kategori { get; set; }
    }
}