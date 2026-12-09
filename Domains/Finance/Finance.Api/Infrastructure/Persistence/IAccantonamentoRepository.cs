using Finance.DataModel.Models;

namespace Finance.Api.Infrastructure.Persistence
{
    public interface IAccantonamentoRepository
    {
        Task<FondoAccantonamento?> Get(Guid contoId);
        Task<FondoAccantonamento> Save(FondoAccantonamento candidate);
    }
}
