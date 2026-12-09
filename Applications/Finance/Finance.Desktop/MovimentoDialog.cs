using System.Globalization;

using Finance.Desktop.Models;
using Finance.Desktop.Services;

namespace Finance.Desktop
{
    public partial class MovimentoDialog : Form
    {
        private readonly FinanceApiClient _client;
        private readonly Conto _conto;
        private readonly MovimentoEdit? _movement;
        private bool _amountChanged;
        private bool _busy;
        private readonly bool _previewOnly;

        public SaveMovimento? Result { get; private set; }

        public MovimentoDialog(FinanceApiClient client, Conto conto, MovimentoEdit? movement = null, bool previewOnly = false)
        {
            _client = client;
            _conto = conto;
            _movement = movement;
            _previewOnly = previewOnly;
            InitializeComponent();
            contoInput.DisplayMember = nameof(Conto.DisplayName);
            contoInput.Items.Add(conto);
            contoInput.SelectedIndex = 0;
            contoInput.Enabled = movement is not null;
            Text = $"{(movement is null ? "Nuovo movimento" : "Modifica movimento")} — {conto.DisplayName}";
            dateInput.Value = movement?.Date.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
            descriptionInput.Text = movement?.Description ?? string.Empty;
            amountInput.Value = Math.Abs(movement?.Amount ?? 0m);
            expenseCheck.Checked = movement is null || (conto.HasCycles ? movement.Amount >= 0 : movement.Amount <= 0);
            confirmedCheck.Checked = movement?.IsConfirmed ?? dateInput.Value.Date <= DateTime.Today;
            formulaLabel.Text = movement is null ? string.Empty : $"Formula: {movement.Formula}";
            _amountChanged = false;
            if (previewOnly)
            {
                contoInput.Enabled = false;
                confirmedCheck.Enabled = false;
                saveButton.Text = "Applica all'anteprima";
            }
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            saveButton.Enabled = false;
            try
            {
                if (_movement is not null)
                {
                    foreach (Conto account in await _client.GetConti())
                    {
                        if (account.Id != _conto.Id)
                        {
                            contoInput.Items.Add(account);
                        }
                    }
                }
                categoryInput.Items.Add(new Categoria(string.Empty, "Nessuna", 0));
                foreach (Categoria category in await _client.GetCategorie())
                {
                    categoryInput.Items.Add(category);
                }

                categoryInput.DisplayMember = nameof(Categoria.DisplayName);
                categoryInput.SelectedItem = categoryInput.Items.Cast<Categoria>().FirstOrDefault(item => item.Name == _movement?.Category?.Name) ?? categoryInput.Items[0];
                saveButton.Enabled = true;
            }
            catch (Exception exception)
            {
                errorLabel.Text = exception.Message;
            }
        }

        private void DateInputValueChanged(object? sender, EventArgs e)
        {
            if (_movement is null)
            {
                confirmedCheck.Checked = dateInput.Value.Date <= DateTime.Today;
            }
        }

        private void AmountChanged(object? sender, EventArgs e) => _amountChanged = true;

        private void AmountInputKeyPress(object? sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == '.')
            {
                e.KeyChar = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator[0];
            }
        }

        private void AmountInputEnter(object? sender, EventArgs e)
        {
            BeginInvoke((Action)(() =>
            {
                if (!IsDisposed && amountInput.ContainsFocus)
                {
                    amountInput.Select(0, amountInput.Text.Length);
                }
            }));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            e.Cancel = _busy;
            base.OnFormClosing(e);
        }

        private async void SaveButtonClick(object? sender, EventArgs e) => await Save();

        public async Task Save()
        {
            if (_busy)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(descriptionInput.Text))
            {
                errorLabel.Text = "Inserire una descrizione.";
                descriptionInput.Focus();
                return;
            }

            _busy = true;
            saveButton.Enabled = false;
            try
            {
                decimal amount = amountInput.Value * (expenseCheck.Checked == _conto.HasCycles ? 1m : -1m);
                string formula = _movement is not null && !_amountChanged ? _movement.Formula : amount.ToString("0.00", CultureInfo.InvariantCulture);
                string? category = (categoryInput.SelectedItem as Categoria)?.Name;
                Conto selectedAccount = (Conto)contoInput.SelectedItem!;
                // La PATCH riceve il segno del conto originale: il server lo adatta una sola volta.
                var request = new SaveMovimento(selectedAccount.Name, DateOnly.FromDateTime(dateInput.Value), descriptionInput.Text.Trim(), formula,
                    confirmedCheck.Checked, string.IsNullOrEmpty(category) ? null : category);
                if (_previewOnly)
                {
                    Result = request;
                }
                else if (_movement?.GruppoMovimentiId is not null)
                {
                    using var dialog = new MovimentoGroupDialog(_client, _movement, request);
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                }
                else
                {
                    await _client.SaveMovimento(_movement?.Id, request);
                }
                _busy = false;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception exception)
            {
                errorLabel.Text = exception.Message;
            }
            finally
            {
                _busy = false;
                saveButton.Enabled = true;
            }
        }
    }
}
