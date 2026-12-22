using System.Collections.Generic;

namespace KisiselFinansApp.Services.YapayZeka
{
    public class ButceAnalizRaporu
    {
        public int Ay { get; set; }
        public int Yil { get; set; }
        public decimal ToplamGelir { get; set; }
        public decimal ToplamGider { get; set; }
        public decimal NetDurum => ToplamGelir - ToplamGider;

        /// <summary>Yorumu üreten kaynak: yapay zeka sağlayıcısının adı veya "Yerel Analiz Motoru".</summary>
        public string Kaynak { get; set; } = "Yerel Analiz Motoru";

        public string Ozet { get; set; } = string.Empty;

        /// <summary>Kural tabanlı (yapay zekadan bağımsız) öneriler.</summary>
        public List<string> TasarrufOnerileri { get; set; } = new();

        /// <summary>Yapay zeka sağlayıcısının ürettiği yorum; sağlayıcı yoksa boştur.</summary>
        public string? YapayZekaYorumu { get; set; }

        /// <summary>Yapay zekaya ulaşılamadıysa nedeni.</summary>
        public string? Uyari { get; set; }
    }
}
