using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using KisiselFinansApp.Models;
using KisiselFinansApp.Models.Raporlar;

namespace KisiselFinansApp.Services.YapayZeka
{
    /// <summary>
    /// Dönem verilerini yapay zeka sağlayıcısına bağlam olarak verir. Sağlayıcılar sırayla denenir;
    /// hiçbiri hazır değilse kural tabanlı yerel analiz döner, uygulama yapay zekasız da çalışır.
    /// </summary>
    public sealed class ButceAnalizServisi : IButceAnalizServisi
    {
        private const string SistemTalimati =
            "Sen bir kişisel finans asistanısın. Yalnızca Türkçe yanıt ver. " +
            "Sana verilen bütçe verilerine dayan; veride olmayan rakam uydurma. " +
            "Tutarları Türk lirası (₺) olarak yaz. Kısa, somut ve uygulanabilir ol. " +
            "Yatırım tavsiyesi verme; hisse, kripto veya belirli finansal ürün önerme.";

        private readonly IRaporServisi _raporServisi;
        private readonly IFinansServisi _finansServisi;
        private readonly IReadOnlyList<IYapayZekaSaglayici> _saglayicilar;

        public ButceAnalizServisi(IRaporServisi raporServisi, IFinansServisi finansServisi, IEnumerable<IYapayZekaSaglayici> saglayicilar)
        {
            _raporServisi = raporServisi ?? throw new ArgumentNullException(nameof(raporServisi));
            _finansServisi = finansServisi ?? throw new ArgumentNullException(nameof(finansServisi));
            _saglayicilar = (saglayicilar ?? throw new ArgumentNullException(nameof(saglayicilar))).ToList();
        }

        public async Task<ButceAnalizRaporu> AylikAnalizVeOneriUretAsync(int ay, int yil, CancellationToken iptal = default)
        {
            var ozet = _raporServisi.AylikOzetHazirla(ay, yil);
            var rapor = YerelAnalizUret(ozet);

            if (ozet.IslemSayisi == 0)
                return rapor;

            string istem =
                VeriBaglami(ozet) + Environment.NewLine +
                "GÖREV: Önce bu ayın bütçesini en fazla 3 cümleyle değerlendir. Sonra '-' ile başlayan " +
                "tam olarak 3 farklı ve somut tasarruf önerisi yaz; aynı öneriyi tekrarlama. " +
                "Limiti aşılan veya %75'i geçen kategorilere özellikle değin.";

            var (yanit, kaynak, hata) = await SaglayiciylaUretAsync(istem, iptal).ConfigureAwait(false);
            if (yanit != null)
            {
                rapor.YapayZekaYorumu = AnalizMetniniToparla(yanit);
                rapor.Kaynak = kaynak!;
            }
            else
            {
                rapor.Uyari = hata;
            }
            return rapor;
        }

        public async Task<AsistanYaniti> SoruSorAsync(string soru, int ay, int yil, CancellationToken iptal = default)
        {
            if (string.IsNullOrWhiteSpace(soru))
                throw new ArgumentException("Lütfen bir soru yazın.", nameof(soru));
            if (soru.Length > 500)
                throw new ArgumentException("Soru en fazla 500 karakter olabilir.", nameof(soru));

            var ozet = _raporServisi.AylikOzetHazirla(ay, yil);
            string istem = VeriBaglami(ozet) + Environment.NewLine +
                           $"KULLANICININ SORUSU: {soru.Trim()}" + Environment.NewLine +
                           "Soruyu yukarıdaki verilere dayanarak kısaca yanıtla. Veri yetmiyorsa bunu açıkça söyle.";

            var (yanit, kaynak, hata) = await SaglayiciylaUretAsync(istem, iptal).ConfigureAwait(false);
            return yanit != null
                ? new AsistanYaniti(yanit, kaynak!)
                : new AsistanYaniti(
                    "Şu anda bir yapay zeka servisine ulaşılamıyor, bu yüzden serbest soruları yanıtlayamıyorum.\n" +
                    $"{hata}\n\nBunun yerine 'Bütçe Analizi' ile kural tabanlı önerileri görebilirsiniz.",
                    "Yerel Analiz Motoru");
        }

