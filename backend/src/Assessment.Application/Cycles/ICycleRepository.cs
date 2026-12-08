using Assessment.Application.Cycles.Contracts;
using Assessment.Application.Reports.Contracts;
using Assessment.Domain.Entities;

namespace Assessment.Application.Cycles
{
    public interface ICycleRepository
    {
        Task<List<CycleListItem>> ListAsync(CancellationToken ct = default);
        Task<CycleDetails?> GetDetailsAsync(int id, CancellationToken ct = default);
        Task<Cycle?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<bool> AnyActiveExceptAsync(int id, CancellationToken ct = default);
        Task<bool> IsTemplateInUseAsync(int templateId, CancellationToken ct = default);
        Task<List<MyReportItem>> ListClosedForRevieweeAsync(int revieweeId, CancellationToken ct = default);
        void Add(Cycle cycle);
    }
}
