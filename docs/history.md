# History

Persist selected measured values from Modules and BackgroundServices as aggregated time series.

## Scope

**In scope**
- Values sent by Modules (`Data`) and produced by BackgroundServices (`MessageData`)
- Only keys explicitly selected by the user
- Only numeric values

**Out of scope (for now)**
- Non-numeric values (strings, booleans, arrays) — skipped
- Values computed inside ServerTasks

## Configuration (per Module / per BackgroundService)

| Setting | Values | Notes |
|---------|--------|-------|
| Interval | 1 min, 2 min, 5 min, 10 min, 30 min, 1 h, 4 h, 12 h, 24 h | Single aggregation frame for all measured keys of the source |
| Retention | Forever / delete after N days | Applied by the retention loop |
| Selected keys | Keys from the source's last `Data` / `MessageData` | Only these are recorded |

Interval and retention are stored in `HistorySettings`, selected keys in `HistoryKey` (see Data Model).

Rules:
- **Interval must not change once history exists** — history must be cleared first. *Not enforced yet.*

## Data Model

Entity classes go in a new subfolder `Models/History/` (namespace `ModulesApp.Models.History`), like `Models/ServerTasks/` and `Models/BackgroundServices/`.

```
Module / BackgroundService
        │ 1 : 0..1   (cascade delete)
  HistorySettings    ← interval, retention
        │ 1 : N      (cascade delete)
    HistoryKey       ← selected keys
        │ 1 : N      (cascade delete)
  HistoryRecord      ← aggregated buckets
```

### HistorySettings (`DbHistorySettings`)
| Column | Type | Notes |
|--------|------|-------|
| Id | long | PK |
| ModuleId | long? | FK → Module, unique, cascade delete |
| BackgroundServiceId | long? | FK → BackgroundService, unique, cascade delete |
| Interval | enum (value = minutes) | 1, 2, 5, 10, 30, 60, 240, 720, 1440 |
| RetentionDays | int? | `null` = keep forever |
| Enabled | bool | Pauses recording without losing settings / keys |

Same nullable two-FK pattern as `DbAction`.

Settings are **not** columns on `DbModule`: `ModulesController` deserializes the module from the POST body and calls `Update(module)`, which would reset them on every message.

### HistoryKey (`DbHistoryKey`)
| Column | Type | Notes |
|--------|------|-------|
| Id | long | PK |
| HistorySettingsId | long | FK → HistorySettings, cascade delete |
| Key | string | Key in `Data` / `MessageData` |
| Enabled | bool | False when the key is unselected |

### HistoryRecord (`DbHistoryRecord`)
| Column | Type | Notes |
|--------|------|-------|
| HistoryKeyId | long | PK part, FK → HistoryKey, cascade delete |
| BucketStart | timestamptz | PK part, stored in UTC |
| Sum | double | avg = Sum / Count at read time |
| Count | int | Number of samples in the bucket |
| Min | double | |
| Max | double | |
| Last | double | |

Sum + Count (instead of Avg) allows merging new samples into an existing row.

Uses a composite PK instead of `Id` (exception to the project style): it is the only large table, nothing references a record, and all access is by key + time — an `Id` would add a column and a second index (~30 % more disk).

## Bucketing Rules

- Buckets are aligned to the wall clock in **local time** (e.g. 10:00, 10:10; 24h bucket starts at local midnight).
- 4 h and 12 h buckets are aligned to local midnight (00:00, 04:00, 08:00, … / 00:00, 12:00).
- `BucketStart` is stored in UTC; on DST change days the bucket containing the change is 1 h shorter or longer (e.g. 24h bucket is 23 or 25 h, 4 h bucket is 3 or 5 h).
- Timestamp = server receive time (modules do not send timestamps).
- **Empty bucket → no row.** No carry-forward, no null rows. Readers decide whether to show a gap or forward-fill.

## Write Path

Written directly on each message — no in-memory buffer, no extra service.

1. Message arrives — after `ModulesController.ProcessExistingModule` updates the module, and after `BackgroundService.Execute` saves `MessageData`, `HistoryRepository.RecordModuleAsync` / `RecordBackgroundServiceAsync` is called (via `ContextService.HistoryRepository`).
2. One query loads the source's `HistorySettings` (if enabled) with its enabled keys.
3. For each enabled key, the value is parsed as a number; non-numeric values and values beyond ±1e15 (sensor errors) are skipped.
4. One upsert with a record per key (`Count = 1`) for the current bucket:
   - first sample in a bucket inserts the row, later samples merge: `Sum += `, `Count += `, `Min = least()`, `Max = greatest()`, `Last = new`.
   - uses raw SQL `INSERT … ON CONFLICT DO UPDATE` (EF Core has no upsert); records of deleted keys are skipped.
5. Errors are only logged — history must not break module responses or service runs.

Performance notes:
- Two small statements per message (settings + upsert); ~20 sources at 1 message/min plus Goodwe every 10 s ≈ 50 statements/min.
- Only PK columns are indexed and never change → updates are HOT; `fillfactor` 90 on HistoryRecord.

## Retention & Deletion

- `HistoryRetentionService`: plain singleton C# service (not Quartz, not a hosted service), registered in `Program.cs` and started there. Loop: `await Task.Delay` until the next 04:00 local time, then run cleanup (once a day). Whole iteration wrapped in try/catch so an exception does not end the loop.
  - For each `HistorySettings` with `RetentionDays` set: for each of its keys `DELETE FROM HistoryRecord WHERE HistoryKeyId = key AND BucketStart < now - RetentionDays` (`ExecuteDeleteAsync`, no tracking), in batches of 7 days (max 10 080 rows) so a large first cleanup does not hit the command timeout.
- Module / BackgroundService deleted → its HistoryRecords are deleted first in batches (same timeout reason), then the rest by cascade.
- Interval lock check (*not implemented yet*): any `HistoryRecord` exists for the settings' keys.
- Key unselected → `Enabled = false`, recording stops, history is kept. Removed only by retention or an explicit "delete history" action (*not implemented yet*).

## Size Estimates

~110 B per row including index.

| Interval | Rows / key / year | Size / key / year | Goodwe (9 keys) / year |
|----------|---------------------|----------------------|------------------------|
| 1 min | 525 600 | ~58 MB | ~520 MB |
| 2 min | 262 800 | ~29 MB | ~260 MB |
| 5 min | 105 120 | ~12 MB | ~104 MB |
| 10 min | 52 560 | ~6 MB | ~52 MB |
| 30 min | 17 520 | ~2 MB | ~17 MB |
| 1 h | 8 760 | ~1 MB | ~9 MB |
| 4 h | 2 190 | ~240 kB | ~2 MB |
| 12 h | 730 | ~80 kB | ~0.7 MB |
| 24 h | 365 | ~40 kB | ~0.4 MB |

