using Finance.DataModel;
using Finance.DataModel.Models;

using Microsoft.EntityFrameworkCore;

using MultiPurposeServer.Shared.Persistence.EntityFramework;

namespace Finance.Api.Infrastructure.Persistence
{
    public class AccantonamentoRepository(
        FinanceContext db,
        EntityFrameworkPersistenceCoordinator<FinanceContext> persistence) : IAccantonamentoRepository
    {
        public Task<FondoAccantonamento?> Get(Guid contoId) => db.FondiAccantonamento.Include(item => item.Quote).SingleOrDefaultAsync(item => item.ContoId == contoId);

        public async Task<FondoAccantonamento> Save(FondoAccantonamento candidate)
        {
            FondoAccantonamento? existing = await Get(candidate.ContoId);
            if (existing is null)
            {
                db.FondiAccantonamento.Add(candidate);
                existing = candidate;
            }
            else
            {
                existing.SnapshotDate = candidate.SnapshotDate;
                existing.InitialBalance = candidate.InitialBalance;
                existing.InitialExpected = candidate.InitialExpected;
                existing.DayOfMonth = candidate.DayOfMonth;
                foreach (QuotaFondo old in existing.Quote.ToList())
                {
                    QuotaFondo? replacement = candidate.Quote.SingleOrDefault(item => item.ValidFrom == old.ValidFrom);
                    if (replacement is null)
                    {
                        existing.Quote.Remove(old);
                        db.QuoteFondi.Remove(old);
                    }
                    else
                    {
                        old.Amount = replacement.Amount;
                    }
                }
                foreach (QuotaFondo quota in candidate.Quote.Where(item => !existing.Quote.Any(old => old.ValidFrom == item.ValidFrom)))
                {
                    var added = new QuotaFondo { Id = Guid.NewGuid(), FondoAccantonamentoId = existing.Id, ValidFrom = quota.ValidFrom, Amount = quota.Amount };
                    existing.Quote.Add(added);
                    db.QuoteFondi.Add(added);
                }
            }

            if (!persistence.IsTransactionActive)
            {
                await db.SaveChangesAsync();
            }
            return existing;
        }
    }
}
