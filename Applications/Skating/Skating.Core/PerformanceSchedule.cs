namespace Skating.Core
{
    /// <summary>Stato della preparazione e blocchi confermati, senza implicare chiusura delle gare.</summary>
    public sealed record PerformanceSchedule(bool IsStarted, IReadOnlyList<Performance> Performances, IReadOnlyList<int> ConfirmedBlocks, int BlockSize = 20)
    {
        /// <summary>Prima dell'avvio numeri e blocchi devono corrispondere all'ordine corrente.</summary>
        public bool NeedsPreparation => !IsStarted && (Performances.Count == 0
            || Performances.Any(entry => entry.Number != entry.Order || entry.Block != (entry.Order - 1) / BlockSize + 1));
    }
}
