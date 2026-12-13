using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModulesApp.Models.History;

[Table("HistoryRecord")]
[PrimaryKey(nameof(HistoryKeyId), nameof(BucketStart))]
public class DbHistoryRecord
{
    public long HistoryKeyId { get; set; }
    [ForeignKey(nameof(HistoryKeyId))]
    public DbHistoryKey HistoryKey { get; set; } = default!;

    // UTC start of the bucket
    public DateTime BucketStart { get; set; }

    public double Sum { get; set; }
    public int Count { get; set; }
    public double Min { get; set; }
    public double Max { get; set; }
    public double Last { get; set; }

    public double Average => Count == 0 ? 0 : Sum / Count;
}
