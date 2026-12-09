namespace Finance.Contracts.Responses
{
    public class AccantonamentoIndicatorsDto(DateOnly date, decimal actualBalance, decimal expectedBalance)
    {
        public DateOnly Date { get; set; } = date;
        public decimal ActualBalance { get; set; } = actualBalance;
        public decimal ExpectedBalance { get; set; } = expectedBalance;
        public decimal Difference { get; set; } = actualBalance - expectedBalance;
    }
}
