# Documento de Design: Conclusão da API de Gerenciamento de Dispositivos IoT

## Visão Geral

Este design completa a API de Gerenciamento de Dispositivos IoT implementando os componentes faltantes da camada de infraestrutura, padrão de repositório e integrações com serviços externos. O sistema segue os princípios da Clean Architecture com clara separação entre as camadas API, Core e Infrastructure.

A implementação adiciona:
- **Padrão Repository**: Armazenamento em memória de dispositivos com abstração IDeviceRepository
- **Cliente CIoTD API**: Cliente HTTP para integração com a plataforma externa de dispositivos
- **Cliente Python Agent**: Cliente HTTP para execução de comandos via proxy Telnet/TCP
- **Execução de Comandos**: Novo endpoint para executar comandos em dispositivos
- **Validação**: FluentValidation para validação de entrada
- **Tratamento de Erros**: Tratamento abrangente de erros com respostas estruturadas

O design mantém os padrões existentes no código (padrão Result, minimal APIs, injeção de dependência) e se integra perfeitamente com a estrutura atual.

## Arquitetura

### Responsabilidades das Camadas

**Camada API** (projeto Api):
- Definições de endpoints HTTP usando minimal APIs
- Manipulação de requisições/respostas
- Autenticação/autorização (atualmente desabilitada conforme requisitos)
- Tratamento de erros e logging no nível de endpoint

**Camada Core** (projeto Core):
- Modelos de domínio (Device, Command, CommandDescription, Parameter)
- Interfaces de serviço (IDeviceService, IDeviceRepository)
- Implementação de lógica de negócio (DeviceService)
- Regras de validação (validadores FluentValidation)
- Sem dependências das camadas Infrastructure ou API

**Camada Infrastructure** (projeto Infrastruture):
- Implementações de repositório (InMemoryDeviceRepository)
- Clientes de serviços externos (CIoTDApiClient, PythonAgentClient)
- Configuração de clientes HTTP
- Persistência de dados (em memória para esta implementação)
- Depende das interfaces da camada Core

### Fluxo de Integração

```
Frontend (Angular)
    ↓
Endpoints da API .NET
    ↓
DeviceService (Core)
    ↓
┌─────────────────┬──────────────────────┐
│                 │                      │
IDeviceRepository │ ICIoTDApiClient      │ IPythonAgentClient
│                 │                      │
InMemoryRepo      │ CIoTDApiClient       │ PythonAgentClient
│                 │                      │
Armazenamento     │ CIoTD API (HTTP)     │ Python Agent (HTTP/REST)
em Memória        │                      │
                  └──────────────────────┘
                                         ↓
                                    Dispositivo IoT (Telnet/TCP)
```

### Protocolo de Comunicação Telnet/TCP

**Responsabilidade:** Python Agent (FastAPI)

O Python Agent atua como um **proxy assíncrono** entre a API REST e os dispositivos IoT físicos. A comunicação de baixo nível segue o protocolo Telnet (TCP):

**Regras do Protocolo:**

1. **Formato de Envio:**
   - Comando base: `Device.commands[n].command.command`
   - Concatenar com valores dos parâmetros separados por espaço
   - Adicionar terminador obrigatório: `\r` (Carriage Return)
   - Exemplo: `"read_sensor temperature\r"`

2. **Terminador Obrigatório:**
   - DEVE ser `\r` (Carriage Return)
   - Sem este terminador, o dispositivo NÃO processará o comando

3. **Formato de Resposta:**
   - String terminada por `\r`
   - Schema definido em `Device.commands[n].format`
   - Deve ser parseada conforme especificação OpenAPI do comando

4. **Implementação no Python Agent:**
   - Expor endpoints REST (FastAPI)
   - Usar `asyncio.open_connection` para socket TCP
   - FastAPI NÃO gerencia Telnet automaticamente
   - Implementar lógica de socket manualmente
   - Ler resposta até encontrar `\r`
   - Retornar resultado como JSON

**Separação de Responsabilidades:**
- **Backend C#:** Validação de negócio, orquestração
- **Python Agent:** Comunicação Telnet/TCP de baixo nível

### Fluxo de Execução de Comandos

