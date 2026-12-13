using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModulesApp.Models.History;

[Table("HistoryKey")]
[Index(nameof(HistorySettingsId), nameof(Key), IsUnique = true)]
public class DbHistoryKey
{
    [Key]
    public long Id { get; set; }

    public long HistorySettingsId { get; set; }
    [ForeignKey(nameof(HistorySettingsId))]
    public DbHistorySettings HistorySettings { get; set; } = default!;

    public string Key { get; set; } = default!;
    public bool Enabled { get; set; } = true;
}
