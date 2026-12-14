using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace KisiselFinansApp.Services
{
    public class ButceAnalizServisi : IButceAnalizServisi, IDisposable
    {
        private readonly IFinansServisi _finansServisi;
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;

        public ButceAnalizServisi(IFinansServisi finansServisi, HttpClient? httpClient = null)
        {
            _finansServisi = finansServisi ?? throw new ArgumentNullException(nameof(finansServisi));
            if (httpClient != null)
            {
                _httpClient = httpClient;
                _ownsHttpClient = false;
            }
            else
            {
                _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                _ownsHttpClient = true;
            }
        }

        public async Task<ButceAnalizRaporu> AylikAnalizVeOneriUretAsync(
            int ay,
            int yil,
            CancellationToken cancellationToken = default)
        {
            if (ay < 1 || ay > 12)
                throw new ArgumentOutOfRangeException(nameof(ay), "Ay değeri 1 ile 12 arasında olmalıdır.");

            var islemler = _finansServisi.IslemleriGetir(ay, yil);
            var butceDurumu = _finansServisi.AylikButceDurumuGetir(ay, yil);

            decimal toplamGelir = islemler
                .Where(i => i.Tur == "Gelir")
                .Sum(i => i.Tutar);

            decimal toplamGider = islemler
                .Where(i => i.Tur == "Gider")
                .Sum(i => i.Tutar);

            var rapor = YerelAnalizUret(ay, yil, toplamGelir, toplamGider, islemler.Count, butceDurumu);

            // İsteğe bağlı dış AI entegrasyonu: anahtar ortam değişkeninden okunur (asla kaynak koda gömülmez)
            string? apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                try
                {
                    string? aiMetni = await DisAiOnerisiAlAsync(apiKey, rapor, butceDurumu, cancellationToken);
                    if (!string.IsNullOrWhiteSpace(aiMetni))
                    {
                        rapor.Kaynak = "Yapay Zeka Servisi (Gemini)";
                        rapor.TasarrufOnerileri.Insert(0, $"[AI Önerisi] {aiMetni.Trim()}");
                    }
                }
                catch
                {
                    // Ağ veya API hatasında yerel analiz raporu kesintisiz şekilde korunur
                    rapor.Kaynak = "Yerel Analiz Motoru (Çevrimdışı/Yedek)";
                }
            }

            return rapor;
        }

        private static ButceAnalizRaporu YerelAnalizUret(
            int ay,
            int yil,
            decimal toplamGelir,
            decimal toplamGider,
            int islemSayisi,
            Dictionary<string, (decimal Harcanan, decimal Limit)> butceDurumu)
        {
            var oneriler = new List<string>();
            decimal net = toplamGelir - toplamGider;

            if (islemSayisi == 0)
            {
                oneriler.Add("Bu dönem için henüz işlem kaydı bulunmuyor. Gelir ve giderlerinizi ekleyerek aylık bütçe takibine başlayabilirsiniz.");
            }
            else
            {
                if (toplamGelir > 0)
                {
                    decimal giderOrani = (toplamGider / toplamGelir) * 100m;
                    if (giderOrani > 80m)
                        oneriler.Add($"Giderleriniz gelirinizin %{giderOrani:0.0}'ine ulaştı. İsteğe bağlı harcamaları aylık %10–15 azaltarak tasarruf payı açabilirsiniz.");
                    else if (net > 0)
                        oneriler.Add($"Bu ay {net:N2} TL net artı bakiye oluşturdunuz. Fazlanın en az %30'unu acil durum veya birikim hedefine ayırabilirsiniz.");
                }
                else if (toplamGider > 0)
                {
                    oneriler.Add("Bu dönem gelir kaydı görünmüyor; giderlerin hesap bakiyesine etkisini düzenli kontrol edin.");
                }

                foreach (var kvp in butceDurumu)
                {
                    string kategori = kvp.Key;
                    decimal harcanan = kvp.Value.Harcanan;
                    decimal limit = kvp.Value.Limit;

                    if (limit <= 0) continue;
                    decimal kullanimOrani = (harcanan / limit) * 100m;

                    if (harcanan > limit)
                    {
                        decimal asim = harcanan - limit;
                        oneriler.Add($"'{kategori}' kategorisinde bütçe limitini {asim:N2} TL aştınız (%{kullanimOrani:0.0}). Önümüzdeki günlerde bu kategorideki harcamaları durdurun veya limiti revize edin.");
                    }
                    else if (kullanimOrani >= 80m)
                    {
                        oneriler.Add($"'{kategori}' bütçesinin %{kullanimOrani:0.0}'i ({harcanan:N2} / {limit:N2} TL) kullanıldı. Ay sonuna kadar kalan {limit - harcanan:N2} TL'yi dikkatli bölüştürün.");
                    }
                }

                if (oneriler.Count == 0)
                {
                    oneriler.Add("Tüm kategorilerde bütçe limitleriniz dahilinde ilerliyorsunuz. Düzenli işlem kaydı ve haftalık özet kontrolüyle bu dengeyi koruyabilirsiniz.");
                }
            }

            string ozet = $"{ay:00}/{yil} Dönemi — Gelir: {toplamGelir:N2} TL | Gider: {toplamGider:N2} TL | Net: {net:N2} TL ({islemSayisi} işlem)";

            return new ButceAnalizRaporu
            {
                Ay = ay,
                Yil = yil,
                ToplamGelir = toplamGelir,
                ToplamGider = toplamGider,
                Kaynak = "Yerel Analiz Motoru",
                Ozet = ozet,
                TasarrufOnerileri = oneriler
            };
        }

        private async Task<string?> DisAiOnerisiAlAsync(
            string apiKey,
            ButceAnalizRaporu rapor,
            Dictionary<string, (decimal Harcanan, decimal Limit)> butceDurumu,
            CancellationToken cancellationToken)
        {
            string kategoriOzeti = butceDurumu.Count == 0
                ? "Bütçe hedefi tanımlanmamış."
                : string.Join(", ", butceDurumu.Select(x => $"{x.Key}: {x.Value.Harcanan:N2}/{x.Value.Limit:N2} TL"));

            string prompt =
                $"Kişisel finans bütçe özeti ({rapor.Ozet}; {kategoriOzeti}). " +
                "Türkçe olarak tek paragrafta, somut ve uygulanabilir 2 kısa tasarruf önerisi ver.";

            string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={Uri.EscapeDataString(apiKey)}";

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                }
            };

            string jsonBody = JsonSerializer.Serialize(payload);
            using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(url, content, cancellationToken);
            response.EnsureSuccessStatusCode();

            string responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(responseText);

            if (doc.RootElement.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0 &&
                candidates[0].TryGetProperty("content", out var contentElem) &&
                contentElem.TryGetProperty("parts", out var partsElem) &&
                partsElem.GetArrayLength() > 0 &&
                partsElem[0].TryGetProperty("text", out var textElem))
            {
                return textElem.GetString();
            }

            return null;
        }

        public void Dispose()
        {
            if (_ownsHttpClient)
            {
                _httpClient.Dispose();
            }
        }
    }
}