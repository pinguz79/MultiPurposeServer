using Finance.DataModel.Models;

namespace Finance.Api.Application
{
    public interface IAccantonamentoService
    {
        Task<FondoAccantonamento> Get(Guid contoId);
        Task<FondoAccantonamento> Save(Guid contoId, AccantonamentoConfiguration configuration);
        Task<AccantonamentoIndicators> GetIndicators(Guid contoId, DateOnly date);
    }
}
