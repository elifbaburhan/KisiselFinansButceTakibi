using System.Threading;
using System.Threading.Tasks;

namespace KisiselFinansApp.Services.YapayZeka
{
    /// <summary>Bütçe verisini yapay zeka ile yorumlayan servis.</summary>
    public interface IButceAnalizServisi
    {
        /// <summary>Seçili ay için özet, kural tabanlı öneriler ve (varsa) yapay zeka yorumu üretir.</summary>
        Task<ButceAnalizRaporu> AylikAnalizVeOneriUretAsync(int ay, int yil, CancellationToken iptal = default);

        /// <summary>Kullanıcının doğal dille sorduğu soruyu, seçili dönemin verileriyle yanıtlar.</summary>
        Task<AsistanYaniti> SoruSorAsync(string soru, int ay, int yil, CancellationToken iptal = default);
    }

    public sealed record AsistanYaniti(string Yanit, string Kaynak);
}