```
1. Frontend → POST /api/device/{id}/execute-command
   Body: { "commandName": "read_sensor", "parameters": { "sensor": "temperature" } }

2. Endpoint API → DeviceService.ExecuteCommandAsync()

3. DeviceService:
   a. Valida se o dispositivo existe (via Repository ou CIoTD API)
   b. Valida se o comando existe no schema do dispositivo
   c. Valida se os parâmetros correspondem ao schema
   d. Encaminha para o Python Agent Client

4. PythonAgentClient → POST http://python-agent/execute
   Body: { "deviceId": "...", "command": "read_sensor", "parameters": {"sensor": "temperature"} }

5. Python Agent (FastAPI):
   a. Recebe requisição REST
   b. Conecta ao dispositivo via Telnet (TCP) usando asyncio.open_connection
   c. Formata comando seguindo protocolo:
      - Concatena: Device.commands[n].command.command + valores dos parâmetros
      - Exemplo: "read_sensor temperature"
      - Adiciona terminador obrigatório: "read_sensor temperature\r"
   d. Envia string formatada para o dispositivo via socket TCP
   e. Aguarda resposta do dispositivo (lê até encontrar \r)
   f. Parseia resposta conforme schema definido em Device.commands[n].format
   g. Retorna JSON: { "success": true, "response": "25.5" }

6. Resposta flui de volta pela cadeia até o Frontend

IMPORTANTE: 
- O Backend C# NÃO implementa lógica Telnet/TCP
- O Python Agent é responsável por TODA a comunicação de baixo nível
- O terminador \r é OBRIGATÓRIO - sem ele o dispositivo não processa o comando
```

## Componentes e Interfaces

### 1. Camada de Repositório

**IDeviceRepository** (Core/DeviceIot/Abstractions/IDeviceRepository.cs):
```csharp
public interface IDeviceRepository
{
    Task<DeviceList> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Device?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Device> AddAsync(Device device, CancellationToken cancellationToken = default);
    Task<Device?> UpdateAsync(string id, Device device, CancellationToken cancellationToken = default);
    Task<Device?> DeleteAsync(string id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default);
}
```

**InMemoryDeviceRepository** (Infrastruture/DeviceIot/Repository/InMemoryDeviceRepository.cs):
```csharp
public class InMemoryDeviceRepository : IDeviceRepository
{
    private readonly ConcurrentDictionary<string, Device> _devices = new();
    private readonly ILogger<InMemoryDeviceRepository> _logger;

    public InMemoryDeviceRepository(ILogger<InMemoryDeviceRepository> logger)
    {
        _logger = logger;
    }

    public Task<DeviceList> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var identifiers = _devices.Keys.ToList();
        return Task.FromResult(new DeviceList { Identifiers = identifiers });
    }

    public Task<Device?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        _devices.TryGetValue(id, out var device);
        return Task.FromResult(device);
    }

    public Task<Device> AddAsync(Device device, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(device.Identifier))
        {
            device = device with { Identifier = Guid.NewGuid().ToString() };
        }

        if (!_devices.TryAdd(device.Identifier, device))
        {
            throw new InvalidOperationException($"Dispositivo com ID {device.Identifier} já existe");
        }

        _logger.LogInformation("Dispositivo {DeviceId} adicionado ao repositório", device.Identifier);
        return Task.FromResult(device);
    }

    public Task<Device?> UpdateAsync(string id, Device device, CancellationToken cancellationToken = default)
    {
        if (!_devices.ContainsKey(id))
        {
            return Task.FromResult<Device?>(null);
        }

        _devices[id] = device with { Identifier = id };
        _logger.LogInformation("Dispositivo {DeviceId} atualizado no repositório", id);
        return Task.FromResult<Device?>(device);
    }

    public Task<Device?> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (_devices.TryRemove(id, out var device))
        {
            _logger.LogInformation("Dispositivo {DeviceId} removido do repositório", id);
            return Task.FromResult<Device?>(device);
        }

        return Task.FromResult<Device?>(null);
    }

    public Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_devices.ContainsKey(id));
    }
}
```

### 2. Cliente CIoTD API

**ICIoTDApiClient** (Core/DeviceIot/Abstractions/ICIoTDApiClient.cs):
```csharp
public interface ICIoTDApiClient
{
    Task<Result<DeviceList>> GetDevicesAsync(CancellationToken cancellationToken = default);
    Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Result<Device>> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default);
    Task<Result<Device>> UpdateDeviceAsync(string id, Device device, CancellationToken cancellationToken = default);
    Task<Result<Device>> DeleteDeviceAsync(string id, CancellationToken cancellationToken = default);
}
```

