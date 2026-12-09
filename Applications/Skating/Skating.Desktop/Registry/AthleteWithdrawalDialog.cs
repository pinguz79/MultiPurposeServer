using System.Data.Common;

using Skating.Core;
using Skating.Desktop.Common;

namespace Skating.Desktop.Registry
{
    internal sealed class AthleteWithdrawalDialog : PopupForm
    {
        private readonly IRegistryStore _store;
        private readonly Func<string, bool> _confirm;
        private readonly ComboBox _athlete = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 350, DisplayMember = nameof(NamedChoice.Name) };
        private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly Label _status = new() { AutoSize = true, Dock = DockStyle.Fill };
        private readonly Button _apply = new() { Text = "Rimuovi dalle selezionate", AutoSize = true, Enabled = false };
        private AthleteWithdrawalPreview? _preview;

        internal AthleteWithdrawalDialog(IRegistryStore store, Guid? athleteId = null, Func<string, bool>? confirm = null)
        {
            _store = store;
            _confirm = confirm ?? (message => MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes);
            Text = "Ritiro atleta dalle esibizioni";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1080, 520);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 4 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var header = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            header.Controls.Add(new Label { Text = "Atleta", AutoSize = true });
            header.Controls.Add(_athlete);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = "Annulla", AutoSize = true, DialogResult = DialogResult.Cancel };
            buttons.Controls.AddRange([cancel, _apply]);
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(_grid, 0, 1);
            layout.Controls.Add(_status, 0, 2);
            layout.Controls.Add(buttons, 0, 3);
            Controls.Add(layout);
            CancelButton = cancel;
            _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Selected", HeaderText = "Rimuovi", FillWeight = 35 });
            foreach (var title in new[] { "Coreografia", "Scuola", "Gara", "Effetto / motivo del blocco" })
            {
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, ReadOnly = true });
            }
            _grid.Columns[4].FillWeight = 150;
            _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            _grid.CellBeginEdit += (_, e) => e.Cancel = _grid.Rows[e.RowIndex].Tag is not AthleteWithdrawalImpact { CanRemove: true };
            _grid.CurrentCellDirtyStateChanged += (_, _) => _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            _grid.CellValueChanged += (_, _) => _apply.Enabled = SelectedIds.Count > 0;
            _apply.Click += (_, _) => Apply();
            _athlete.Items.AddRange([.. _store.GetAthletes().Select(item => new NamedChoice(item.Id, $"{item.LastName} {item.FirstName} [{item.Id.ToString()[..8]}]"))]);
            _athlete.SelectedIndexChanged += (_, _) => LoadPreview();
            _status.Text = "Seleziona un atleta e le coreografie da cui ritirarlo. L'anagrafica sarà conservata; gara e scaletta non cambiano.";
            _athlete.SelectedItem = _athlete.Items.Cast<NamedChoice>().FirstOrDefault(item => item.Id == athleteId);
        }

        internal IReadOnlyList<Guid> SelectedIds => [.. _grid.Rows.Cast<DataGridViewRow>().Where(row => row.Cells[0].Value is true && row.Tag is AthleteWithdrawalImpact { CanRemove: true })
            .Select(row => ((AthleteWithdrawalImpact)row.Tag!).Participation.ChoreographyId)];

        private void LoadPreview()
        {
            _grid.Rows.Clear();
            _preview = null;
            _apply.Enabled = false;
            try
            {
                if (_athlete.SelectedItem is not NamedChoice athlete)
                {
                    return;
                }
                _preview = _store.PreviewAthleteWithdrawal(athlete.Id);
                foreach (var impact in _preview.Impacts.OrderBy(item => item.Participation.School).ThenBy(item => item.Participation.Name))
                {
                    var item = impact.Participation;
                    var row = _grid.Rows[_grid.Rows.Add(false, item.Name, item.School, $"{item.Discipline} / {item.Category} / {item.Level}", impact.BlockReason ?? item.Effect)];
                    row.Tag = impact;
                    row.Cells[0].ReadOnly = !impact.CanRemove;
                    if (!impact.CanRemove)
                    {
                        row.DefaultCellStyle.ForeColor = SystemColors.GrayText;
                    }
                }
                _status.Text = "Seleziona solo le partecipazioni da modificare. I voti esistenti sono protetti. Per un assolo usare Non presentata. La gara assegnata non cambia.";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                _status.Text = exception.Message;
            }
        }

        internal void Apply()
        {
            _grid.EndEdit();
            var ids = SelectedIds;
            if (_preview is null || ids.Count == 0 || !_confirm($"Rimuovere {_preview.AthleteName} dalle {ids.Count} coreografie selezionate? L'atleta resta in anagrafica. Verrà creato un backup prima dell'operazione."))
            {
                return;
            }
            try
            {
                _store.RemoveAthleteFromChoreographies(_preview, ids);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadPreview();
            }
        }
    }
}
