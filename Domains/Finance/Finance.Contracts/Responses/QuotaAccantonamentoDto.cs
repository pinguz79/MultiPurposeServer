using Finance.DataModel.Models;

namespace Finance.Contracts.Responses
{
    public class QuotaAccantonamentoDto(QuotaFondo quota)
    {
        public DateOnly ValidFrom { get; set; } = quota.ValidFrom;
        public decimal Amount { get; set; } = quota.Amount;
    }
}
