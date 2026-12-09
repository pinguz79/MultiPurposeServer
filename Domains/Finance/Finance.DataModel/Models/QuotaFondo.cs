namespace Finance.DataModel.Models
{
    public class QuotaFondo
    {
        public virtual Guid Id { get; set; }
        public virtual Guid FondoAccantonamentoId { get; set; }
        public virtual DateOnly ValidFrom { get; set; }
        public virtual decimal Amount { get; set; }

        public virtual FondoAccantonamento FondoAccantonamento { get; set; } = null!;
    }
}
