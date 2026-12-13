using Microsoft.EntityFrameworkCore;
using ModulesApp.Data;
using ModulesApp.Models;
using System.Text.Json;

namespace ModulesApp.Services.Data;

public class ModuleRepository
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;

    private readonly NotifyService _notifyService;

    private readonly HistoryRepository _historyRepository;

    public ModuleRepository(IDbContextFactory<AppDbContext> dbContextFactory, NotifyService notifyService, HistoryRepository historyRepository)
    {
        _dbContextFactory = dbContextFactory;
        _notifyService = notifyService;
        _historyRepository = historyRepository;
    }

    private int SaveChanges(AppDbContext context)
    {
        var result = context.SaveChanges();
        _notifyService.NotifyModulesChanged();
        return result;
    }

    private async Task<int> SaveChangesAsync(AppDbContext context)
    {
        var result = await context.SaveChangesAsync();
        _notifyService.NotifyModulesChanged();
        return result;
    }

    public DbModule Add(DbModule module)
    {
        using var context = _dbContextFactory.CreateDbContext();
        context.Modules.Add(module);
        SaveChanges(context);
        return module;
    }

    public void Update(DbModule module)
    {
        using var context = _dbContextFactory.CreateDbContext();
        context.Modules.Update(module);
        SaveChanges(context);
    }

    public async Task UpdateAsync(DbModule module)
    {
        using var context = await _dbContextFactory.CreateDbContextAsync();
        context.Modules.Update(module);
        await SaveChangesAsync(context);
    }

    public async Task DeleteAsync(DbModule module)
    {
        await _historyRepository.DeleteModuleRecordsAsync(module.Id);
        using var context = await _dbContextFactory.CreateDbContextAsync();
        context.Modules.Remove(module);
        await SaveChangesAsync(context);
    }

    public async Task<List<DbModule>> GetAllAsync()
    {
        using var context = await _dbContextFactory.CreateDbContextAsync();
        return await context.Modules
            .Include(x => x.Actions)
            .ToListAsync();
    }

    public List<DbModule> GetAll()
    {
        using var context = _dbContextFactory.CreateDbContext();
        return context.Modules
            .ToList();
    }

    public async Task<DbModule?> GetAsync(long id)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync();
        return await context.Modules
            .FindAsync(id);
    }

    public async Task<DbModule?> GetAsyncIncludeAll(long id)
    {
        using var context = await _dbContextFactory.CreateDbContextAsync();
        return await context.Modules
            .Include(x => x.Actions)
            .Include(x => x.ServerTasks)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public bool IsRegistrated(long id, string key)
    {
        using var context = _dbContextFactory.CreateDbContext();
        return context.Modules.Any(x => x.Id == id && x.Key == key);
    }

    public async Task<JsonElement?> GetMessageDataAsync(long moduleId, string key)
    {
        var module = await GetAsync(moduleId);
        if (module == null || module.Data == null)
        {
            return null;
        }

        if (module.Data.TryGetValue(key, out var value) && value is JsonElement element)
        {
            return element;
        }
        return null;
    }
}
