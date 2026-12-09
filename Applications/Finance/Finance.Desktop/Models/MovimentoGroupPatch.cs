using System.Text.Json.Serialization;

namespace Finance.Desktop.Models
{
    public sealed record MovimentoGroupPatch(DateOnly? Date, string? Description, string? Formula, string? CategoryName, bool? ClearCategory, string? ContoName)
    {
        [JsonIgnore]
        public bool HasChanges => Date is not null || Description is not null || Formula is not null || CategoryName is not null || ClearCategory is not null || ContoName is not null;
    }
}
