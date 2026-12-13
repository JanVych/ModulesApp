using Microsoft.EntityFrameworkCore;
using ModulesApp.Data;
using ModulesApp.Helpers;
using ModulesApp.Models.History;
using Npgsql;

namespace ModulesApp.Services.Data;

public class HistoryRepository
{
    // larger values are sensor errors, they could overflow Sum and fail the upsert for all keys
    private const double _maxValue = 1e15;

    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;

    private readonly NotifyService _notifyService;

    public HistoryRepository(IDbContextFactory<AppDbContext> dbContextFactory, NotifyService notifyService)
    {
        _dbContextFactory = dbContextFactory;
        _notifyService = notifyService;
    }

    public async Task RecordModuleAsync(long moduleId, IReadOnlyDictionary<string, object?> data)
    {
        await RecordAsync(moduleId, null, data);
    }

    public async Task RecordBackgroundServiceAsync(long backgroundServiceId, IReadOnlyDictionary<string, object?> data)
    {
        await RecordAsync(null, backgroundServiceId, data);
    }

    // Merges the selected numeric values into the current bucket. History is not critical, errors are only logged.
    private async Task RecordAsync(long? moduleId, long? backgroundServiceId, IReadOnlyDictionary<string, object?> data)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync();
            var settings = await context.HistorySettings
                .AsNoTracking()
                .Where(x => x.ModuleId == moduleId && x.BackgroundServiceId == backgroundServiceId && x.Enabled)
                .Include(x => x.Keys.Where(k => k.Enabled))
                .FirstOrDefaultAsync();
            if (settings == null || settings.Keys.Count == 0)
            {
                return;
            }

            var bucketStart = HistoryBucket.GetStart(DateTime.UtcNow, settings.Interval, TimeZoneInfo.Local);
            var keyIds = settings.Keys.ToDictionary(x => x.Key, x => x.Id);
            List<DbHistoryRecord> records = [];
            foreach (var (key, value) in data)
            {
                if (keyIds.TryGetValue(key, out var keyId)
                    && DataConvertor.TryToNumber(value, out var number)
                    && Math.Abs(number) <= _maxValue)
                {
                    records.Add(new DbHistoryRecord
                    {
                        HistoryKeyId = keyId,
                        BucketStart = bucketStart,
                        Sum = number,
                        Count = 1,
                        Min = number,
                        Max = number,
                        Last = number,
                    });
                }
            }
            await UpsertRecordsAsync(context, records);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"History record error: {ex.Message}");
        }
    }

    // Inserts the records, or merges them into existing buckets. Records of deleted keys are skipped.
    private static async Task UpsertRecordsAsync(AppDbContext context, IReadOnlyCollection<DbHistoryRecord> records)
    {
        if (records.Count == 0)
        {
            return;
        }

        const string sql = """
            INSERT INTO "HistoryRecord" ("HistoryKeyId", "BucketStart", "Sum", "Count", "Min", "Max", "Last")
            SELECT u.key_id, u.bucket, u.s, u.c, u.mn, u.mx, u.lst
            FROM unnest(@keyIds, @buckets, @sums, @counts, @mins, @maxs, @lasts) AS u(key_id, bucket, s, c, mn, mx, lst)
            JOIN "HistoryKey" k ON k."Id" = u.key_id
            ON CONFLICT ("HistoryKeyId", "BucketStart") DO UPDATE SET
                "Sum" = "HistoryRecord"."Sum" + EXCLUDED."Sum",
                "Count" = "HistoryRecord"."Count" + EXCLUDED."Count",
                "Min" = LEAST("HistoryRecord"."Min", EXCLUDED."Min"),
                "Max" = GREATEST("HistoryRecord"."Max", EXCLUDED."Max"),
                "Last" = EXCLUDED."Last"
            """;

        await context.Database.ExecuteSqlRawAsync(sql,
            new NpgsqlParameter("keyIds", records.Select(x => x.HistoryKeyId).ToArray()),
            new NpgsqlParameter("buckets", records.Select(x => x.BucketStart).ToArray()),
            new NpgsqlParameter("sums", records.Select(x => x.Sum).ToArray()),
            new NpgsqlParameter("counts", records.Select(x => x.Count).ToArray()),
            new NpgsqlParameter("mins", records.Select(x => x.Min).ToArray()),
            new NpgsqlParameter("maxs", records.Select(x => x.Max).ToArray()),
            new NpgsqlParameter("lasts", records.Select(x => x.Last).ToArray()));
    }
}