        /// <summary>Sağlayıcıları sırayla dener; ilk başarılı yanıtı döndürür.</summary>
        private async Task<(string? Yanit, string? Kaynak, string? Hata)> SaglayiciylaUretAsync(string istem, CancellationToken iptal)
        {
            var hatalar = new List<string>();
            foreach (var saglayici in _saglayicilar)
            {
                iptal.ThrowIfCancellationRequested();
                if (!await saglayici.HazirMiAsync(iptal).ConfigureAwait(false))
                {
                    hatalar.Add($"{saglayici.Ad}: hazır değil");
                    continue;
                }

                try
                {
                    string yanit = await saglayici.YanitUretAsync(SistemTalimati, istem, iptal).ConfigureAwait(false);
                    return (yanit, saglayici.Ad, null);
                }
                catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException
                                               || (ex is TaskCanceledException && !iptal.IsCancellationRequested))
                {
                    hatalar.Add($"{saglayici.Ad}: {ex.Message}");
                }
            }

            return (null, null,
                "Yapay zeka servisine ulaşılamadı (" + string.Join("; ", hatalar) + "). " +
                "Ollama'yı başlatın veya GEMINI_API_KEY ortam değişkenini tanımlayın.");
        }

        /// <summary>
        /// Küçük yerel modeller listeyi tekrar edebildiği için yanıt düzenlenir:
        /// madde dışı paragraflar korunur, maddelerden en fazla 3 benzersiz olanı alınır.
        /// </summary>
        internal static string AnalizMetniniToparla(string metin)
        {
            var paragraflar = new List<string>();
            var maddeler = new List<string>();
            var gorulen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);

            foreach (string hamSatir in metin.Replace("\r\n", "\n").Split('\n'))
            {
                string satir = hamSatir.Trim();
                if (satir.Length == 0) continue;

                bool maddeMi = satir[0] is '-' or '*' or '•' || (char.IsDigit(satir[0]) && satir.Length > 1 && satir[1] is '.' or ')');
                if (maddeMi)
                {
                    string icerik = satir.TrimStart('-', '*', '•', ' ', '.', ')', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Trim();
                    if (maddeler.Count < 3 && icerik.Length > 0 && gorulen.Add(icerik))
                        maddeler.Add("• " + icerik);
                }
                else if (maddeler.Count == 0 && gorulen.Add(satir))
                {
                    paragraflar.Add(satir);
                }
            }

            var sonuc = new List<string>(paragraflar);
            if (maddeler.Count > 0)
            {
                if (sonuc.Count > 0) sonuc.Add(string.Empty);
                sonuc.AddRange(maddeler);
            }
            return sonuc.Count == 0 ? metin.Trim() : string.Join(Environment.NewLine, sonuc);
        }

