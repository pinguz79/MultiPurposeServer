namespace Finance.Api.Application
{
    public sealed record AccantonamentoIndicators(decimal ActualBalance, decimal ExpectedBalance)
    {
        public decimal Difference => ActualBalance - ExpectedBalance;
    }
}
