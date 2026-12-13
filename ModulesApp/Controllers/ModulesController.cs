using Microsoft.AspNetCore.Mvc;
using ModulesApp.Models;
using ModulesApp.Services;
using ModulesApp.Services.Data;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ModulesApp.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ModulesController : ControllerBase
{
    private readonly ModuleRepository _moduleService;
    private readonly ActionRepository _modulActionsService;
    private readonly ServerTaskRepository _serverTasksService;

    private readonly ContextService _serverContextService;

    public ModulesController(ModuleRepository modulesService, ActionRepository moduleActionsService, ServerTaskRepository serverTaskService, ContextService serverContextService)
    {
        _moduleService = modulesService;
        _modulActionsService = moduleActionsService;
        _serverTasksService = serverTaskService;
        _serverContextService = serverContextService;
    }

    [HttpGet]
    public IActionResult Get()
    {
        Console.WriteLine("GET");
        var data = new Dictionary<string, string>
        {
            { "name", "Jaroslav" },
            { "surname", "Basta" }
        };
        return Ok(JsonSerializer.Serialize(data));
    }

    [HttpPost]
    [Consumes("application/json")]
    public async Task<IActionResult> PostJson([FromBody] JsonElement data)
    {
        Console.WriteLine("POST JSON");
        Console.WriteLine(MaskPassword(data.ToString()));

        var module = ProcessJsonData(data);
        if (module != null)
        {
            // if module exist in DB, update
            if (_moduleService.IsRegistrated(module.Id, module.Key))
            {
                return Ok(await ProcessExistingModule(module));
            }
            // or registrate new module
            else
            {
                return Ok(RegisterNewModule(module));
            }
        }
        return Ok();
    }

    private static DbModule? ProcessJsonData(JsonElement data)
    {
        try
        {
            return JsonSerializer.Deserialize<DbModule>(data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{ex.Message}");
            return null;
        }
    }

    private async Task<string?> ProcessExistingModule(DbModule module)
    {
        module.LastResponse = DateTime.UtcNow;
        // update module status
        _moduleService.Update(module);
        await _serverContextService.HistoryRepository.RecordModuleAsync(module.Id, module.Data);

        // process actions from module
        await _serverTasksService.ExecuteTasksAsync(_serverContextService, module);

        //get and delete all related actions
        var moduleActions = await _modulActionsService.GetListAndDeleteAsync(module);

        string response = string.Empty;
        if (moduleActions.Count != 0)
        {
            var jsonData = moduleActions.ToDictionary(a => a.Key, a => a.Value);
            response = JsonSerializer.Serialize(jsonData);
        }
        // send actions from server
        Console.WriteLine(MaskPassword(response));
        return response;
    }

    // for logging only, hides the values of WifiPassword and SetWifiPassword
    private static string MaskPassword(string json)
    {
        return Regex.Replace(json, """("\w*WifiPassword"\s*:\s*)("(?:[^"\\]|\\.)*"|[^\s,}]+)""", "$1\"***\"", RegexOptions.IgnoreCase);
    }

    private string? RegisterNewModule(DbModule module)
    {
        // add new module to DB,
        // TODO remove
        module.LastResponse = DateTime.UtcNow;
        module.Id = 0;
        module.Key = module.LastResponse.GetHashCode().ToString();
        module.Name = $"esp-32-{module.LastResponse.GetHashCode() % 1_000_000}";
        _moduleService.Add(module);
        // registr new module
        var dict = new Dictionary<string, object>
        {
            { "SetModuleId", module.Id.ToString() },
            { "SetModuleName", module.Name },
            { "SetModuleKey", module.Key },
            { "SetCommInterval", module.CommInterval },
            { "SetServerAddress", Request.Host.ToString() },
        };
        return JsonSerializer.Serialize(dict);
    }
}

