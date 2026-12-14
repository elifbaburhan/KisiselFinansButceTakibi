using System.Collections.Generic;

namespace KisiselFinansApp.Services
{
    public class ButceAnalizRaporu
    {
        public int Ay { get; set; }
        public int Yil { get; set; }
        public decimal ToplamGelir { get; set; }
        public decimal ToplamGider { get; set; }
        public decimal NetDurum => ToplamGelir - ToplamGider;
        public string Kaynak { get; set; } = "Yerel Analiz Motoru";
        public string Ozet { get; set; } = string.Empty;
        public List<string> TasarrufOnerileri { get; set; } = new List<string>();
    }
}