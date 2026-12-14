using System.Threading;
using System.Threading.Tasks;

namespace KisiselFinansApp.Services
{
    public interface IButceAnalizServisi
    {
        Task<ButceAnalizRaporu> AylikAnalizVeOneriUretAsync(
            int ay,
            int yil,
            CancellationToken cancellationToken = default);
    }
}