        /// <summary>Modele bağlam olarak verilecek, yalnızca bu uygulamanın verisinden oluşan özet.</summary>
        private string VeriBaglami(AylikOzetRaporu ozet)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"DÖNEM: {ozet.Ay:00}/{ozet.Yil}");
            sb.AppendLine($"Toplam gelir: {ozet.ToplamGelir:N2} ₺, toplam gider: {ozet.ToplamGider:N2} ₺, net: {ozet.NetBakiye:N2} ₺, tasarruf oranı: %{ozet.TasarrufOrani:0.0}, işlem sayısı: {ozet.IslemSayisi}");
            sb.AppendLine($"Önümüzdeki 3 ayın taksit yükü: {ozet.GelecekTaksitYuku:N2} ₺");

            sb.AppendLine("Kategori bazında giderler:");
            foreach (var k in ozet.KategoriDagilimi)
                sb.AppendLine($"- {k.Kategori}: {k.Tutar:N2} ₺ (%{k.Pay:0})");

            if (ozet.ButceDurumu.Count > 0)
            {
                sb.AppendLine("Bütçe limitleri:");
                foreach (var b in ozet.ButceDurumu)
                    sb.AppendLine($"- {b.Kategori}: {b.Harcanan:N2} / {b.Limit:N2} ₺ (%{b.KullanimYuzdesi:0}, {b.Seviye})");
            }

            sb.AppendLine("Son 6 ay (gelir / gider):");
            foreach (var t in ozet.AylikTrend)
                sb.AppendLine($"- {t.Donem}: {t.Gelir:N2} / {t.Gider:N2} ₺");

            var bas = new DateTime(ozet.Yil, ozet.Ay, 1);
            var enBuyukler = _finansServisi.IslemleriGetir(bas, bas.AddMonths(1).AddDays(-1))
                .Where(i => i.Tur == IslemTuru.Gider)
                .OrderByDescending(i => i.Tutar)
                .Take(8)
                .ToList();
            if (enBuyukler.Count > 0)
            {
                sb.AppendLine("Ayın en büyük giderleri:");
                foreach (var i in enBuyukler)
                    sb.AppendLine($"- {i.Tarih:dd.MM} {i.Kategori} {i.Tutar:N2} ₺" +
                                  (i.TaksitliMi ? $" ({i.TaksitSayisi} taksit)" : string.Empty) +
                                  (string.IsNullOrWhiteSpace(i.Aciklama) ? string.Empty : $" — {i.Aciklama}"));
            }

            sb.AppendLine("Hesap bakiyeleri:");
            foreach (var h in _finansServisi.HesaplariGetir())
                sb.AppendLine($"- {h.Hesap}: {h.Bakiye:N2} ₺");

            return sb.ToString();
        }

        /// <summary>Yapay zeka olmadan, sabit kurallarla öneri üretir.</summary>
        private static ButceAnalizRaporu YerelAnalizUret(AylikOzetRaporu ozet)
        {
            var oneriler = new List<string>();
            decimal net = ozet.NetBakiye;

            if (ozet.IslemSayisi == 0)
            {
                oneriler.Add("Bu dönem için henüz işlem kaydı yok. Gelir ve giderlerinizi ekleyerek bütçe takibine başlayabilirsiniz.");
            }
            else
            {
                if (ozet.ToplamGelir > 0)
                {
                    decimal giderOrani = ozet.ToplamGider / ozet.ToplamGelir * 100m;
                    if (giderOrani > 80m)
                        oneriler.Add($"Giderleriniz gelirinizin %{giderOrani:0.0}'ine ulaştı. İsteğe bağlı harcamaları %10–15 azaltarak tasarruf payı açabilirsiniz.");
                    else if (net > 0)
                        oneriler.Add($"Bu ay {net:N2} ₺ artı bakiye oluştu. Fazlanın en az %30'unu bir kumbaraya ayırabilirsiniz.");
                }
                else if (ozet.ToplamGider > 0)
                {
                    oneriler.Add("Bu dönem gelir kaydı yok; giderlerin hesap bakiyesine etkisini düzenli kontrol edin.");
                }

                foreach (var b in ozet.ButceDurumu.Where(b => b.Limit > 0))
                {
                    if (b.Harcanan > b.Limit)
                        oneriler.Add($"'{b.Kategori}' limitini {b.Harcanan - b.Limit:N2} ₺ aştınız (%{b.KullanimYuzdesi:0}). Bu kategorideki harcamaları durdurun veya limiti gözden geçirin.");
                    else if (b.KullanimYuzdesi >= 75)
                        oneriler.Add($"'{b.Kategori}' bütçesinin %{b.KullanimYuzdesi:0}'i kullanıldı; ay sonuna {b.Kalan:N2} ₺ kaldı.");
                }

                if (ozet.GelecekTaksitYuku > 0 && ozet.ToplamGelir > 0 && ozet.GelecekTaksitYuku / 3 > ozet.ToplamGelir * 0.2m)
                    oneriler.Add($"Önümüzdeki 3 ayda {ozet.GelecekTaksitYuku:N2} ₺ taksit ödemeniz var; aylık gelirinizin %20'sini aşıyor. Yeni taksitli alışverişten kaçının.");

                if (oneriler.Count == 0)
                    oneriler.Add("Tüm kategorilerde limitlerinizin içindesiniz. Düzenli kayıtla bu dengeyi koruyabilirsiniz.");
            }

            return new ButceAnalizRaporu
            {
                Ay = ozet.Ay,
                Yil = ozet.Yil,
                ToplamGelir = ozet.ToplamGelir,
                ToplamGider = ozet.ToplamGider,
                Ozet = $"{ozet.Ay:00}/{ozet.Yil} — Gelir: {ozet.ToplamGelir:N2} ₺ | Gider: {ozet.ToplamGider:N2} ₺ | Net: {net:N2} ₺ ({ozet.IslemSayisi} işlem)",
                TasarrufOnerileri = oneriler
            };
        }
    }
}
