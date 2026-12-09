using System.Globalization;

using Finance.Desktop.Models;

namespace Finance.Desktop.Presentation
{
    public static class MovimentoGroupProposal
    {
        public static SaveMovimento Create(MovimentoEdit source, SaveMovimento change, MovimentoEdit target, Conto sourceAccount, Conto targetAccount)
        {
            if (source.Id == target.Id)
            {
                return change;
            }
            string formula = target.Formula;
            if (change.Formula != source.Formula)
            {
                if (!decimal.TryParse(change.Formula, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                {
                    throw new ArgumentException("Specificare un importo numerico per proporlo ai collegati.");
                }
                // Mantiene la direzione preesistente; per i trasferimenti a zero usa la semantica dei conti.
                int relativeSign = source.Amount is not null and not 0m && target.Amount is not null and not 0m
                    ? Math.Sign(source.Amount.Value) * Math.Sign(target.Amount.Value)
                    : sourceAccount.HasCycles == targetAccount.HasCycles ? -1 : 1;
                formula = (amount * relativeSign).ToString("0.00", CultureInfo.InvariantCulture);
            }
            return new SaveMovimento(target.ContoName, change.Date != source.Date ? change.Date : target.Date,
                change.Description != source.Description ? change.Description : target.Description, formula, target.IsConfirmed,
                change.CategoryName != source.Category?.Name ? change.CategoryName : target.Category?.Name);
        }

        public static MovimentoGroupPatch ToPatch(MovimentoEdit original, SaveMovimento change) => new(
            change.Date != original.Date ? change.Date : null,
            change.Description != original.Description ? change.Description : null,
            change.Formula != original.Formula ? change.Formula : null,
            change.CategoryName != original.Category?.Name ? change.CategoryName : null,
            change.CategoryName is null && original.Category is not null ? true : null,
            change.ContoName != original.ContoName ? change.ContoName : null);
    }
}
