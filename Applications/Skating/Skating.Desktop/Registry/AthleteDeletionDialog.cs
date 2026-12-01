using Skating.Core;
using Skating.Desktop.Common;

namespace Skating.Desktop.Registry
{
    internal sealed partial class AthleteDeletionDialog : PopupForm
    {
        internal AthleteDeletionDialog(AthleteDeletionPreview preview)
        {
            InitializeComponent();
            detailsTextBox.Text = Describe(preview);
            ActiveControl = cancelButton;
        }

        internal static string Describe(AthleteDeletionPreview preview)
        {
            var effects = preview.Impacts.OrderBy(item => item.School).ThenBy(item => item.Name)
                .Select(item => $"• {item.Name} — {item.School}\r\n  {item.Discipline} / {item.Category} / {item.Level}\r\n  {item.Effect}");
            return $"Eliminare l'atleta {preview.AthleteName}?\r\n\r\n"
                + (preview.Impacts.Count == 0 ? "Nessuna coreografia coinvolta." : string.Join("\r\n\r\n", effects))
                + "\r\n\r\nDisciplina, categoria e livello restano invariati. Gli altri atleti saranno conservati. I blocchi coinvolti dovranno essere riconfermati."
                + "\r\n\r\nPrima dell'operazione verrà creato un backup accanto all'archivio. Se il backup non riesce, nessun dato verrà eliminato.";
        }
    }
}
