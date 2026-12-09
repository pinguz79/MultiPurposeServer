using Finance.DataModel.Models;

namespace Finance.Api.Application
{
    public static class AccantonamentoCalculator
    {
        public static AccantonamentoIndicators Calculate(AccantonamentoConfiguration configuration, DateOnly date,
            IEnumerable<(Movimento Movement, decimal Amount)> movements)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(movements);
            if (date < configuration.SnapshotDate)
            {
                throw new ArgumentOutOfRangeException(nameof(date), "La data precede la fotografia iniziale.");
            }

            if (configuration.DayOfMonth is < 1 or > 31)
            {
                throw new ArgumentOutOfRangeException(nameof(configuration), "Il giorno deve essere compreso tra 1 e 31 oppure assente per fine mese.");
            }

            QuotaAccantonamento[] quotas = [.. configuration.Quotas.OrderBy(quota => quota.ValidFrom)];
            if (quotas.Select(quota => quota.ValidFrom).Distinct().Count() != quotas.Length)
            {
                throw new ArgumentException("Due quote non possono avere la stessa decorrenza.", nameof(configuration));
            }

            decimal expected = configuration.InitialExpected;
            var month = new DateOnly(configuration.SnapshotDate.Year, configuration.SnapshotDate.Month, 1);
            var lastMonth = new DateOnly(date.Year, date.Month, 1);
            while (month <= lastMonth)
            {
                int day = Math.Min(configuration.DayOfMonth ?? 31, DateTime.DaysInMonth(month.Year, month.Month));
                var dueDate = new DateOnly(month.Year, month.Month, day);
                if (dueDate > configuration.SnapshotDate && dueDate <= date)
                {
                    QuotaAccantonamento? quota = quotas.LastOrDefault(item => item.ValidFrom <= dueDate);
                    if (quota is null)
                    {
                        throw new ArgumentException("Manca una quota valida alla scadenza di accantonamento.", nameof(configuration));
                    }

                    expected += quota.Amount;
                }

                if (month == lastMonth)
                {
                    break;
                }

                month = month.AddMonths(1);
            }

            decimal actual = configuration.InitialBalance + movements.Where(item => item.Movement.IsConfirmed
                && item.Movement.Date > configuration.SnapshotDate && item.Movement.Date <= date).Sum(item => item.Amount);
            return new AccantonamentoIndicators(actual, expected);
        }
    }
}
