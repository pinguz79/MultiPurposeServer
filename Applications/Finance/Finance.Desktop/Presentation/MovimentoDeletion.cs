using Finance.Desktop.Models;
using Finance.Desktop.Services;

namespace Finance.Desktop.Presentation
{
    public static class MovimentoDeletion
    {
        public static async Task<bool> Delete(IWin32Window owner, FinanceApiClient client, MovimentoEdit movement)
        {
            if (movement.GruppoMovimentiId is not null)
            {
                using var dialog = new MovimentoGroupDialog(client, movement);
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
            if (MessageBox.Show(owner, $"Eliminare '{movement.Description}' del {movement.Date:dd/MM/yy}? La pianificazione non verrà eliminata.",
                "Conferma eliminazione", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return false;
            }
            await client.DeleteMovimento(movement.Id);
            return true;
        }
    }
}
