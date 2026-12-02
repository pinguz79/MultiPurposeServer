using System.ComponentModel;
using System.Data;
using System.Data.Common;

using Skating.Core;
using Skating.Desktop.Common;

namespace Skating.Desktop.Choreographies
{
    internal sealed partial class ChoreographyForm : PopupForm
    {
        private readonly IRegistryStore _registry;
        private readonly IChoreographyStore _store;
        private readonly QuickSearchBar _search = new(true, "Nome coreografia o atleta");
        private IReadOnlyList<Choreography> _entries = [];
        private readonly OperatingMode _mode;
        private readonly Action<Guid>? _openScores;
        private readonly Func<string, bool> _confirmDelete;
        private readonly DataTable _table = new("Choreographies");
        private string _summary = string.Empty;

        private Guid? SelectedId => entriesGrid.CurrentRow?.DataBoundItem is DataRowView row ? row.Row.Field<Guid>(nameof(ChoreographyRow.Id)) : null;

        public ChoreographyForm(IRegistryStore registry, IChoreographyStore store,
            OperatingMode mode = OperatingMode.Registry, Action<Guid>? openScores = null,
            Func<string, bool>? confirmDelete = null)
        {
            _registry = registry;
            _store = store;
            _mode = mode;
            _openScores = openScores;
            _confirmDelete = confirmDelete ?? (message => MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes);
            InitializeComponent();
            Controls.Add(_search);
            _search.FilterChanged += (_, _) => RefreshRows();
            components ??= new Container();
            components.Add(_table);
            _table.Columns.Add(nameof(ChoreographyRow.Id), typeof(Guid));
            foreach (DataGridViewColumn column in entriesGrid.Columns)
            {
                _table.Columns.Add(column.DataPropertyName, typeof(string));
            }

            entriesGrid.DataSource = _table.DefaultView;
            entriesGrid.SetDoubleBuffered();
            // La durata visualizzata m:ss non deve essere ordinata come testo.
            entriesGrid.DisableFilterAndSort(durationColumn);
            entriesGrid.DataBindingComplete += EntriesGridDataBindingComplete;
            OperatingModeAppearance.Apply(this, mode);
            newButton.Visible = mode == OperatingMode.Registry;
            deleteButton.Visible = mode == OperatingMode.Registry;
            editButton.Text = mode == OperatingMode.Registry ? "Modifica..." : "Scheda voti...";
        }

        private void ChoreographyFormShown(object? sender, EventArgs e) => RefreshRows();

        private void RefreshButtonClick(object? sender, EventArgs e) => RefreshRows();

        private void ResetViewButtonClick(object? sender, EventArgs e) => entriesGrid.CleanFilterAndSort();

        private void EntriesGridDataBindingComplete(object? sender, DataGridViewBindingCompleteEventArgs e) => summaryLabel.Text = $"{entriesGrid.Rows.Count} visibili / {_summary}";

        private void RefreshRows()
        {
            try
            {
                var selectedId = SelectedId;
                _entries = _store.GetChoreographies();
                _search.SetSchools(_registry.GetSchools());
                var schools = _registry.GetSchools().ToDictionary(entry => entry.Id, entry => entry.Name);
                var disciplines = _registry.GetDisciplines().ToDictionary(entry => entry.Id, entry => entry.Name);
                var categories = _registry.GetCategories().ToDictionary(entry => entry.Id, entry => entry.Name);
                var levels = _registry.GetLevels().ToDictionary(entry => entry.Id, entry => entry.Name);
                var athletes = _registry.GetAthletes().ToDictionary(entry => entry.Id, entry => $"{entry.LastName} {entry.FirstName}");
                List<ChoreographyRow> rows = [.. _entries.Select(entry => new ChoreographyRow(entry.Id, entry.Name, schools[entry.SchoolId], disciplines[entry.DisciplineId],
                    categories[entry.CategoryId], levels[entry.LevelId], CompositionName(entry.Composition), $"{entry.DurationSeconds / 60}:{entry.DurationSeconds % 60:00}",
                    string.Join(", ", entry.AthleteIds.Select(id => athletes[id]))))];
                rows = FilterRows(rows);
                _table.BeginLoadData();
                try
                {
                    _table.Clear();
                    foreach (var entry in rows)
                    {
                        _table.Rows.Add(entry.Id, entry.Name, entry.School, entry.Discipline, entry.Category, entry.Level, entry.Composition, entry.Duration, entry.Athletes);
                    }
                }
                finally
                {
                    _table.EndLoadData();
                }

                foreach (DataGridViewRow row in entriesGrid.Rows)
                {
                    if (row.DataBoundItem is DataRowView entry && entry.Row.Field<Guid>(nameof(ChoreographyRow.Id)) == selectedId)
                    {
                        entriesGrid.CurrentCell = row.Cells[0];
                        break;
                    }
                }

                var participants = _entries.SelectMany(entry => entry.AthleteIds).Distinct().Count();
                var multipleSchools = _entries.SelectMany(entry => entry.AthleteIds.Select(id => (Athlete: id, School: entry.SchoolId)))
                    .GroupBy(entry => entry.Athlete).Count(group => group.Select(entry => entry.School).Distinct().Count() > 1);
                _summary = $"{_entries.Count} coreografie — {participants} atleti partecipanti distinti / {athletes.Count} in anagrafica — {multipleSchools} atleti rappresentano più scuole";
                summaryLabel.Text = $"{entriesGrid.Rows.Count} visibili / {_summary}";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, $"Impossibile aggiornare le coreografie.\r\n\r\n{exception.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private List<ChoreographyRow> FilterRows(List<ChoreographyRow> rows)
        {
            var schoolMembers = _entries.Where(entry => entry.SchoolId == _search.SchoolId).Select(entry => entry.Id).ToHashSet();
            return [.. rows.Where(row => _search.Matches($"{row.Name} {row.Athletes}") && (_search.SchoolId is null || schoolMembers.Contains(row.Id)))];
        }

        internal static string CompositionName(CompositionKind composition) => composition switch
        {
            CompositionKind.Solo => "Assolo",
            CompositionKind.Duo => "Duo",
            CompositionKind.Group => "Gruppo",
            _ => throw new ArgumentOutOfRangeException(nameof(composition)),
        };

        private void NewButtonClick(object? sender, EventArgs e) => Edit(null);

        private void DeleteButtonClick(object? sender, EventArgs e)
        {
            if (SelectedId is not Guid id)
            {
                return;
            }

            var entry = _entries.Single(entry => entry.Id == id);
            if (!_confirmDelete($"Eliminare la coreografia «{entry.Name}» e rimuoverla dalla scaletta? Gli atleti saranno conservati. L'eventuale blocco interessato dovrà essere riconfermato."))
            {
                return;
            }

            try
            {
                _store.DeleteChoreography(id);
                RefreshRows();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, $"Eliminazione non completata.\r\n\r\n{exception.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditButtonClick(object? sender, EventArgs e)
        {
            if (SelectedId is Guid id)
            {
                if (_mode == OperatingMode.Registry)
                {
                    Edit(_entries.Single(entry => entry.Id == id));
                    return;
                }

                try
                {
                    _openScores?.Invoke(id);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or DbException or IOException or UnauthorizedAccessException)
                {
                    MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void EntriesGridCellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                entriesGrid.CurrentCell = entriesGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];
                EditButtonClick(sender, EventArgs.Empty);
            }
        }

        private void Edit(Choreography? entry)
        {
            using var dialog = new ChoreographyDialog(_registry, _store, entry);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                RefreshRows();
            }
        }
    }
}
