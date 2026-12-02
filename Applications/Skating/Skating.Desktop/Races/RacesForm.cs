using System.ComponentModel;
using System.Data;
using System.Data.Common;

using Skating.Core;
using Skating.Desktop.Common;
using Skating.Desktop.Rankings;

namespace Skating.Desktop.Races
{
    internal sealed partial class RacesForm : PopupForm
    {
        private readonly IRegistryStore _registry;
        private readonly IChoreographyStore _choreographies;
        private readonly IRaceStore _store;
        private readonly Action<int>? _openScores;
        private readonly OperatingMode _mode;
        private IReadOnlyList<Race> _races = [];
        private readonly DataTable _table = new("Races");
        private IReadOnlyDictionary<RaceKey, string> _colors = new Dictionary<RaceKey, string>();
        private string _summary = string.Empty;

        private RaceRow? SelectedRow => GetEntry(entriesGrid.CurrentRow);

        public RacesForm(IRegistryStore registry, IChoreographyStore choreographies, IRaceStore store,
            Action<int>? openScores = null, OperatingMode mode = OperatingMode.Registry)
        {
            _registry = registry;
            _choreographies = choreographies;
            _store = store;
            _openScores = openScores;
            _mode = mode;
            InitializeComponent();
            components ??= new Container();
            components.Add(_table);
            _table.Columns.Add("Entry", typeof(RaceRow));
            foreach (DataGridViewColumn column in entriesGrid.Columns)
            {
                var type = column == countColumn || column == judgesColumn ? typeof(int) : typeof(string);
                _table.Columns.Add(column.DataPropertyName, type);
            }

            entriesGrid.DataSource = _table.DefaultView;
            entriesGrid.SetDoubleBuffered();
            entriesGrid.DataBindingComplete += EntriesGridDataBindingComplete;
            OperatingModeAppearance.Apply(this, mode);
            juryButton.Visible = mode == OperatingMode.Registry;
            var rankingButton = new Button { Text = "Classifica...", AutoSize = true };
            rankingButton.Click += (_, _) => OpenRanking();
            actionsPanel.Controls.Add(rankingButton);
            var colorsButton = new Button { Text = "Colori e legenda...", AutoSize = true };
            colorsButton.Click += (_, _) =>
            {
                using var dialog = new RaceColorsForm(_store, _registry);
                dialog.ShowDialog(this);
                RefreshRows();
            };
            actionsPanel.Controls.Add(colorsButton);
            var resetViewButton = new Button { Name = "resetViewButton", Text = "Azzera filtri e ordinamento", AutoSize = true };
            resetViewButton.Click += (_, _) => entriesGrid.CleanFilterAndSort();
            actionsPanel.Controls.Add(resetViewButton);
        }

        private void RacesFormShown(object? sender, EventArgs e) => RefreshRows();

        private void RefreshButtonClick(object? sender, EventArgs e) => RefreshRows();

        private static RaceRow? GetEntry(DataGridViewRow? row) => row?.DataBoundItem is DataRowView view ? view.Row.Field<RaceRow>("Entry") : null;

        private void EntriesGridDataBindingComplete(object? sender, DataGridViewBindingCompleteEventArgs e)
        {
            foreach (DataGridViewRow row in entriesGrid.Rows)
            {
                if (GetEntry(row) is RaceRow entry)
                {
                    row.Cells[0].Style.BackColor = Color.Empty;
                    row.Cells[0].Style.ForeColor = Color.Empty;
                    row.Cells[0].ToolTipText = string.Empty;
                    RaceColorAppearance.Apply(row.Cells[0], entry.Key, _colors);
                }
            }

            summaryLabel.Text = $"{entriesGrid.Rows.Count} visibili / {_summary}";
        }

        private void RefreshRows()
        {
            try
            {
                var selected = SelectedRow?.Key;
                _races = _store.GetRaces();
                var disciplines = _registry.GetDisciplines().ToDictionary(entry => entry.Id, entry => entry.Name);
                var categories = _registry.GetCategories().ToDictionary(entry => entry.Id, entry => entry.Name);
                var levels = _registry.GetLevels().ToDictionary(entry => entry.Id);
                var criteria = _registry.GetCriteria();
                var proCategories = _races.Where(race => levels[race.Key.LevelId].IsPro).Select(race => race.Key.CategoryId).Distinct().Count();
                List<RaceRow> rows = [.. _races.Select(race => new RaceRow(race.Key, disciplines[race.Key.DisciplineId], categories[race.Key.CategoryId], levels[race.Key.LevelId].Name,
                    race.ChoreographyIds.Count, race.JudgeIds.Count, race.HasCustomJury ? "Personalizzata" : "Tutti i giudici",
                    criteria.Count == 0 ? "Mancano criteri" : race.JudgeIds.Count < 3 ? "Giuria da completare" : proCategories > 1 && levels[race.Key.LevelId].IsPro ? "Verificare categoria unica PRO" : "Configurata"))
                    .OrderBy(row => row.Discipline).ThenBy(row => row.Category).ThenBy(row => row.Level)];
                _colors = _store.GetColors();
                _table.BeginLoadData();
                try
                {
                    _table.Clear();
                    foreach (var entry in rows)
                    {
                        _table.Rows.Add(entry, entry.Discipline, entry.Category, entry.Level, entry.Choreographies, entry.Judges, entry.Jury, entry.Status);
                    }
                }
                finally
                {
                    _table.EndLoadData();
                }

                foreach (DataGridViewRow row in entriesGrid.Rows)
                {
                    if (GetEntry(row) is RaceRow entry && entry.Key == selected)
                    {
                        entriesGrid.CurrentCell = row.Cells[0];
                    }
                }

                _summary = $"{rows.Count} gare — Criteri comuni: {string.Join(", ", criteria.Select(criterion => criterion.Name))}\r\nClassifica sempre disponibile; chiusura esplicita dopo la conferma delle esibizioni.";
                summaryLabel.Text = $"{entriesGrid.Rows.Count} visibili / {_summary}";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, $"Impossibile caricare le gare.\r\n\r\n{exception.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void JuryButtonClick(object? sender, EventArgs e)
        {
            if (SelectedRow is not RaceRow row)
            {
                return;
            }

            try
            {
                var race = _races.Single(entry => entry.Key == row.Key);
                var names = _choreographies.GetChoreographies().Where(entry => race.ChoreographyIds.Contains(entry.Id)).Select(entry => entry.Name);
                using var dialog = new JuryDialog(_registry, _store, race, $"{row.Discipline} / {row.Category} / {row.Level}", names);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshRows();
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, $"Impossibile aprire la giuria.\r\n\r\n{exception.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenRanking()
        {
            if (SelectedRow is not RaceRow row)
            {
                return;
            }

            try
            {
                using var dialog = new RankingForm(_store, _registry, _choreographies, row.Key, $"{row.Discipline} / {row.Category} / {row.Level}", _openScores);
                dialog.ShowDialog(this);
                RefreshRows();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EntriesGridCellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                entriesGrid.CurrentCell = entriesGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];
                if (_mode == OperatingMode.Competition)
                {
                    OpenRanking();
                }
                else
                {
                    JuryButtonClick(sender, EventArgs.Empty);
                }
            }
        }
    }
}