**CIoTDApiClient** (Infrastruture/DeviceIot/Integrations/CIoTDApiClient.cs):
```csharp
public class CIoTDApiClient : ICIoTDApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CIoTDApiClient> _logger;

    public CIoTDApiClient(HttpClient httpClient, ILogger<CIoTDApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<DeviceList>> GetDevicesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando lista de dispositivos da CIoTD API");
            
            var response = await _httpClient.GetAsync("/device", cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<DeviceList>(response);
            }

            var deviceList = await response.Content.ReadFromJsonAsync<DeviceList>(cancellationToken);
            return Result<DeviceList>.Ok(deviceList ?? new DeviceList());
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao buscar dispositivos da CIoTD API");
            return Result<DeviceList>.Fail(new[] { new ErrorDetail("NetworkError", "Erro de comunicação com a API CIoTD") });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao buscar dispositivos da CIoTD API");
            return Result<DeviceList>.Fail(new[] { new ErrorDetail("Timeout", "Timeout na comunicação com a API CIoTD") });
        }
    }

    public async Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando dispositivo {DeviceId} da CIoTD API", id);
            
            var response = await _httpClient.GetAsync($"/device/{id}", cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<Device>(response);
            }

            var device = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);
            return Result<Device>.Ok(device!);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao buscar dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { new ErrorDetail("NetworkError", "Erro de comunicação com a API CIoTD") });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao buscar dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { new ErrorDetail("Timeout", "Timeout na comunicação com a API CIoTD") });
        }
    }

    // Métodos CreateDeviceAsync, UpdateDeviceAsync, DeleteDeviceAsync seguem padrão similar
    
    private async Task<Result<T>> HandleErrorResponse<T>(HttpResponseMessage response)
    {
        var statusCode = (int)response.StatusCode;
        var content = await response.Content.ReadAsStringAsync();
        
        _logger.LogWarning("CIoTD API retornou erro {StatusCode}: {Content}", statusCode, content);
        
        return Result<T>.Fail(new[] { 
            new ErrorDetail($"ApiError{statusCode}", $"Erro da API CIoTD: {response.ReasonPhrase}") 
        });
    }
}
```

### 3. Cliente Python Agent

**IPythonAgentClient** (Core/DeviceIot/Abstractions/IPythonAgentClient.cs):
```csharp
public interface IPythonAgentClient
{
    Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string commandName, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken = default);
}

public record CommandExecutionRequest
{
    public string DeviceId { get; init; } = string.Empty;
    public string Command { get; init; } = string.Empty;
    public Dictionary<string, string> Parameters { get; init; } = new();
}

public record CommandExecutionResult
{
    public bool Success { get; init; }
    public string Response { get; init; } = string.Empty;
    public string? Error { get; init; }
}
```

**PythonAgentClient** (Infrastruture/DeviceIot/Integrations/PythonAgentClient.cs):
```csharp
public class PythonAgentClient : IPythonAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PythonAgentClient> _logger;

    public PythonAgentClient(HttpClient httpClient, ILogger<PythonAgentClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string commandName, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Executando comando {Command} no dispositivo {DeviceId} via Python Agent", 
                commandName, 
                deviceId);

            var request = new CommandExecutionRequest
            {
                DeviceId = deviceId,
                Command = commandName,
                Parameters = parameters
            };

            var response = await _httpClient.PostAsJsonAsync("/execute", request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning(
                    "Python Agent retornou erro {StatusCode}: {Content}", 
                    response.StatusCode, 
                    errorContent);
                
                return Result<CommandExecutionResult>.Fail(new[] { 
                    new ErrorDetail("AgentError", $"Erro ao executar comando: {response.ReasonPhrase}") 
                });
            }

            var result = await response.Content.ReadFromJsonAsync<CommandExecutionResult>(cancellationToken);
            
            if (result?.Success == true)
            {
                _logger.LogInformation(
                    "Comando {Command} executado com sucesso no dispositivo {DeviceId}", 
                    commandName, 
                    deviceId);
            }
            else
            {
                _logger.LogWarning(
                    "Comando {Command} falhou no dispositivo {DeviceId}: {Error}", 
                    commandName, 
                    deviceId, 
                    result?.Error);
            }

            return Result<CommandExecutionResult>.Ok(result!);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao comunicar com Python Agent");
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail("NetworkError", "Erro de comunicação com o Python Agent") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail("Timeout", "Timeout na comunicação com o Python Agent") 
            });
        }
    }
}
```

### 4. Atualização do DeviceService

