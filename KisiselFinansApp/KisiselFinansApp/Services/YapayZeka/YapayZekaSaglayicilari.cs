using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace KisiselFinansApp.Services.YapayZeka
{
    /// <summary>Metin üreten bir yapay zeka servisinin ortak sözleşmesi.</summary>
    public interface IYapayZekaSaglayici
    {
        /// <summary>Kullanıcıya gösterilecek ad (ör. "Ollama · llama3.2").</summary>
        string Ad { get; }

        /// <summary>Sağlayıcı şu an kullanılabilir mi (anahtar tanımlı mı, sunucu açık mı)?</summary>
        Task<bool> HazirMiAsync(CancellationToken iptal = default);

        Task<string> YanitUretAsync(string sistemTalimati, string istem, CancellationToken iptal = default);
    }

    /// <summary>
    /// HTTP/JSON tabanlı sağlayıcılar için ortak temel sınıf. İstek gövdesini ve yanıt ayrıştırmayı
    /// alt sınıflar tanımlar (Template Method); gönderme, hata ve zaman aşımı yönetimi burada.
    /// </summary>
    public abstract class HttpYapayZekaSaglayici : IYapayZekaSaglayici, IDisposable
    {
        protected HttpClient Http { get; }

        protected HttpYapayZekaSaglayici(TimeSpan zamanAsimi)
        {
            Http = new HttpClient { Timeout = zamanAsimi };
        }

        public abstract string Ad { get; }

        public abstract Task<bool> HazirMiAsync(CancellationToken iptal = default);

        protected abstract HttpRequestMessage IstekOlustur(string sistemTalimati, string istem);

        protected abstract string? YanittanMetniAl(JsonNode yanit);

        public async Task<string> YanitUretAsync(string sistemTalimati, string istem, CancellationToken iptal = default)
        {
            using var istek = IstekOlustur(sistemTalimati, istem);
            using var yanit = await Http.SendAsync(istek, iptal).ConfigureAwait(false);
            string govde = await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(false);

            if (!yanit.IsSuccessStatusCode)
                throw new HttpRequestException($"{Ad} isteği başarısız oldu ({(int)yanit.StatusCode}).");

            var json = JsonNode.Parse(govde) ?? throw new InvalidOperationException($"{Ad} boş yanıt döndürdü.");
            string? metin = YanittanMetniAl(json);
            if (string.IsNullOrWhiteSpace(metin))
                throw new InvalidOperationException($"{Ad} anlaşılır bir yanıt döndürmedi.");
            return metin.Trim();
        }

        protected static StringContent JsonIcerik(object govde) =>
            new(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json");

        public void Dispose()
        {
            Http.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// Bilgisayarda çalışan Ollama sunucusu (yerel LLM). Anahtar gerektirmez, internet olmadan çalışır.
    /// Adres ve model OLLAMA_URL / OLLAMA_MODEL ortam değişkenleriyle değiştirilebilir.
    /// </summary>
    public sealed class OllamaSaglayici : HttpYapayZekaSaglayici
    {
        private readonly Uri _adres;
        private readonly string _model;

        public OllamaSaglayici() : base(TimeSpan.FromMinutes(3))
        {
            _adres = new Uri(Environment.GetEnvironmentVariable("OLLAMA_URL") is { Length: > 0 } url ? url : "http://localhost:11434");
            _model = Environment.GetEnvironmentVariable("OLLAMA_MODEL") is { Length: > 0 } m ? m : "llama3.2";
        }

        public override string Ad => $"Ollama · {_model}";

        public override async Task<bool> HazirMiAsync(CancellationToken iptal = default)
        {
            try
            {
                using var zaman = CancellationTokenSource.CreateLinkedTokenSource(iptal);
                zaman.CancelAfter(TimeSpan.FromSeconds(3));
                string json = await Http.GetStringAsync(new Uri(_adres, "/api/tags"), zaman.Token).ConfigureAwait(false);
                var modeller = JsonNode.Parse(json)?["models"]?.AsArray();
                if (modeller == null) return false;
                foreach (var m in modeller)
                {
                    string ad = m?["name"]?.GetValue<string>() ?? string.Empty;
                    if (ad == _model || ad.StartsWith(_model + ":", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return false;
            }
        }

        /// <summary>
        /// Modeli arka planda belleğe yükler; ilk soruda yaşanan uzun bekleme (soğuk başlangıç) önlenir.
        /// Ollama kapalıysa sessizce hiçbir şey yapmaz.
        /// </summary>
        public async Task IsitAsync()
        {
            try
            {
                if (!await HazirMiAsync().ConfigureAwait(false)) return;
                using var istek = new HttpRequestMessage(HttpMethod.Post, new Uri(_adres, "/api/generate"))
                {
                    Content = JsonIcerik(new { model = _model, keep_alive = "30m" })
                };
                using var _ = await Http.SendAsync(istek).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                // Isıtma isteğe bağlıdır; hata kullanıcıya yansıtılmaz.
            }
        }

        protected override HttpRequestMessage IstekOlustur(string sistemTalimati, string istem) => new(HttpMethod.Post, new Uri(_adres, "/api/chat"))
        {
            Content = JsonIcerik(new
            {
                model = _model,
                stream = false,
                keep_alive = "30m",
                options = new { temperature = 0.3, repeat_penalty = 1.2, num_predict = 450 },
                messages = new object[]
                {
                    new { role = "system", content = sistemTalimati },
                    new { role = "user", content = istem }
                }
            })
        };

        protected override string? YanittanMetniAl(JsonNode yanit) =>
            yanit["message"]?["content"]?.GetValue<string>();
    }

    /// <summary>
    /// Google Gemini bulut API'si. Anahtar yalnızca GEMINI_API_KEY ortam değişkeninden okunur,
    /// kaynak koda veya repoya yazılmaz.
    /// </summary>
    public sealed class GeminiSaglayici : HttpYapayZekaSaglayici
    {
        private const string Model = "gemini-2.5-flash";
        private readonly string? _anahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        public GeminiSaglayici() : base(TimeSpan.FromSeconds(60))
        {
        }

        public override string Ad => $"Google Gemini · {Model}";

        public override Task<bool> HazirMiAsync(CancellationToken iptal = default) =>
            Task.FromResult(!string.IsNullOrWhiteSpace(_anahtar));

        protected override HttpRequestMessage IstekOlustur(string sistemTalimati, string istem)
        {
            var istek = new HttpRequestMessage(HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{Model}:generateContent")
            {
                Content = JsonIcerik(new
                {
                    system_instruction = new { parts = new[] { new { text = sistemTalimati } } },
                    contents = new[] { new { role = "user", parts = new[] { new { text = istem } } } },
                    generationConfig = new { temperature = 0.3 }
                })
            };
            istek.Headers.Add("x-goog-api-key", _anahtar);
            return istek;
        }

        protected override string? YanittanMetniAl(JsonNode yanit) =>
            yanit["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.GetValue<string>();
    }
}
