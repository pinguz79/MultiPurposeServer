using System.Globalization;
using System.Net;

using Finance.Desktop.Models;
using Finance.Desktop.Services;

namespace Finance.Desktop
{
    public partial class AccantonamentoDialog : Form
    {
        private readonly FinanceApiClient _client;
        private readonly Conto _conto;
        private readonly List<QuotaAccantonamento> _quotas;
        private bool _busy;
        private bool _quotaDirty;

        public AccantonamentoDialog(FinanceApiClient client, Conto conto, AccantonamentoConfiguration? configuration)
        {
            _client = client;
            _conto = conto;
            _quotas = configuration?.Quotas.ToList() ?? [];
            InitializeComponent();
            Text = $"Accantonamento — {conto.DisplayName}";
            snapshotInput.Value = (configuration?.SnapshotDate ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
            initialInput.Value = configuration?.InitialBalance ?? 0m;
            expectedInput.Value = configuration?.InitialExpected ?? 0m;
            dayInput.Value = configuration?.DayOfMonth ?? 31;
            endOfMonth.Checked = configuration?.DayOfMonth is null;
            dayInput.Enabled = !endOfMonth.Checked;
            quotaDateInput.Value = snapshotInput.Value;
            foreach (NumericUpDown input in new[] { initialInput, expectedInput, quotaInput, dayInput })
            {
                input.Enter += (_, _) => input.Select(0, input.Text.Length);
                input.KeyPress += (_, e) =>
                {
                    if (e.KeyChar == '.')
                    {
                        e.KeyChar = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator[0];
                    }
                };
            }
            RefreshQuotas();
            quotaDateInput.ValueChanged += (_, _) => _quotaDirty = true;
            quotaInput.ValueChanged += (_, _) => _quotaDirty = true;
        }

        private void RefreshQuotas()
        {
            quotaGrid.DataSource = _quotas.OrderBy(item => item.ValidFrom).ToList();
            quotaGrid.ClearSelection();
        }

        private void EndOfMonthChanged(object? sender, EventArgs e) => dayInput.Enabled = !endOfMonth.Checked;

        private void QuotaSelectionChanged(object? sender, EventArgs e)
        {
            if (quotaGrid.SelectedRows.Count == 1 && quotaGrid.SelectedRows[0].DataBoundItem is QuotaAccantonamento quota)
            {
                quotaDateInput.Value = quota.ValidFrom.ToDateTime(TimeOnly.MinValue);
                quotaInput.Value = quota.Amount;
                _quotaDirty = false;
            }
        }

        private void SetQuotaClick(object? sender, EventArgs e)
        {
            DateOnly date = DateOnly.FromDateTime(quotaDateInput.Value);
            int index = _quotas.FindIndex(item => item.ValidFrom == date);
            var quota = new QuotaAccantonamento(date, quotaInput.Value);
            if (index >= 0)
            {
                _quotas[index] = quota;
            }
            else
            {
                _quotas.Add(quota);
            }
            RefreshQuotas();
            _quotaDirty = false;
        }

        private void RemoveQuotaClick(object? sender, EventArgs e)
        {
            if (quotaGrid.SelectedRows.Count == 1 && quotaGrid.SelectedRows[0].DataBoundItem is QuotaAccantonamento quota)
            {
                _quotas.Remove(quota);
                RefreshQuotas();
            }
        }

        private async void SaveClick(object? sender, EventArgs e)
        {
            if (_busy)
            {
                return;
            }
            DateOnly snapshot = DateOnly.FromDateTime(snapshotInput.Value);
            if (_quotaDirty)
            {
                MessageBox.Show(this, "La quota modificata non è ancora nell'elenco. Premere Aggiungi / aggiorna quota prima di salvare.",
                    "Accantonamento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                setQuotaButton.Focus();
                return;
            }
            if (!_quotas.Any(item => item.ValidFrom <= snapshot))
            {
                MessageBox.Show(this, "Aggiungere almeno una quota con decorrenza non successiva alla fotografia. Premere Aggiungi / aggiorna quota per includerla nell'elenco.",
                    "Accantonamento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                quotaDateInput.Focus();
                return;
            }
            if (MessageBox.Show(this, $"La fotografia comprende tutto fino al {snapshot:dd/MM/yyyy} incluso.\n"
                + "I movimenti fino a quella data non saranno sommati nuovamente. Le quote non generano versamenti.\n\n"
                + "Salvare la fotografia e l'intera cronologia delle quote visualizzate?", "Conferma accantonamento",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }
            var request = new AccantonamentoConfiguration(snapshot, initialInput.Value, expectedInput.Value,
                endOfMonth.Checked ? null : decimal.ToInt32(dayInput.Value), [.. _quotas.OrderBy(item => item.ValidFrom)]);
            _busy = true;
            editorPanel.Enabled = false;
            saveButton.Enabled = false;
            cancelButton.Enabled = false;
            bool uncertain = false;
            try
            {
                await _client.SaveAccantonamento(_conto.Id, request);
                _busy = false;
                DialogResult = DialogResult.OK;
            }
            catch (Exception exception)
            {
                uncertain = exception is not FinanceApiException api || (int)api.StatusCode >= 500 || api.StatusCode == HttpStatusCode.RequestTimeout;
                MessageBox.Show(this, exception.Message + (uncertain ? "\nEsito incerto: chiudere e riaprire la configurazione per verificare il risultato prima di riprovare." : string.Empty),
                    "Accantonamento", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _busy = false;
                editorPanel.Enabled = !uncertain;
                saveButton.Enabled = !uncertain;
                cancelButton.Enabled = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            e.Cancel = _busy;
            base.OnFormClosing(e);
        }
    }
}