**DeviceService Atualizado** (Core/DeviceIot/Services/DeviceService.cs):
```csharp
public class DeviceService : IDeviceService
{
    private readonly IDeviceRepository _repository;
    private readonly ICIoTDApiClient _ciotdClient;
    private readonly IPythonAgentClient _pythonAgent;
    private readonly ILogger<DeviceService> _logger;

    public DeviceService(
        IDeviceRepository repository,
        ICIoTDApiClient ciotdClient,
        IPythonAgentClient pythonAgent,
        ILogger<DeviceService> logger)
    {
        _repository = repository;
        _ciotdClient = ciotdClient;
        _pythonAgent = pythonAgent;
        _logger = logger;
    }

    public async Task<DeviceList> GetAllDevicesAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando todos os dispositivos");

        // Opção 1: Buscar do repositório local
        var localDevices = await _repository.GetAllAsync(cancellationToken);

        // Opção 2: Sincronizar com CIoTD API
        var apiResult = await _ciotdClient.GetDevicesAsync(cancellationToken);
        
        if (apiResult.IsSuccess && apiResult.Value != null)
        {
            return apiResult.Value;
        }

        // Fallback para dados locais se API falhar
        _logger.LogWarning("Falha ao buscar dispositivos da API, usando dados locais");
        return localDevices;
    }

    public async Task<Device?> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando dispositivo {DeviceId}", id);

        // Buscar primeiro no repositório local
        var localDevice = await _repository.GetByIdAsync(id, cancellationToken);

        if (localDevice != null)
        {
            return localDevice;
        }

        // Se não encontrar localmente, buscar na API
        var apiResult = await _ciotdClient.GetDeviceByIdAsync(id, cancellationToken);

        if (apiResult.IsSuccess && apiResult.Value != null)
        {
            // Cachear no repositório local
            await _repository.AddAsync(apiResult.Value, cancellationToken);
            return apiResult.Value;
        }

        return null;
    }

    public async Task<Device> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Criando dispositivo {DeviceId}", device.Identifier);

        // Validar dados básicos
        if (string.IsNullOrWhiteSpace(device.Description))
        {
            throw new ArgumentException("Descrição do dispositivo é obrigatória", nameof(device));
        }

        if (string.IsNullOrWhiteSpace(device.Manufacturer))
        {
            throw new ArgumentException("Fabricante do dispositivo é obrigatório", nameof(device));
        }

        // Criar na API CIoTD
        var apiResult = await _ciotdClient.CreateDeviceAsync(device, cancellationToken);

        if (!apiResult.IsSuccess)
        {
            _logger.LogError("Falha ao criar dispositivo na API CIoTD");
            throw new InvalidOperationException("Erro ao criar dispositivo na plataforma CIoTD");
        }

        // Salvar localmente
        var createdDevice = await _repository.AddAsync(apiResult.Value!, cancellationToken);

        return createdDevice;
    }

    public async Task<Device?> UpdateDeviceAsync(
        string id, 
        Device device, 
        string? userId, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Atualizando dispositivo {DeviceId}", id);

        // Verificar se existe
        var existingDevice = await _repository.GetByIdAsync(id, cancellationToken);

        if (existingDevice == null)
        {
            return null;
        }

        // Atualizar na API CIoTD
        var apiResult = await _ciotdClient.UpdateDeviceAsync(id, device, cancellationToken);

        if (!apiResult.IsSuccess)
        {
            _logger.LogError("Falha ao atualizar dispositivo na API CIoTD");
            throw new InvalidOperationException("Erro ao atualizar dispositivo na plataforma CIoTD");
        }

        // Atualizar localmente
        var updatedDevice = await _repository.UpdateAsync(id, apiResult.Value!, cancellationToken);

        return updatedDevice;
    }

    public async Task<Device?> DeleteDeviceAsync(
        string id, 
        string? userId, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Removendo dispositivo {DeviceId}", id);

        // Verificar se existe
        var existingDevice = await _repository.GetByIdAsync(id, cancellationToken);

        if (existingDevice == null)
        {
            return null;
        }

        // Remover da API CIoTD
        var apiResult = await _ciotdClient.DeleteDeviceAsync(id, cancellationToken);

        if (!apiResult.IsSuccess)
        {
            _logger.LogError("Falha ao remover dispositivo da API CIoTD");
            throw new InvalidOperationException("Erro ao remover dispositivo da plataforma CIoTD");
        }

        // Remover localmente
        var deletedDevice = await _repository.DeleteAsync(id, cancellationToken);

        return deletedDevice;
    }

    public async Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId,
        string commandName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Executando comando {Command} no dispositivo {DeviceId}", 
            commandName, 
            deviceId);

        // Validar se o dispositivo existe
        var device = await GetDeviceByIdAsync(deviceId, cancellationToken);

        if (device == null)
        {
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail("DeviceNotFound", $"Dispositivo {deviceId} não encontrado") 
            });
        }

        // Validar se o comando existe no dispositivo
        var commandDesc = device.Commands.FirstOrDefault(c => c.Operation == commandName);

        if (commandDesc == null)
        {
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail("CommandNotFound", $"Comando {commandName} não encontrado no dispositivo") 
            });
        }

        // Validar parâmetros obrigatórios
        var requiredParams = commandDesc.Command.Parameters.Select(p => p.Name).ToList();
        var missingParams = requiredParams.Except(parameters.Keys).ToList();

        if (missingParams.Any())
        {
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail("MissingParameters", $"Parâmetros obrigatórios ausentes: {string.Join(", ", missingParams)}") 
            });
        }

        // Executar comando via Python Agent
        return await _pythonAgent.ExecuteCommandAsync(deviceId, commandName, parameters, cancellationToken);
    }
}
```

