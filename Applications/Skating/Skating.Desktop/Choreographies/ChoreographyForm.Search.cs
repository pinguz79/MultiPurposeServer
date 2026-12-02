namespace Skating.Desktop.Choreographies
{
    internal sealed partial class ChoreographyForm
    {
        private List<ChoreographyRow> FilterRows(List<ChoreographyRow> rows)
        {
            var schoolMembers = _entries.Where(entry => entry.SchoolId == _search.SchoolId).Select(entry => entry.Id).ToHashSet();
            return [.. rows.Where(row => _search.Matches($"{row.Name} {row.Athletes}") && (_search.SchoolId is null || schoolMembers.Contains(row.Id)))];
        }
    }
}
