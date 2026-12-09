using System.Data.Common;

using Skating.Core;
using Skating.Desktop.Choreographies;
using Skating.Desktop.Common;
using Skating.Desktop.Configuration;
using Skating.Desktop.Races;
using Skating.Desktop.Registry;
using Skating.Desktop.Scoring;

namespace Skating.Desktop.Scheduling
{
    internal sealed class ScheduleForm : PopupForm
    {
        private readonly IPerformanceStore _store;
        private readonly IRegistryStore _registry;
        private readonly IChoreographyStore _choreographies;
        private readonly ScorePreferencesStore _preferences;
        private readonly IRaceStore? _races;
        private readonly Func<string, bool> _confirm;
        private readonly DataGridView _grid = new()
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };
        private readonly NumericUpDown _size = new() { Minimum = 1, Maximum = 999, Value = 20, Width = 65 };
        private readonly ComboBox _proximity = new() { Name = "proximityCombo", DropDownStyle = ComboBoxStyle.DropDownList, Width = 50 };
        private readonly Button _prepare;
        private readonly Button _confirmBlocks;
        private readonly Button _start;
        private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 42 };
        private readonly TextBox _warningDetails = new() { Dock = DockStyle.Bottom, Height = 65, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, TabStop = false };

        public ScheduleForm(IPerformanceStore store, IRegistryStore registry,
            IChoreographyStore choreographies, ScorePreferencesStore preferences, IRaceStore? races = null,
            OperatingMode mode = OperatingMode.Registry, Func<string, bool>? confirm = null)
        {
            _store = store;
            _registry = registry;
            _choreographies = choreographies;
            _preferences = preferences;
            _races = races;
            _confirm = confirm ?? (message => MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes);
            Text = "Scaletta e votazioni";
            ClientSize = new Size(1100, 650);
            StartPosition = FormStartPosition.CenterParent;
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
            toolbar.Controls.Add(new Label { Text = "Esibizioni per blocco", AutoSize = true });
            toolbar.Controls.Add(_size);
            _prepare = AddAction(toolbar, "Prepara blocchi", PrepareBlocks);
            AddAction(toolbar, "↑", () => _store.Move(Selected().ChoreographyId, -1));
            AddAction(toolbar, "↓", () => _store.Move(Selected().ChoreographyId, 1));
            _confirmBlocks = AddAction(toolbar, "Conferma blocchi", () =>
            {
                if (Ask("Confermare i blocchi? Numeri e appartenenza ai blocchi diventeranno stabili."))
                {
                    _store.ConfirmBlocks();
                }
            });
            _start = AddAction(toolbar, "Avvia manifestazione", () =>
            {
                if (Ask("Avviare la manifestazione? Non sarà più possibile modificare i criteri o aggiungere giudici."))
                {
                    _store.Start();
                }
            });
            Action openScores = () =>
            {
                var block = Selected().Block;
                _store.OpenPage(block);
                using var dialog = new ScoreEntryForm(_store, _registry, _choreographies, block, _preferences, races: races);
                OperatingModeAppearance.Apply(dialog, OperatingMode.Competition);
                dialog.ShowDialog(this);
            };
            AddAction(toolbar, "Scheda voti…", openScores);
            AddAction(toolbar, "Ritira atleta…", () =>
            {
                using var dialog = new AthleteWithdrawalDialog(_registry);
                OperatingModeAppearance.Apply(dialog, mode);
                dialog.ShowDialog(this);
            });
            toolbar.Controls.Add(new Label { Text = "Avvisa entro N esibizioni interposte", AutoSize = true });
            _proximity.Items.AddRange([2, 3]);
            _proximity.SelectedIndex = 0;
            _proximity.SelectedIndexChanged += (_, _) => RefreshSchedule();
            toolbar.Controls.Add(_proximity);
            _grid.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0)
                {
                    return;
                }

                _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
                Execute(() =>
                {
                    if (mode == OperatingMode.Competition)
                    {
                        openScores();
                    }
                    else
                    {
                        var choreography = _choreographies.GetChoreographies().Single(entry => entry.Id == Selected().ChoreographyId);
                        using var dialog = new ChoreographyDialog(_registry, _choreographies, choreography);
                        dialog.ShowDialog(this);
                    }
                });
            };
            Controls.Add(_grid);
            Controls.Add(_warningDetails);
            Controls.Add(_status);
            Controls.Add(toolbar);
            OperatingModeAppearance.Apply(this, mode);
            _size.Value = Math.Clamp(_store.GetSchedule().BlockSize, (int)_size.Minimum, (int)_size.Maximum);
            _size.ValueChanged += (_, _) => RefreshSchedule();
            _grid.SelectionChanged += (_, _) => ShowWarnings();
            RefreshSchedule();
        }

        private void PrepareBlocks()
        {
            var schedule = _store.GetSchedule();
            if (schedule.IsStarted)
            {
                throw new InvalidOperationException("La manifestazione è avviata: non è possibile rigenerare i blocchi.");
            }

            if (schedule.Performances.Count > 0 && !Ask("Rigenerare numeri e blocchi in base alla scaletta? Le conferme precedenti saranno revocate. L'ordine sarà conservato: eventuali schede già distribuite dovranno essere sostituite."))
            {
                return;
            }

            _store.Prepare((int)_size.Value);
        }

        private Performance Selected() => _grid.CurrentRow?.Tag as Performance ?? throw new InvalidOperationException("Selezionare un'esibizione.");

        private bool Ask(string message) => _confirm(message);

        private void ShowWarnings()
        {
            _warningDetails.Text = _grid.CurrentRow is DataGridViewRow row
                ? $"Atleti: {row.Cells["Atleti"].Value}\r\n{row.Cells["Avvisi vicinanza"].Value}"
                : string.Empty;
        }

        private Button AddAction(FlowLayoutPanel toolbar, string text, Action action)
        {
            var button = new Button { Text = text, AutoSize = true };
            button.Click += (_, _) => Execute(action);
            toolbar.Controls.Add(button);
            return button;
        }

        private void Execute(Action action)
        {
            try
            {
                action();
                RefreshSchedule();
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or DbException or IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RefreshSchedule()
        {
            var selectedId = (_grid.CurrentRow?.Tag as Performance)?.ChoreographyId;
            var schedule = _store.GetSchedule();
            var choreographies = _choreographies.GetChoreographies().ToDictionary(entry => entry.Id);
            var disciplines = _registry.GetDisciplines().ToDictionary(entry => entry.Id, entry => entry.Name);
            var categories = _registry.GetCategories().ToDictionary(entry => entry.Id, entry => entry.Name);
            var levels = _registry.GetLevels().ToDictionary(entry => entry.Id, entry => entry.Name);
            var colors = _races?.GetColors();
            var athletes = _registry.GetAthletes().ToDictionary(item => item.Id, item => $"{item.LastName} {item.FirstName}");
            var conflicts = ScheduleConflictCalculator.Calculate(schedule.Performances, choreographies, (int)_proximity.SelectedItem!);
            _grid.Rows.Clear();
            if (_grid.Columns.Count == 0)
            {
                foreach (var title in new[] { "Posizione scaletta", "Numero scheda", "Blocco", "Coreografia", "Gara", "Stato blocco", "Atleti", "Avvisi vicinanza" })
                {
                    var columnIndex = _grid.Columns.Add(title, title);
                    _grid.Columns[columnIndex].SortMode = DataGridViewColumnSortMode.NotSortable;
                }
                _grid.Columns[6].DisplayIndex = 4;
                _grid.Columns[0].FillWeight = _grid.Columns[1].FillWeight = _grid.Columns[2].FillWeight = 45;
                _grid.Columns[6].FillWeight = 130;
                _grid.Columns[7].FillWeight = 170;
                _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            }

            var needsPreparation = !schedule.IsStarted && (schedule.NeedsPreparation || _size.Value != schedule.BlockSize);
            foreach (var entry in schedule.Performances)
            {
                var choreography = choreographies[entry.ChoreographyId];
                var race = $"{disciplines[choreography.DisciplineId]} / {categories[choreography.CategoryId]} / {levels[choreography.LevelId]}";
                var row = _grid.Rows[_grid.Rows.Add(entry.Order, entry.Number, entry.Block, choreography.Name,
                    race, needsPreparation ? "Da rigenerare" : schedule.ConfirmedBlocks.Contains(entry.Block) ? "Confermato" : "Da confermare",
                    string.Join(", ", choreography.AthleteIds.Select(id => athletes[id])))];
                var warnings = conflicts.Where(item => item.FirstChoreographyId == choreography.Id || item.SecondChoreographyId == choreography.Id).Select(item =>
                {
                    var otherId = item.FirstChoreographyId == choreography.Id ? item.SecondChoreographyId : item.FirstChoreographyId;
                    var position = schedule.Performances.Single(performance => performance.ChoreographyId == otherId).Order;
                    return $"Pos. {position} — {choreographies[otherId].Name} ({item.InterposedPerformances} interposte): {string.Join(", ", item.AthleteIds.Select(id => athletes[id]))}";
                });
                var warning = string.Join(Environment.NewLine, warnings);
                row.Cells["Avvisi vicinanza"].Value = warning;
                row.Cells["Avvisi vicinanza"].ToolTipText = warning;
                row.Cells["Atleti"].ToolTipText = row.Cells["Atleti"].Value?.ToString();
                if (warning.Length > 0)
                {
                    row.Cells["Avvisi vicinanza"].Style.ForeColor = Color.Firebrick;
                    row.Cells["Avvisi vicinanza"].Style.BackColor = Color.LightYellow;
                }
                row.Tag = entry;
                if (colors is not null)
                {
                    RaceColorAppearance.Apply(row.Cells[4], new RaceKey(choreography.DisciplineId, choreography.CategoryId, choreography.LevelId), colors);
                }
                if (entry.ChoreographyId == selectedId)
                {
                    _grid.CurrentCell = row.Cells[0];
                }
            }

            _size.Enabled = _prepare.Enabled = !schedule.IsStarted;
            _confirmBlocks.Enabled = !needsPreparation && schedule.Performances.Count > 0;
            _start.Enabled = !schedule.IsStarted && !needsPreparation && schedule.Performances.Count > 0
                && schedule.Performances.All(entry => schedule.ConfirmedBlocks.Contains(entry.Block));
            _status.ForeColor = needsPreparation ? Color.Firebrick : SystemColors.ControlText;
            _status.Text = schedule.IsStarted ? "Manifestazione avviata: gli spostamenti cambiano solo la posizione in scaletta. Numeri e blocchi delle schede restano stabili."
                : needsPreparation ? "Blocchi da rigenerare: riordinare la scaletta, scegliere la capienza e premere Prepara blocchi. Poi confermare e avviare."
                : "Riordinare la scaletta e preparare nuovamente i blocchi dopo gli spostamenti. Confermare i blocchi prima dell'avvio.";
            ShowWarnings();
        }
    }
}