**IDeviceService Atualizado** (Core/DeviceIot/Services/IDeviceService.cs):
```csharp
public interface IDeviceService
{
    Task<DeviceList> GetAllDevicesAsync(CancellationToken cancellationToken = default);
    Task<Device?> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Device> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default);
    Task<Device?> UpdateDeviceAsync(string id, Device device, string? userId, CancellationToken cancellationToken = default);
    Task<Device?> DeleteDeviceAsync(string id, string? userId, CancellationToken cancellationToken = default);
    Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string commandName, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken = default);
}
```

### 5. Novo Endpoint de Execução de Comandos

**DeviceIotEndpoints Atualizado** (Api/Endpoints/DeviceIotEndpoints.cs):
```csharp
// Adicionar ao método Map():
devices.MapPost("/{id}/execute-command", ExecuteCommand)
    .WithName("ExecuteCommand")
    .WithSummary("Executa um comando em um dispositivo IoT")
    .Produces<CommandExecutionResult>(200)
    .Produces(400)
    .Produces(404);

// Novo método:
private static async Task<IResult> ExecuteCommand(
    [FromRoute] string id,
    [FromBody] CommandExecutionRequest request,
    [FromServices] IDeviceService deviceService,
    [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
    CancellationToken cancellationToken)
{
    try
    {
        var result = await deviceService.ExecuteCommandAsync(
            id, 
            request.CommandName, 
            request.Parameters, 
            cancellationToken);

        if (!result.IsSuccess)
        {
            var firstError = result.Errors.FirstOrDefault();
            
            if (firstError?.Code == "DeviceNotFound")
            {
                return Results.NotFound(new { error = firstError.Message, deviceId = id });
            }

            return Results.BadRequest(new { errors = result.Errors });
        }

        return Results.Ok(result.Value);
    }
    catch (OperationCanceledException)
    {
        logger.LogWarning("Requisição de execução de comando no dispositivo {DeviceId} foi cancelada", id);
        return Results.StatusCode(499);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Erro ao executar comando no dispositivo {DeviceId}", id);
        return Results.Problem(
            title: "Erro interno do servidor",
            detail: "Erro ao executar comando no dispositivo",
            statusCode: 500);
    }
}

// Modelo de requisição:
public record CommandExecutionRequest
{
    public string CommandName { get; init; } = string.Empty;
    public Dictionary<string, string> Parameters { get; init; } = new();
}
```

## Configuração

### 1. appsettings.json

**Api/appsettings.json**:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "System.Net.Http.HttpClient": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ExternalServices": {
    "CIoTDApi": {
      "BaseUrl": "https://api.ciotd.example.com",
      "Timeout": 30
    },
    "PythonAgent": {
      "BaseUrl": "http://localhost:8000",
      "Timeout": 60
    }
  },
  "HttpClient": {
    "RetryCount": 3,
    "RetryDelaySeconds": 2
  }
}
```

### 2. Modelos de Configuração

**EnvironmentIotApiUrl Atualizado** (Core/Generic/Model/EnvironmentIotApiUrl.cs):
```csharp
public record ExternalServicesConfiguration
{
    public CIoTDApiConfiguration CIoTDApi { get; init; } = new();
    public PythonAgentConfiguration PythonAgent { get; init; } = new();
}

public record CIoTDApiConfiguration
{
    public string BaseUrl { get; init; } = string.Empty;
    public int Timeout { get; init; } = 30;
}

public record PythonAgentConfiguration
{
    public string BaseUrl { get; init; } = string.Empty;
    public int Timeout { get; init; } = 60;
}

public record HttpClientConfiguration
{
    public int RetryCount { get; init; } = 3;
    public int RetryDelaySeconds { get; init; } = 2;
}
```

### 3. Injeção de Dependências

**Core/DependencyInjection.cs**:
```csharp
public static class DependencyInjection
{
    public static void AddCore(this IServiceCollection services)
    {
        services
            .AddCoreServices()
            .AddValidators();
    }

