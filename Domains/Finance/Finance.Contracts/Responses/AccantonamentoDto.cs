using Finance.DataModel.Models;

namespace Finance.Contracts.Responses
{
    public class AccantonamentoDto(FondoAccantonamento fondo)
    {
        public Guid ContoId { get; set; } = fondo.ContoId;
        public DateOnly SnapshotDate { get; set; } = fondo.SnapshotDate;
        public decimal InitialBalance { get; set; } = fondo.InitialBalance;
        public decimal InitialExpected { get; set; } = fondo.InitialExpected;
        public int? DayOfMonth { get; set; } = fondo.DayOfMonth;
        public IReadOnlyList<QuotaAccantonamentoDto> Quotas { get; set; } = [.. fondo.Quote.OrderBy(item => item.ValidFrom).Select(item => new QuotaAccantonamentoDto(item))];
    }
}
