using System.Globalization;

using Finance.Desktop.Models;
using Finance.Desktop.Presentation;
using Finance.Desktop.Services;

namespace Finance.Desktop
{
    public sealed class MovimentoGroupDialog : Form
    {
        private readonly FinanceApiClient _client;
        private readonly MovimentoEdit _source;
        private readonly SaveMovimento? _change;
        private readonly RadioButton _only = new() { Text = "Solo questo movimento", AutoSize = true, Checked = true };
        private readonly RadioButton _related = new() { Text = "Anche i collegati (seleziona sotto)", AutoSize = true };
        private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false };
        private readonly Label _message = new() { Dock = DockStyle.Fill, AutoSize = true };
        private readonly Button _save = new() { Text = "Salva", AutoSize = true, Enabled = false };
        private readonly Button _cancel = new() { Text = "Annulla", AutoSize = true, DialogResult = DialogResult.Cancel };
        private readonly Dictionary<Guid, SaveMovimento> _proposals = [];
        private IReadOnlyList<Conto> _accounts = [];
        private IReadOnlyList<MovimentoEdit> _members = [];
        private bool _busy;
        private bool _uncertain;

        public MovimentoGroupDialog(FinanceApiClient client, MovimentoEdit source, SaveMovimento? change = null)
        {
            _client = client;
            _source = source;
            _change = change;
            Text = change is null ? "Elimina movimenti collegati" : "Modifica movimenti collegati";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1080, 480);
            MinimumSize = new Size(800, 360);
            MinimizeBox = MaximizeBox = false;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var options = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
            options.Controls.AddRange([_only, _related]);
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.AddRange([_cancel, _save]);
            layout.Controls.Add(options, 0, 0);
            layout.Controls.Add(_grid, 0, 1);
            layout.Controls.Add(_message, 0, 2);
            layout.Controls.Add(buttons, 0, 3);
            Controls.Add(layout);
            _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Selected", HeaderText = "Includi", Width = 55 });
            foreach (string title in new[] { "Conto", "Attuale", "Proposta" })
            {
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, ReadOnly = true, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            }
            _grid.Columns.Add(new DataGridViewButtonColumn { HeaderText = "", Text = "Personalizza…", UseColumnTextForButtonValue = true, Width = 115, Visible = change is not null });
            _grid.CellContentClick += EditMember;
            _related.CheckedChanged += (_, _) => _grid.Enabled = _related.Checked && !_busy;
            _grid.Enabled = false;
            _save.Text = change is null ? "Elimina selezionati" : "Salva modifiche";
            _save.Click += async (_, _) => await Save();
            AcceptButton = _save;
            CancelButton = _cancel;
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadPreview();
        }

        internal async Task LoadPreview()
        {
            try
            {
                GruppoMovimenti group = await _client.GetGruppoMovimenti(_source.GruppoMovimentiId ?? throw new InvalidOperationException("Movimento senza gruppo."));
                _members = group.Items;
                if (!_members.Any(item => item.Id == _source.Id))
                {
                    throw new InvalidOperationException("Il gruppo è cambiato: aggiornare i movimenti e riprovare.");
                }
                _accounts = await _client.GetConti();
                foreach (MovimentoEdit member in _members)
                {
                    if (_change is not null)
                    {
                        _proposals[member.Id] = MovimentoGroupProposal.Create(_source, _change, member,
                            _accounts.Single(account => account.Name == _source.ContoName), _accounts.Single(account => account.Name == member.ContoName));
                    }
                    int index = _grid.Rows.Add(_change is not null || member.Id == _source.Id, member.ContoName, Describe(member.Date, member.Description, member.Formula), ProposalText(member.Id));
                    _grid.Rows[index].Tag = member;
                    if (member.Id == _source.Id)
                    {
                        _grid.Rows[index].Cells[0].ReadOnly = true;
                    }
                }
                _message.Text = _change?.IsConfirmed == true && !_source.IsConfirmed
                    ? "La conferma coinvolgerà TUTTI i membri, anche quelli esclusi dalle modifiche, e scioglierà il gruppo."
                    : "Nessuna modifica viene applicata prima del pulsante finale. Le pianificazioni non vengono modificate.";
                _save.Enabled = true;
            }
            catch (Exception exception)
            {
                _message.Text = exception.Message;
            }
        }

        private static string Describe(DateOnly date, string description, string formula) => $"{date:dd/MM/yyyy} — {description} — {formula}";

        private string ProposalText(Guid id) => _proposals.TryGetValue(id, out SaveMovimento? value) ? Describe(value.Date, value.Description, value.Formula) : "Eliminazione";

        private void EditMember(object? sender, DataGridViewCellEventArgs e)
        {
            if (_busy || e.RowIndex < 0 || e.ColumnIndex != 4 || _change is null)
            {
                return;
            }
            var member = (MovimentoEdit)_grid.Rows[e.RowIndex].Tag!;
            if (member.Id == _source.Id)
            {
                MessageBox.Show(this, "Per modificare il movimento iniziale, annullare e tornare alla schermata precedente.", Text);
                return;
            }
            SaveMovimento proposal = _proposals[member.Id];
            var preview = member with
            {
                Date = proposal.Date,
                Description = proposal.Description,
                Formula = proposal.Formula,
                Amount = decimal.TryParse(proposal.Formula, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount) ? amount : member.Amount,
                Category = proposal.CategoryName is null ? null : new Categoria(proposal.CategoryName, proposal.CategoryName, 0),
            };
            using var dialog = new MovimentoDialog(_client, _accounts.Single(account => account.Name == member.ContoName), preview, previewOnly: true);
            if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Result is SaveMovimento result)
            {
                _proposals[member.Id] = result;
                _grid.Rows[e.RowIndex].Cells[3].Value = ProposalText(member.Id);
                _grid.Rows[e.RowIndex].Cells[0].Value = true;
            }
        }

        internal async Task Save()
        {
            if (_busy || !_save.Enabled)
            {
                return;
            }
            _grid.EndEdit();
            Guid[] ids = _only.Checked ? [_source.Id] : [.. _grid.Rows.Cast<DataGridViewRow>().Where(row => row.Cells[0].Value is true).Select(row => ((MovimentoEdit)row.Tag!).Id)];
            _busy = true;
            _save.Enabled = _cancel.Enabled = _only.Enabled = _related.Enabled = _grid.Enabled = false;
            try
            {
                if (_change is null)
                {
                    await _client.DeleteGruppoMovimenti(_source.GruppoMovimentiId!.Value, ids);
                }
                else
                {
                    MovimentoGroupChange[] changes = [.. ids.Select(id => new MovimentoGroupChange(id,
                        MovimentoGroupProposal.ToPatch(_members.Single(member => member.Id == id), _proposals[id]))).Where(item => item.Changes.HasChanges)];
                    bool confirm = _change.IsConfirmed && !_source.IsConfirmed;
                    if (changes.Length > 0)
                    {
                        await _client.UpdateGruppoMovimenti(_source.GruppoMovimentiId!.Value, changes, confirm);
                    }
                    else if (confirm)
                    {
                        await _client.ConfirmMovimenti([_source.Id]);
                    }
                }
                _busy = false;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception exception)
            {
                _uncertain = exception is TimeoutException or HttpRequestException
                    || exception is FinanceApiException apiException && (int)apiException.StatusCode >= 500;
                _message.Text = exception.Message + (_uncertain ? " Chiudere e aggiornare i movimenti prima di riprovare: l'esito del salvataggio è incerto." : "");
            }
            finally
            {
                _busy = false;
                _save.Enabled = !_uncertain;
                _cancel.Enabled = _only.Enabled = _related.Enabled = true;
                _grid.Enabled = _related.Checked;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            e.Cancel = _busy;
            base.OnFormClosing(e);
        }
    }
}
