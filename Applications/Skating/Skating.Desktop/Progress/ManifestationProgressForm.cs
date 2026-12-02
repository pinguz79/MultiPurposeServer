using System.Data.Common;

using Skating.Core;
using Skating.Desktop.Common;

namespace Skating.Desktop.Progress
{
    internal sealed class ManifestationProgressForm : PopupForm
    {
        private readonly IRaceStore _store;
        private readonly IRegistryStore _registry;
        private readonly Action<RaceKey> _openRanking;
        private readonly ComboBox _grouping = new() { Name = "groupingComboBox", DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        private readonly DataGridView _groups = CreateGrid("groupsGrid");
        private readonly DataGridView _races = CreateGrid("racesGrid");
        private readonly Label _summary = new() { Name = "summaryLabel", Dock = DockStyle.Top, Height = 50, Padding = new Padding(8) };
        private readonly Button _open = new() { Name = "openRankingButton", Text = "Apri classifica...", AutoSize = true };
        private IReadOnlyList<RaceProgressRow> _rows = [];

        public ManifestationProgressForm(IRaceStore store, IRegistryStore registry, Action<RaceKey> openRanking)
        {
            _store = store;
            _registry = registry;
            _openRanking = openRanking;
            Text = "Avanzamento manifestazione";
            ClientSize = new Size(1120, 700);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterParent;
            _grouping.Items.AddRange(["Categoria", "Disciplina", "Livello"]);
            _grouping.SelectedIndex = 0;
            _grouping.SelectedIndexChanged += (_, _) => RenderGroups();
            var refresh = new Button { Name = "refreshButton", Text = "Aggiorna", AutoSize = true };
            refresh.Click += (_, _) => Reload();
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
            toolbar.Controls.Add(new Label { Text = "Raggruppa per", AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
            toolbar.Controls.AddRange([_grouping, refresh]);
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Size = new Size(1120, 550), SplitterDistance = 250 };
            split.Panel1.Controls.Add(_groups);
            split.Panel2.Controls.Add(_races);
            var detailToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) };
            detailToolbar.Controls.Add(new Label { Text = "Gare della voce selezionata", AutoSize = true, Margin = new Padding(3, 7, 12, 3) });
            detailToolbar.Controls.Add(_open);
            split.Panel2.Controls.Add(detailToolbar);
            Controls.Add(split);
            Controls.Add(_summary);
            Controls.Add(toolbar);
            _groups.SelectionChanged += (_, _) => RenderRaces();
            _races.SelectionChanged += (_, _) => _open.Enabled = _races.CurrentRow?.Tag is RaceProgressRow;
            _open.Click += (_, _) => OpenRanking();
            _races.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    _races.CurrentCell = _races.Rows[e.RowIndex].Cells[0];
                    OpenRanking();
                }
            };
            OperatingModeAppearance.Apply(this, OperatingMode.Competition);
            Reload();
        }

        private static DataGridView CreateGrid(string name)
        {
            var grid = new DataGridView
            {
                Name = name, Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            };
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            foreach (var title in new[] { "Voce", "Schede gestite / totale", "Da gestire", "Gare chiuse / totale", "Stato" })
            {
                var index = grid.Columns.Add(title, title);
                grid.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
                grid.Columns[index].FillWeight = index is 0 or 4 ? 190 : 100;
            }
            return grid;
        }

        private void Reload()
        {
            try
            {
                var disciplines = _registry.GetDisciplines().ToDictionary(entry => entry.Id, entry => entry.Name);
                var categories = _registry.GetCategories().ToDictionary(entry => entry.Id, entry => entry.Name);
                var levels = _registry.GetLevels().ToDictionary(entry => entry.Id, entry => entry.Name);
                _rows = [.. _store.GetRaces().Select(race => new RaceProgressRow(_store.GetRanking(race.Key),
                    disciplines[race.Key.DisciplineId], categories[race.Key.CategoryId], levels[race.Key.LevelId]))];
                RenderGroups();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RenderGroups()
        {
            var selected = (_groups.CurrentRow?.Tag as ProgressGroupRow)?.Id;
            var groups = _rows.GroupBy(row => _grouping.SelectedIndex switch
            {
                1 => (row.Ranking.Key.DisciplineId, row.Discipline),
                2 => (row.Ranking.Key.LevelId, row.Level),
                _ => (row.Ranking.Key.CategoryId, row.Category),
            }).Select(group => new ProgressGroupRow(group.Key.Item1, group.Key.Item2, [.. group.OrderBy(row => row.Name)])).OrderBy(group => group.Name);
            _groups.Rows.Clear();
            foreach (var group in groups)
            {
                var row = AddRow(_groups, group.Name, group.Counts, group);
                if (group.Id == selected)
                {
                    _groups.CurrentCell = row.Cells[0];
                }
            }
            var counts = ProgressCounts.FromRankings(_rows.Select(row => row.Ranking));
            _summary.Text = _rows.Count == 0 ? "Nessuna gara disponibile. Inserire le coreografie per vedere l'avanzamento."
                : $"Totale manifestazione: {counts.HandledEntries}/{counts.TotalEntries} schede gestite — {counts.ClosedRaces}/{counts.TotalRaces} gare chiuse.\r\n"
                    + "Gestite = confermate, non presentate o squalificate. Non indica la fine delle esibizioni sul palco.";
            RenderRaces();
        }

        private void RenderRaces()
        {
            var selected = (_races.CurrentRow?.Tag as RaceProgressRow)?.Ranking.Key;
            _races.Rows.Clear();
            if (_groups.CurrentRow?.Tag is ProgressGroupRow group)
            {
                foreach (var race in group.Races)
                {
                    var row = AddRow(_races, race.Name, race.Counts, race);
                    if (race.Counts.SheetsCompleted && !race.Ranking.IsClosed && race.Ranking.HasPodiumTies)
                    {
                        row.Cells["Stato"].Value = "Schede completate — parità sul podio";
                    }
                    if (race.Ranking.Key == selected)
                    {
                        _races.CurrentCell = row.Cells[0];
                    }
                }
            }
            _open.Enabled = _races.CurrentRow?.Tag is RaceProgressRow;
        }

        private static DataGridViewRow AddRow(DataGridView grid, string name, ProgressCounts counts, object entry)
        {
            var status = counts.IsConcluded ? "Concluso" : counts.SheetsCompleted ? "Schede completate — gare da chiudere" : "In corso";
            var row = grid.Rows[grid.Rows.Add(name, $"{counts.HandledEntries} / {counts.TotalEntries}", counts.PendingEntries, $"{counts.ClosedRaces} / {counts.TotalRaces}", status)];
            row.Tag = entry;
            row.DefaultCellStyle.BackColor = counts.IsConcluded ? Color.Honeydew : counts.SheetsCompleted ? Color.LemonChiffon : Color.White;
            row.Cells["Stato"].ToolTipText = status;
            return row;
        }

        private void OpenRanking()
        {
            if (_races.CurrentRow?.Tag is not RaceProgressRow race)
            {
                return;
            }
            try
            {
                _openRanking(race.Ranking.Key);
                Reload();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
