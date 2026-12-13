using Microsoft.EntityFrameworkCore;
using ModulesApp.Models.BackgroundServices;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModulesApp.Models.History;

public enum HistoryInterval
{
    Minute1 = 1,
    Minutes2 = 2,
    Minutes5 = 5,
    Minutes10 = 10,
    Minutes30 = 30,
    Hour1 = 60,
    Hours4 = 240,
    Hours12 = 720,
    Hours24 = 1440,
}

[Table("HistorySettings")]
public class DbHistorySettings
{
    [Key]
    public long Id { get; set; }

    public long? ModuleId { get; set; }
    [ForeignKey(nameof(ModuleId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public DbModule? Module { get; set; }

    public long? BackgroundServiceId { get; set; }
    [ForeignKey(nameof(BackgroundServiceId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public DbBackgroundService? BackgroundService { get; set; }

    public HistoryInterval Interval { get; set; } = HistoryInterval.Minutes10;
    public int? RetentionDays { get; set; }
    public bool Enabled { get; set; } = true;

    public ICollection<DbHistoryKey> Keys { get; set; } = [];
}
