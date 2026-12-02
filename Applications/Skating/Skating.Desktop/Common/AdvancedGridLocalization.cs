using Zuby.ADGV;

namespace Skating.Desktop.Common
{
    internal static class AdvancedGridLocalization
    {
        internal static void Apply() => AdvancedDataGridView.SetTranslations(new Dictionary<string, string>
        {
            ["ADGVSortDateTimeASC"] = "Ordina dal meno recente",
            ["ADGVSortDateTimeDESC"] = "Ordina dal più recente",
            ["ADGVSortBoolASC"] = "Ordina falso / vero",
            ["ADGVSortBoolDESC"] = "Ordina vero / falso",
            ["ADGVSortNumASC"] = "Ordina crescente",
            ["ADGVSortNumDESC"] = "Ordina decrescente",
            ["ADGVSortTextASC"] = "Ordina da A a Z",
            ["ADGVSortTextDESC"] = "Ordina da Z a A",
            ["ADGVAddCustomFilter"] = "Aggiungi filtro personalizzato",
            ["ADGVCustomFilter"] = "Filtro personalizzato",
            ["ADGVClearFilter"] = "Rimuovi filtro",
            ["ADGVClearSort"] = "Rimuovi ordinamento",
            ["ADGVButtonFilter"] = "Filtra",
            ["ADGVButtonUndofilter"] = "Annulla",
            ["ADGVNodeSelectAll"] = "(Seleziona tutti)",
            ["ADGVNodeSelectEmpty"] = "(Vuoti)",
            ["ADGVNodeSelectTrue"] = "Vero",
            ["ADGVNodeSelectFalse"] = "Falso",
            ["ADGVFilterChecklistDisable"] = "Elenco dei valori disabilitato",
            ["ADGVEquals"] = "è uguale a",
            ["ADGVDoesNotEqual"] = "è diverso da",
            ["ADGVEarlierThan"] = "precedente a",
            ["ADGVEarlierThanOrEqualTo"] = "precedente o uguale a",
            ["ADGVLaterThan"] = "successivo a",
            ["ADGVLaterThanOrEqualTo"] = "successivo o uguale a",
            ["ADGVBetween"] = "tra",
            ["ADGVGreaterThan"] = "maggiore di",
            ["ADGVGreaterThanOrEqualTo"] = "maggiore o uguale a",
            ["ADGVLessThan"] = "minore di",
            ["ADGVLessThanOrEqualTo"] = "minore o uguale a",
            ["ADGVBeginsWith"] = "inizia con",
            ["ADGVDoesNotBeginWith"] = "non inizia con",
            ["ADGVEndsWith"] = "termina con",
            ["ADGVDoesNotEndWith"] = "non termina con",
            ["ADGVContains"] = "contiene",
            ["ADGVDoesNotContain"] = "non contiene",
            ["ADGVIncludeNullValues"] = "includi valori vuoti",
            ["ADGVInvalidValue"] = "Valore non valido",
            ["ADGVFilterStringDescription"] = "Mostra righe con valore {0} \"{1}\"",
            ["ADGVCheckListCounter"] = "Elementi {0} / {1}",
            ["ADGVFormTitle"] = "Filtro personalizzato",
            ["ADGVLabelColumnNameText"] = "Mostra righe con valore",
            ["ADGVLabelAnd"] = "E",
            ["ADGVButtonOk"] = "OK",
            ["ADGVButtonCancel"] = "Annulla",
        });
    }
}
