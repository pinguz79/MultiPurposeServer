using Skating.Core;

namespace Skating.Desktop.Common
{
    internal sealed class QuickSearchBar : FlowLayoutPanel
    {
        private readonly TextBox _search = new() { Name = "quickSearchTextBox", Width = 260, PlaceholderText = "Cerca..." };
        private readonly ComboBox _school = new() { Name = "schoolFilterComboBox", Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = nameof(SearchSchoolChoice.Name) };
        private bool _updating;

        public Guid? SchoolId => (_school.SelectedItem as SearchSchoolChoice)?.Id;

        public event EventHandler? FilterChanged;

        public QuickSearchBar(bool schools = false, string placeholder = "Cerca...")
        {
            Name = "quickSearchBar";
            AutoSize = true;
            Dock = DockStyle.Top;
            Padding = new Padding(5);
            _search.PlaceholderText = placeholder;
            Controls.Add(new Label { Text = "Cerca", AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
            Controls.Add(_search);
            if (schools)
            {
                Controls.Add(new Label { Text = "Scuola", AutoSize = true, Margin = new Padding(12, 7, 3, 3) });
                Controls.Add(_school);
            }
            var clear = new Button { Name = "clearSearchButton", Text = "Azzera ricerca", AutoSize = true };
            Controls.Add(clear);
            _search.TextChanged += (_, _) => NotifyChanged();
            _school.SelectedIndexChanged += (_, _) => NotifyChanged();
            clear.Click += (_, _) =>
            {
                _updating = true;
                _search.Clear();
                if (_school.Items.Count > 0)
                {
                    _school.SelectedIndex = 0;
                }
                _updating = false;
                NotifyChanged();
            };
        }

        public bool Matches(string text) => _search.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .All(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));

        public void SetSchools(IReadOnlyList<School> schools, bool includeUnassigned = false)
        {
            var selected = SchoolId;
            _updating = true;
            try
            {
                _school.Items.Clear();
                _school.Items.Add(new SearchSchoolChoice(null, "Tutte le scuole"));
                if (includeUnassigned)
                {
                    _school.Items.Add(new SearchSchoolChoice(Guid.Empty, "Senza coreografie"));
                }
                _school.Items.AddRange([.. schools.OrderBy(school => school.Name).Select(school => new SearchSchoolChoice(school.Id, school.Name))]);
                _school.SelectedItem = _school.Items.Cast<SearchSchoolChoice>().FirstOrDefault(choice => choice.Id == selected) ?? _school.Items[0];
            }
            finally
            {
                _updating = false;
            }
        }

        private void NotifyChanged()
        {
            if (!_updating)
            {
                FilterChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