    private static IServiceCollection AddCoreServices(this IServiceCollection services)
        => services
            .AddScoped<IDeviceService, DeviceService>();

    private static IServiceCollection AddValidators(this IServiceCollection services)
    {
        // Adicionar validadores FluentValidation aqui quando necessário
        // services.AddTransient<IValidator<Device>, DeviceValidator>();
        return services;
    }
}
```

**Infrastruture/DependencyInjection.cs**:
```csharp
public static class DependencyInjection
{
    public static void AddInfrastructure(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        services
            .AddRepositories()
            .AddExternalServices(configuration);
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddSingleton<IDeviceRepository, InMemoryDeviceRepository>();
        return services;
    }

    private static IServiceCollection AddExternalServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Configurar opções
        services.Configure<ExternalServicesConfiguration>(
            configuration.GetSection("ExternalServices"));
        services.Configure<HttpClientConfiguration>(
            configuration.GetSection("HttpClient"));

        var externalServices = configuration
            .GetSection("ExternalServices")
            .Get<ExternalServicesConfiguration>() ?? new();

        var httpClientConfig = configuration
            .GetSection("HttpClient")
            .Get<HttpClientConfiguration>() ?? new();

        // Configurar HttpClient para CIoTD API
        services.AddHttpClient<ICIoTDApiClient, CIoTDApiClient>(client =>
        {
            client.BaseAddress = new Uri(externalServices.CIoTDApi.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(externalServices.CIoTDApi.Timeout);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddTransientHttpErrorPolicy(policy =>
            policy.WaitAndRetryAsync(
                httpClientConfig.RetryCount,
                retryAttempt => TimeSpan.FromSeconds(
                    httpClientConfig.RetryDelaySeconds * Math.Pow(2, retryAttempt - 1))));

        // Configurar HttpClient para Python Agent
        services.AddHttpClient<IPythonAgentClient, PythonAgentClient>(client =>
        {
            client.BaseAddress = new Uri(externalServices.PythonAgent.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(externalServices.PythonAgent.Timeout);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddTransientHttpErrorPolicy(policy =>
            policy.WaitAndRetryAsync(
                httpClientConfig.RetryCount,
                retryAttempt => TimeSpan.FromSeconds(
                    httpClientConfig.RetryDelaySeconds * Math.Pow(2, retryAttempt - 1))));

        return services;
    }
}
```

**Api/Program.cs** (atualização necessária):
```csharp
// Atualizar a chamada para AddInfrastructure:
builder.Services.AddInfrastructure(builder.Configuration);
```

## Validação

### 1. Validadores FluentValidation

**DeviceValidator** (Core/DeviceIot/Validators/DeviceValidator.cs):
```csharp
public class DeviceValidator : AbstractValidator<Device>
{
    public DeviceValidator()
    {
        RuleFor(d => d.Identifier)
            .NotEmpty()
            .WithMessage("Identificador do dispositivo é obrigatório")
            .MaximumLength(100)
            .WithMessage("Identificador não pode ter mais de 100 caracteres");

        RuleFor(d => d.Description)
            .NotEmpty()
            .WithMessage("Descrição do dispositivo é obrigatória")
            .MaximumLength(500)
            .WithMessage("Descrição não pode ter mais de 500 caracteres");

        RuleFor(d => d.Manufacturer)
            .NotEmpty()
            .WithMessage("Fabricante do dispositivo é obrigatório")
            .MaximumLength(200)
            .WithMessage("Fabricante não pode ter mais de 200 caracteres");

        RuleFor(d => d.Url)
            .Must(BeAValidUrl)
            .When(d => !string.IsNullOrWhiteSpace(d.Url))
            .WithMessage("URL do dispositivo deve ser válida");

        RuleFor(d => d.Commands)
            .NotNull()
            .WithMessage("Lista de comandos não pode ser nula");
    }

    private bool BeAValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
            && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }
}
```

**CommandExecutionRequestValidator** (Core/DeviceIot/Validators/CommandExecutionRequestValidator.cs):
```csharp
public class CommandExecutionRequestValidator : AbstractValidator<CommandExecutionRequest>
{
    public CommandExecutionRequestValidator()
    {
        RuleFor(r => r.CommandName)
            .NotEmpty()
            .WithMessage("Nome do comando é obrigatório");

        RuleFor(r => r.Parameters)
            .NotNull()
            .WithMessage("Parâmetros não podem ser nulos");
    }
}
```

## Tratamento de Erros

### 1. ErrorDetail Atualizado

**Core/Common/ErrorDetail.cs**:
```csharp
public record ErrorDetail
{
    public string Code { get; init; }
    public string Message { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }

    public ErrorDetail(string code, string message, Dictionary<string, string>? metadata = null)
    {
        Code = code;
        Message = message;
        Metadata = metadata;
    }
}
```

### 2. Códigos de Erro Padronizados

**Core/Common/ErrorCodes.cs**:
```csharp
public static class ErrorCodes
{
    // Erros de validação
    public const string ValidationError = "VALIDATION_ERROR";
    public const string MissingParameters = "MISSING_PARAMETERS";
    public const string InvalidParameter = "INVALID_PARAMETER";

    // Erros de recurso
    public const string DeviceNotFound = "DEVICE_NOT_FOUND";
    public const string CommandNotFound = "COMMAND_NOT_FOUND";
    public const string DeviceAlreadyExists = "DEVICE_ALREADY_EXISTS";

    // Erros de comunicação
    public const string NetworkError = "NETWORK_ERROR";
    public const string Timeout = "TIMEOUT";
    public const string ApiError = "API_ERROR";
    public const string AgentError = "AGENT_ERROR";

    // Erros de autorização
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";

    // Erros internos
    public const string InternalError = "INTERNAL_ERROR";
    public const string UnexpectedError = "UNEXPECTED_ERROR";
}
```

## Pacotes NuGet Necessários

### Core Project
```xml
<PackageReference Include="FluentValidation" Version="11.9.0" />
<PackageReference Include="FluentValidation.DependencyInjectionExtensions" Version="11.9.0" />
```

### Infrastructure Project
```xml
<PackageReference Include="Microsoft.Extensions.Http" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Http.Polly" Version="8.0.0" />
<PackageReference Include="Polly" Version="8.2.0" />
<PackageReference Include="Polly.Extensions.Http" Version="3.0.0" />
```

### API Project
```xml
<PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.0" />
<PackageReference Include="Swashbuckle.AspNetCore" Version="6.5.0" />
```

## Fluxo de Dados Completo

### Cenário 1: Listar Dispositivos
```
1. Frontend → GET /api/device
2. DeviceIotEndpoints.GetDevices()
3. DeviceService.GetAllDevicesAsync()
4. CIoTDApiClient.GetDevicesAsync() → GET https://api.ciotd.example.com/device
5. CIoTD API retorna lista de IDs
6. Resposta flui de volta: CIoTDApiClient → DeviceService → Endpoint → Frontend
```

### Cenário 2: Criar Dispositivo
```
1. Frontend → POST /api/device
   Body: { "identifier": "sensor-001", "description": "...", "manufacturer": "...", ... }
2. DeviceIotEndpoints.CreateDevice()
3. DeviceService.CreateDeviceAsync()
   a. Valida dados obrigatórios
   b. CIoTDApiClient.CreateDeviceAsync() → POST https://api.ciotd.example.com/device
   c. CIoTD API retorna dispositivo criado
   d. InMemoryDeviceRepository.AddAsync() - salva localmente
4. Resposta 201 Created com Location header
```

### Cenário 3: Executar Comando
```
1. Frontend → POST /api/device/sensor-001/execute-command
   Body: { "commandName": "read_temperature", "parameters": { "unit": "celsius" } }

2. DeviceIotEndpoints.ExecuteCommand()

3. DeviceService.ExecuteCommandAsync()
   a. Busca dispositivo (Repository ou CIoTD API)
   b. Valida se comando existe no schema do dispositivo
   c. Valida se todos os parâmetros obrigatórios foram fornecidos
   d. PythonAgentClient.ExecuteCommandAsync() → POST http://localhost:8000/execute
      Body: { "deviceId": "sensor-001", "command": "read_temperature", "parameters": {"unit": "celsius"} }

4. Python Agent (FastAPI):
   a. Recebe requisição REST no endpoint /execute
   b. Conecta ao dispositivo via Telnet (TCP) usando asyncio.open_connection
   c. Formata comando seguindo protocolo Telnet:
      - Obtém comando base de Device.commands[n].command.command
      - Concatena com valores dos parâmetros: "read_temperature celsius"
      - Adiciona terminador obrigatório \r: "read_temperature celsius\r"
   d. Envia string formatada para dispositivo via socket TCP
   e. Aguarda resposta do dispositivo (lê até encontrar \r)
   f. Parseia resposta conforme Device.commands[n].format
   g. Retorna JSON: { "success": true, "response": "25.5" }

5. Resposta flui de volta: PythonAgent → DeviceService → Endpoint → Frontend

NOTA IMPORTANTE:
- O Backend C# apenas valida e encaminha a requisição
- O Python Agent é responsável por TODA a lógica de comunicação Telnet/TCP
- O FastAPI não gerencia Telnet automaticamente - deve usar asyncio.open_connection
- O terminador \r é OBRIGATÓRIO para que o dispositivo processe o comando
```

## Estratégia de Sincronização

### Opção 1: API CIoTD como Fonte Primária
- Todas as operações CRUD vão primeiro para a API CIoTD
- Repositório local atua como cache
- Vantagem: Dados sempre sincronizados com a plataforma
- Desvantagem: Dependência da disponibilidade da API

### Opção 2: Repositório Local como Fonte Primária
- Operações CRUD salvam primeiro localmente
- Sincronização com API CIoTD é assíncrona (background job)
- Vantagem: Maior resiliência e performance
- Desvantagem: Possível inconsistência temporária

**Recomendação**: Implementar Opção 1 inicialmente (mais simples), com fallback para dados locais em caso de falha da API.

## Considerações de Segurança (Para Implementação Futura)

Embora autenticação/autorização estejam fora do escopo atual, o design já prepara para:

1. **Basic Auth**: Endpoints já têm `.RequireAuthorization()`
2. **Ownership Validation**: Métodos Update/Delete já recebem `userId`
3. **API Keys**: Headers podem ser adicionados aos HttpClients
4. **Rate Limiting**: Pode ser configurado no Program.cs
5. **CORS**: Deve ser configurado para permitir frontend Angular

## Testes Recomendados

### Testes Unitários
- DeviceService com mocks de Repository e Clients
- Validadores FluentValidation
- Lógica de validação de comandos e parâmetros

### Testes de Integração
- Endpoints com TestServer
- Integração com repositório em memória
- Simulação de respostas da API CIoTD e Python Agent

### Testes de Contrato
- Validar schemas OpenAPI
- Garantir compatibilidade com especificação CIoTD

## Próximos Passos de Implementação

1. **Criar interfaces e modelos** (Core/DeviceIot/Abstractions)
2. **Implementar repositório em memória** (Infrastruture/DeviceIot/Repository)
3. **Implementar clientes HTTP** (Infrastruture/DeviceIot/Integrations)
4. **Atualizar DeviceService** com novas dependências
5. **Adicionar endpoint de execução de comandos**
6. **Configurar injeção de dependências**
7. **Atualizar appsettings.json** com URLs dos serviços
8. **Adicionar validadores FluentValidation**
9. **Testar integração end-to-end**
10. **Documentar API com Swagger/OpenAPI**

## Propriedades de Corretude

### Propriedade 1: Consistência de Dados
**Valida: Requisito 1.3, 1.4**
- Para todo dispositivo criado, deve existir um identificador único
- Para toda operação de atualização bem-sucedida, os dados locais devem refletir as mudanças

### Propriedade 2: Validação de Comandos
**Valida: Requisito 4.3, 4.4, 4.5**
- Para toda execução de comando, o dispositivo deve existir
- Para toda execução de comando, o comando deve estar no schema do dispositivo
- Para toda execução de comando, todos os parâmetros obrigatórios devem estar presentes

### Propriedade 3: Tratamento de Erros
**Valida: Requisito 6.1, 6.2, 6.4**
- Para toda falha de comunicação externa, deve haver log apropriado
- Para toda falha de comunicação externa, deve retornar Result com erro estruturado
- Para toda exceção inesperada, deve retornar resposta HTTP 500 com detalhes

### Propriedade 4: Timeout e Resiliência
**Valida: Requisito 7.1, 7.2, 7.3**
- Para toda requisição HTTP, deve haver timeout configurado
- Para toda falha transiente, deve haver retry com backoff exponencial
- Para erros 4xx, não deve haver retry

## Conclusão

Este design completa a API de Gerenciamento de Dispositivos IoT seguindo os princípios da Clean Architecture e mantendo compatibilidade com o código existente. A implementação adiciona todas as funcionalidades necessárias para integração com a plataforma CIoTD e o Python Agent, permitindo gerenciamento completo de dispositivos e execução de comandos IoT.

O design prioriza:
- **Separação de responsabilidades** entre camadas
- **Testabilidade** através de interfaces e injeção de dependências
- **Resiliência** com retry policies e tratamento de erros
- **Extensibilidade** para futuras melhorias (autenticação, persistência em banco de dados, etc.)
- **Manutenibilidade** com código limpo e bem documentado
