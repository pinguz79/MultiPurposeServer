namespace Finance.DataModel.Models
{
    public class FondoAccantonamento
    {
        public virtual Guid Id { get; set; }
        public virtual Guid ContoId { get; set; }
        public virtual DateOnly SnapshotDate { get; set; }
        public virtual decimal InitialBalance { get; set; }
        public virtual decimal InitialExpected { get; set; }
        public virtual int? DayOfMonth { get; set; }

        public virtual Conto Conto { get; set; } = null!;
        public virtual ICollection<QuotaFondo> Quote { get; set; } = [];
    }
}
