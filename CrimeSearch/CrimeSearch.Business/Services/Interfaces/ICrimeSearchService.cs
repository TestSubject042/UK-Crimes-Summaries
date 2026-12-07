using CrimeSearch.Business.Models.Request;
using CrimeSearch.Business.Models.Response;
namespace CrimeSearch.Business.Services.Interfaces
{
    public interface ICrimeSearchService
    {
        Task<IReadOnlyList<CrimeSummary>> GetCrimeSummaryAsync(CrimeSummaryRequest request, CancellationToken cancellationToken = default);
    }
}
