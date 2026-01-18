# Documento de Design - Verificação de Integração

## Visão Geral

Este documento descreve o design técnico para validar e garantir a integração completa entre os três componentes do ecossistema IoT:

- **Frontend Angular 20**: Interface web com Signals e RxJS
- **Backend C# .NET 10**: API de negócios com Clean Architecture
- **Python Agent FastAPI**: Proxy assíncrono TCP/Telnet

O design foca em validar a comunicação end-to-end, desde a interface do usuário até a execução de comandos em dispositivos IoT, garantindo que todos os protocolos, formatos de dados e tratamentos de erro estejam corretos.

## Arquitetura

### Arquitetura de Alto Nível

```
┌─────────────────────────────────────────────────────────────────┐
│                        User Browser                             │
│                     (http://localhost:4200)                     │
└────────────────────────────┬────────────────────────────────────┘
                             │ HTTP REST + Basic Auth
                             │ Authorization: Basic <token>
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Frontend Angular 20                          │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Components:                                             │  │
│  │  • LoginComponent (autenticação)                         │  │
│  │  • DeviceListComponent (listagem)                        │  │
│  │  │  • DeviceDetailComponent (detalhes)                   │  │
│  │  • CommandFormComponent (execução)                       │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Services:                                               │  │
│  │  • AuthService (gerenciamento de sessão)                 │  │
│  │  • DeviceService (chamadas HTTP)                         │  │
│  │  • NotificationService (feedback ao usuário)             │  │
│  └──────────────────────────────────────────────────────────┘  │
└────────────────────────────┬────────────────────────────────────┘
                             │ HTTP REST + JSON
                             │ GET/POST /api/device
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│              Backend C# .NET 10 (Port 5045)                     │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  API Layer (Minimal APIs):                              │  │
│  │  • DeviceIotEndpoints                                    │  │
│  │  • BasicAuthenticationHandler                            │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Core Layer (Business Logic):                           │  │
│  │  • IDeviceService / DeviceService                        │  │
│  │  • Device, Command, CommandExecutionRequest             │  │
│  │  • Result<T> (padrão de resposta)                       │  │
│  │  • ErrorCodes (códigos padronizados)                    │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Infrastructure Layer:                                   │  │
│  │  • ICIoTDApiClient / CIoTDApiClient                      │  │
│  │  • IPythonAgentClient / PythonAgentClient                │  │
│  │  • Polly (retry + circuit breaker)                      │  │
│  └──────────────────────────────────────────────────────────┘  │
└────────┬────────────────────────────────────┬──────────────────┘
         │                                    │
         │ HTTP REST                          │ HTTP REST
         │ GET /device                        │ POST /device/execute
         │ GET /device/{id}                   │ POST /device/validate
         ▼                                    ▼
┌─────────────────────┐         ┌─────────────────────────────────┐
│   CIoTD API Mock    │         │  Python Agent (Port 8000)       │
│  (Device Metadata)  │         │  ┌──────────────────────────┐   │
└─────────────────────┘         │  │  FastAPI Endpoints:      │   │
                                │  │  • /health               │   │
                                │  │  • /device/execute       │   │
                                │  │  • /device/validate      │   │
                                │  └──────────────────────────┘   │
                                │  ┌──────────────────────────┐   │
                                │  │  Services:               │   │
                                │  │  • DeviceService         │   │
                                │  │  • MockDeviceService     │   │
                                │  │  • RealDeviceService     │   │
                                │  └──────────────────────────┘   │
                                │  ┌──────────────────────────┐   │
                                │  │  Infrastructure:         │   │
                                │  │  • TCPClient (asyncio)   │   │
                                │  │  • Structured Logging    │   │
                                │  └──────────────────────────┘   │
                                └────────────┬────────────────────┘
                                             │ TCP/Telnet
                                             │ comando + params + \r
                                             ▼
                                    ┌─────────────────┐
                                    │  IoT Devices    │
                                    │  (Physical or   │
                                    │   Simulated)    │
                                    └─────────────────┘
```

### Fluxo de Comunicação

**Fluxo de Execução de Comando (Happy Path):**

1. **User → Frontend**: Usuário seleciona dispositivo e comando, preenche parâmetros
2. **Frontend → Backend C#**: POST /api/device/{id}/execute-command com Basic Auth
3. **Backend C# → CIoTD API**: GET /device/{id} para obter schema do dispositivo
4. **Backend C#**: Valida comando existe e parâmetros obrigatórios fornecidos
5. **Backend C# → Python Agent**: POST /device/execute com device_id, command, parameters
6. **Python Agent**: Formata comando como `{command} {param1} {param2}\r`
7. **Python Agent → Device**: Envia comando via TCP/Telnet
8. **Device → Python Agent**: Retorna resposta terminada por `\r`
9. **Python Agent → Backend C#**: Retorna CommandResponse com success=true
10. **Backend C# → Frontend**: Retorna Result<CommandExecutionResult> com isSuccess=true
11. **Frontend → User**: Exibe resposta do comando

## Componentes e Interfaces

### Frontend Angular 20

#### DeviceService

```typescript
export class DeviceService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = 'http://localhost:5045/api/device';
  
  // Autenticação
  private getHeaders(): HttpHeaders {
    const credentials = btoa('admin:admin123');
    return new HttpHeaders({
      'Authorization': `Basic ${credentials}`,
      'Content-Type': 'application/json'
    });
  }
  
  // Endpoints
  getDevices(): Observable<ApiResponse<DeviceList>>;
  getDeviceById(id: string): Observable<ApiResponse<Device>>;
  executeCommand(deviceId: string, request: CommandExecutionRequest): Observable<ApiResponse<CommandExecutionResult>>;
}
```

#### Modelos TypeScript

```typescript
interface ApiResponse<T> {
  isSuccess: boolean;
  value: T | null;
  errors: ErrorDetail[];
}

interface Device {
  identifier: string;
  description: string;
  manufacturer: string;
  url: string;
  commands: CommandDescription[];
}

interface CommandDescription {
  name: string;
  description: string;
  command: Command;
}

interface Command {
  commandString: string;
  parameters: Parameter[];
}

interface Parameter {
  name: string;
  description: string;
}

interface CommandExecutionRequest {
  deviceId: string;
  command: string;
  parameters: Record<string, string>;
}

interface CommandExecutionResult {
  success: boolean;
  response: string;
  error: string | null;
}
```

### Backend C# .NET 10

#### DeviceService

```csharp
public interface IDeviceService
{
    Task<Result<DeviceList>> GetAllDevicesAsync(CancellationToken cancellationToken);
    Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken);
    Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string commandName, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken);
}

public class DeviceService : IDeviceService
{
    private readonly ICIoTDApiClient _ciotdClient;
    private readonly IPythonAgentClient _pythonAgent;
    private readonly ILogger<DeviceService> _logger;
    
    public async Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string commandName, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken)
    {
        // 1. Obter device da CIoTD API
        var deviceResult = await _ciotdClient.GetDeviceByIdAsync(deviceId, cancellationToken);
        if (!deviceResult.IsSuccess) return Result<CommandExecutionResult>.Fail(deviceResult.Errors);
        
        // 2. Validar comando existe
        var command = device.Commands?.FirstOrDefault(c => c.Name == commandName);
        if (command == null)
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.CommandNotFound, $"Comando '{commandName}' não encontrado") 
            });
        
        // 3. Validar parâmetros obrigatórios
        var requiredParams = command.Command.Parameters.Select(p => p.Name).ToList();
        var providedParams = parameters.Keys.ToList();
        var missingParams = requiredParams.Except(providedParams).ToList();
        
        if (missingParams.Any())
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.MissingParameters, $"Parâmetros faltando: {string.Join(", ", missingParams)}") 
            });
        
        // 4. Executar via Python Agent
        return await _pythonAgent.ExecuteCommandAsync(deviceId, commandName, parameters, cancellationToken);
    }
}
```

#### CIoTDApiClient

```csharp
public interface ICIoTDApiClient
{
    Task<Result<DeviceList>> GetAllDevicesAsync(CancellationToken cancellationToken);
    Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken);
}

public class CIoTDApiClient : ICIoTDApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CIoTDApiClient> _logger;
    
    public async Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/device/{id}", cancellationToken);
            
            if (response.StatusCode == HttpStatusCode.NotFound)
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {id} não encontrado") 
                });
            
            response.EnsureSuccessStatusCode();
            var device = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);
            return Result<Device>.Ok(device);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao buscar dispositivo {DeviceId}", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com CIoTD API") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout ao buscar dispositivo {DeviceId}", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com CIoTD API") 
            });
        }
    }
}
```

#### PythonAgentClient

```csharp
public interface IPythonAgentClient
{
    Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string command, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken);
}

public class PythonAgentClient : IPythonAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PythonAgentClient> _logger;
    
    public async Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId, 
        string command, 
        Dictionary<string, string> parameters, 
        CancellationToken cancellationToken)
    {
        try
        {
            var request = new
            {
                device_id = deviceId,
                command = command,
                parameters = parameters.Select(kvp => kvp.Value).ToList()
            };
            
            var response = await _httpClient.PostAsJsonAsync("/device/execute", request, cancellationToken);
            
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                var errorContent = await response.Content.ReadFromJsonAsync<PythonAgentErrorResponse>(cancellationToken);
                return Result<CommandExecutionResult>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.NetworkError, errorContent?.Error?.Message ?? "Falha na conexão com dispositivo") 
                });
            }
            
            if (response.StatusCode == HttpStatusCode.GatewayTimeout)
            {
                var errorContent = await response.Content.ReadFromJsonAsync<PythonAgentErrorResponse>(cancellationToken);
                return Result<CommandExecutionResult>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.Timeout, errorContent?.Error?.Message ?? "Timeout na execução do comando") 
                });
            }
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<PythonAgentCommandResponse>(cancellationToken);
            
            var executionResult = new CommandExecutionResult
            {
                Success = result.Success,
                Response = result.Data?.ToString() ?? string.Empty,
                Error = result.Error?.Message
            };
            
            return Result<CommandExecutionResult>.Ok(executionResult);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao executar comando no Python Agent");
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com Python Agent") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout ao executar comando no Python Agent");
            return Result<CommandExecutionResult>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com Python Agent") 
            });
        }
    }
}
```

### Python Agent FastAPI

#### DeviceService

```python
class DeviceService:
    def __init__(self, use_mock: bool, tcp_timeout: int):
        self.use_mock = use_mock
        self.tcp_timeout = tcp_timeout
        self.implementation = MockDeviceService() if use_mock else RealDeviceService(tcp_timeout)
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str], 
        host: Optional[str], 
        port: Optional[int]
    ) -> Dict[str, Any]:
        return await self.implementation.execute_command(device_id, command, parameters, host, port)
```

#### RealDeviceService (TCP/Telnet)

```python
class RealDeviceService:
    def __init__(self, tcp_timeout: int):
        self.tcp_timeout = tcp_timeout
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str], 
        host: str, 
        port: int
    ) -> Dict[str, Any]:
        start_time = time.time()
        
        try:
            # Formatar comando: comando + parâmetros + \r
            command_string = f"{command} {' '.join(parameters)}\r"
            
            # Abrir conexão TCP
            reader, writer = await asyncio.wait_for(
                asyncio.open_connection(host, port),
                timeout=self.tcp_timeout
            )
            
            # Enviar comando
            writer.write(command_string.encode())
            await writer.drain()
            
            # Ler resposta até \r
            response_bytes = await asyncio.wait_for(
                reader.readuntil(b'\r'),
                timeout=self.tcp_timeout
            )
            
            # Decodificar e remover \r
            response = response_bytes.decode().rstrip('\r')
            
            # Fechar conexão
            writer.close()
            await writer.wait_closed()
            
            execution_time_ms = int((time.time() - start_time) * 1000)
            
            return {
                "response": response,
                "execution_time_ms": execution_time_ms
            }
            
        except asyncio.TimeoutError:
            raise asyncio.TimeoutError("Device did not respond within timeout period")
        except (ConnectionRefusedError, OSError) as e:
            raise ConnectionError(f"Failed to connect to device {device_id}: {str(e)}")
```

## Modelos de Dados

### Modelos do Frontend (TypeScript)

```typescript
// Resposta padronizada da API C#
interface ApiResponse<T> {
  isSuccess: boolean;
  value: T | null;
  errors: ErrorDetail[];
}

interface ErrorDetail {
  code: string;
  message: string;
  metadata?: Record<string, unknown> | null;
}

// Modelos de dispositivo
interface DeviceList {
  devices: string[];
}

interface Device {
  identifier: string;
  description: string;
  manufacturer: string;
  url: string;
  commands: CommandDescription[];
}

interface CommandDescription {
  name: string;
  description: string;
  command: Command;
}

interface Command {
  commandString: string;
  parameters: Parameter[];
}

interface Parameter {
  name: string;
  description: string;
}

// Modelos de execução
interface CommandExecutionRequest {
  deviceId: string;
  command: string;
  parameters: Record<string, string>;
}

interface CommandExecutionResult {
  success: boolean;
  response: string;
  error: string | null;
}
```

### Modelos do Backend C#

```csharp
// Padrão Result<T>
public class Result<T>
{
    public bool IsSuccess { get; init; }
    public T? Value { get; init; }
    public IReadOnlyList<ErrorDetail> Errors { get; init; } = Array.Empty<ErrorDetail>();
    
    public static Result<T> Ok(T value) => new() { IsSuccess = true, Value = value };
    public static Result<T> Fail(IEnumerable<ErrorDetail> errors) => new() { IsSuccess = false, Errors = errors.ToList() };
}

public record ErrorDetail(string Code, string Message, Dictionary<string, object>? Metadata = null);

// Códigos de erro padronizados
public static class ErrorCodes
{
    public const string DeviceNotFound = "DEVICE_NOT_FOUND";
    public const string CommandNotFound = "COMMAND_NOT_FOUND";
    public const string MissingParameters = "MISSING_PARAMETERS";
    public const string NetworkError = "NETWORK_ERROR";
    public const string Timeout = "TIMEOUT";
}

// Modelos de dispositivo
public record Device
{
    public string Identifier { get; init; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public List<CommandDescription> Commands { get; set; } = new();
}

public record CommandDescription
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Command Command { get; set; } = new();
}

public record Command
{
    public string CommandString { get; set; } = string.Empty;
    public List<Parameter> Parameters { get; set; } = new();
}

public record Parameter
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

// Modelos de execução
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

### Modelos do Python Agent

```python
# Modelos de requisição
class CommandRequest(BaseModel):
    device_id: str = Field(..., description="Identificador único do dispositivo")
    command: str = Field(..., description="Nome do comando")
    parameters: List[str] = Field(default_factory=list, description="Parâmetros do comando")
    host: Optional[str] = Field(None, description="Endereço IP do dispositivo")
    port: Optional[int] = Field(None, ge=1, le=65535, description="Porta TCP do dispositivo")

# Modelos de resposta
class CommandResponse(BaseModel):
    success: bool
    data: Optional[Dict[str, Any]] = None
    error: Optional[ErrorDetail] = None
    execution_time_ms: Optional[int] = None

class ErrorDetail(BaseModel):
    code: str
    message: str
```

## Protocolo de Comunicação Telnet/TCP

### Formato de Comando

**Estrutura:**
```
{command} {param1} {param2} ... {paramN}\r
```

**Componentes:**
- `{command}`: String do comando (ex: "READ_TEMP", "SET_VALVE")
- `{param1}, {param2}, ...`: Parâmetros separados por espaço
- `\r`: Terminador Carriage Return (OBRIGATÓRIO)

**Exemplos:**
```
READ_TEMP celsius\r
SET_VALVE open\r
GET_STATUS\r
```

### Formato de Resposta

**Estrutura:**
```
{response_data}\r
```

**Componentes:**
- `{response_data}`: Dados de resposta do dispositivo
- `\r`: Terminador Carriage Return

**Exemplos:**
```
25.5\r
OK\r
{"temperature": 25.5, "humidity": 60.2}\r
```

### Regras Críticas

1. **Terminador Obrigatório**: O caractere `\r` é OBRIGATÓRIO ao final de cada comando
2. **Sem Terminador = Sem Processamento**: Dispositivos IoT NÃO processarão comandos sem `\r`
3. **Leitura até Terminador**: Python Agent deve ler resposta até encontrar `\r`
4. **Remoção do Terminador**: Python Agent deve remover `\r` antes de retornar resposta
5. **Timeout**: Conexão TCP deve ter timeout configurável (padrão: 30 segundos)

## Configuração

### Frontend (environment.ts)

```typescript
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5045/api',
  auth: {
    username: 'admin',
    password: 'admin123'
  }
};
```

### Backend C# (appsettings.json)

```json
{
  "Authentication": {
    "Username": "admin",
    "Password": "admin123"
  },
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

### Python Agent (.env)

```env
SERVICE_NAME=device-agent-api
SERVICE_VERSION=1.0.0
USE_MOCK=true
TCP_TIMEOUT=30
RATE_LIMIT=100/minute
LOG_LEVEL=INFO
LOG_FORMAT=json
HOST=0.0.0.0
PORT=8000
```

## Tratamento de Erros

### Códigos de Erro Padronizados

| Código | Descrição | HTTP Status | Componente |
|--------|-----------|-------------|------------|
| `DEVICE_NOT_FOUND` | Dispositivo não encontrado | 404 | Backend C# |
| `COMMAND_NOT_FOUND` | Comando não existe no schema | 400 | Backend C# |
| `MISSING_PARAMETERS` | Parâmetros obrigatórios ausentes | 400 | Backend C# |
| `NETWORK_ERROR` | Erro de comunicação HTTP | 503 | Backend C# |
| `TIMEOUT` | Timeout em requisição HTTP | 504 | Backend C# |
| `CONNECTION_FAILED` | Falha na conexão TCP | 503 | Python Agent |
| `DEVICE_TIMEOUT` | Timeout na comunicação TCP | 504 | Python Agent |
| `VALIDATION_ERROR` | Erro de validação de dados | 422 | Python Agent |

### Estratégia de Tratamento

**Frontend:**
- Captura erros HTTP via interceptor
- Exibe mensagens amigáveis via NotificationService
- Mantém estado de loading durante requisições
- Permite retry manual em caso de erro

**Backend C#:**
- Usa padrão `Result<T>` para encapsular sucesso/falha
- Retorna códigos HTTP apropriados (200, 400, 404, 503, 504)
- Loga todos os erros com contexto completo
- Usa Polly para retry automático (3 tentativas, backoff exponencial)

**Python Agent:**
- Usa handlers globais de exceção
- Retorna formato padronizado `CommandResponse`
- Loga erros com stack trace completo
- NÃO faz retry (responsabilidade do Backend C#)

## Estratégia de Testes

### Abordagem Dual de Testes

Este projeto utiliza uma abordagem dual combinando:

1. **Testes Unitários**: Validam exemplos específicos, casos extremos e condições de erro
2. **Testes Baseados em Propriedades**: Validam propriedades universais através de múltiplas entradas geradas

Ambas as abordagens são complementares e necessárias para cobertura abrangente.

### Testes de Integração End-to-End

**Objetivo**: Validar comunicação completa Frontend → Backend C# → Python Agent

**Ferramentas**:
- **Frontend**: Jasmine + Karma + fast-check (property-based testing)
- **Backend C#**: xUnit + Moq + FluentAssertions
- **Python Agent**: pytest + Hypothesis (property-based testing)

**Cenários de Teste**:

1. **Autenticação**:
   - Requisição sem auth retorna 401
   - Requisição com credenciais inválidas retorna 401
   - Requisição com credenciais válidas retorna 200

2. **Listagem de Dispositivos**:
   - GET /api/device retorna lista de identificadores
   - Erro de rede retorna NETWORK_ERROR
   - Timeout retorna TIMEOUT

3. **Detalhes de Dispositivo**:
   - GET /api/device/{id} retorna Device completo
   - Dispositivo inexistente retorna DEVICE_NOT_FOUND
   - Erro de rede retorna NETWORK_ERROR

4. **Execução de Comando**:
   - Comando válido retorna CommandExecutionResult com success=true
   - Comando inexistente retorna COMMAND_NOT_FOUND
   - Parâmetros faltando retorna MISSING_PARAMETERS
   - Dispositivo inexistente retorna DEVICE_NOT_FOUND
   - Timeout TCP retorna DEVICE_TIMEOUT
   - Falha de conexão TCP retorna CONNECTION_FAILED

### Configuração de Testes de Propriedade

**Requisitos**:
- Mínimo 100 iterações por teste de propriedade
- Cada teste deve referenciar propriedade do design
- Tag format: `Feature: integration-verification, Property {number}: {property_text}`

**Exemplo (TypeScript com fast-check)**:
```typescript
// Feature: integration-verification, Property 1: URL Configuration Consistency
it('should always include /api prefix in device URLs', () => {
  fc.assert(
    fc.property(fc.string(), (deviceId) => {
      const url = deviceService.buildDeviceUrl(deviceId);
      expect(url).toContain('/api/device');
    }),
    { numRuns: 100 }
  );
});
```

**Exemplo (C# com FsCheck)**:
```csharp
// Feature: integration-verification, Property 2: Result Pattern Consistency
[Property]
public Property Result_Should_Always_Have_IsSuccess_And_Errors()
{
    return Prop.ForAll<string>(deviceId =>
    {
        var result = deviceService.GetDeviceByIdAsync(deviceId, CancellationToken.None).Result;
        return result.IsSuccess || result.Errors.Any();
    });
}
```

**Exemplo (Python com Hypothesis)**:
```python
# Feature: integration-verification, Property 3: TCP Command Format Consistency
@given(command=st.text(min_size=1), parameters=st.lists(st.text(min_size=1)))
def test_command_format_always_ends_with_carriage_return(command, parameters):
    formatted = format_tcp_command(command, parameters)
    assert formatted.endswith('\r')
    assert formatted.startswith(command)
```



## Propriedades de Corretude

Uma propriedade é uma característica ou comportamento que deve ser verdadeiro em todas as execuções válidas de um sistema - essencialmente, uma declaração formal sobre o que o sistema deve fazer. Propriedades servem como ponte entre especificações legíveis por humanos e garantias de corretude verificáveis por máquina.

### Propriedade 1: Consistência de Prefixo de URL
*Para qualquer* device ID, quando o Frontend constrói uma URL de dispositivo, a URL deve sempre conter o prefixo `/api/device`.

**Valida: Requisitos 1.4**

### Propriedade 2: Corretude de Codificação Base64
*Para qualquer* par de username e password, quando o Frontend codifica credenciais para Basic Auth, a string codificada deve decodificar de volta para as credenciais originais.

**Valida: Requisitos 2.2**

### Propriedade 3: Presença de Header de Autorização
*Para qualquer* requisição HTTP do Frontend para Backend C#, a requisição deve incluir um header `Authorization` com esquema `Basic`.

**Valida: Requisitos 2.3**

### Propriedade 4: Rejeição de Credenciais Inválidas
*Para quaisquer* credenciais inválidas (que não correspondam a admin:admin123), quando Backend C# recebe uma requisição, ele deve retornar HTTP 401.

**Valida: Requisitos 2.5**

### Propriedade 5: Padrão Result para Sucesso
*Para qualquer* resposta de API bem-sucedida, o objeto Result<T> deve ter `isSuccess=true`, `value` populado e `errors` vazio.

**Valida: Requisitos 3.3, 4.3, 5.11**

### Propriedade 6: Completude de Exibição de Dispositivo
*Para qualquer* objeto Device recebido pelo Frontend, ao renderizar detalhes do dispositivo, todos os campos obrigatórios (identifier, description, manufacturer, url, commands) devem ser exibidos.

**Valida: Requisitos 4.4**

### Propriedade 7: Geração Dinâmica de Formulário
*Para qualquer* comando com parâmetros, quando Frontend gera formulário de input, o número de campos de input deve ser igual ao número de parâmetros em command.parameters.

**Valida: Requisitos 5.1**

### Propriedade 8: Validação de Comando Contra Schema
*Para qualquer* requisição de execução de comando, quando Backend C# valida o comando, ele deve verificar que o nome do comando existe no schema de comandos do dispositivo.

**Valida: Requisitos 5.3**

### Propriedade 9: Validação de Parâmetros Obrigatórios
*Para qualquer* comando com parâmetros obrigatórios, quando Backend C# valida a requisição, ele deve verificar que todos os nomes de parâmetros obrigatórios estão presentes no dicionário de parâmetros fornecido.

**Valida: Requisitos 5.5**

### Propriedade 10: Consistência de Formato de Comando TCP
*Para qualquer* comando e lista de parâmetros, quando Python Agent formata o comando TCP, o formato deve ser `{command} {param1} {param2} ... {paramN}\r` com parâmetros separados por espaço.

**Valida: Requisitos 5.8, 8.1**

### Propriedade 11: Presença de Terminador Carriage Return
*Para qualquer* comando TCP formatado pelo Python Agent, a string do comando deve sempre terminar com o caractere carriage return `\r`.

**Valida: Requisitos 5.9, 8.2**

### Propriedade 12: Remoção de Terminador de Resposta
*Para qualquer* resposta de dispositivo contendo `\r`, quando Python Agent processa a resposta, a string retornada não deve conter o terminador `\r`.

**Valida: Requisitos 8.5**

### Propriedade 13: Completude de Logging de Requisição do Frontend
*Para qualquer* requisição HTTP feita pelo Frontend, a entrada de log deve conter método, URL e device_id (quando aplicável).

**Valida: Requisitos 11.1**

### Propriedade 14: Completude de Logging de Requisição do Backend
*Para qualquer* requisição de execução de comando recebida pelo Backend C#, a entrada de log deve conter device_id, nome do comando e parâmetros.

**Valida: Requisitos 11.2**

### Propriedade 15: Completude de Logging de Chamada Externa do Backend
*Para qualquer* chamada de serviço externo feita pelo Backend C#, a entrada de log deve conter URL de destino, timeout configurado e status do resultado.

**Valida: Requisitos 11.3**

### Propriedade 16: Completude de Logging de Requisição do Python Agent
*Para qualquer* requisição de execução de comando recebida pelo Python Agent, a entrada de log deve conter device_id, command, host e port.

**Valida: Requisitos 11.4**

### Propriedade 17: Completude de Logging de Execução do Python Agent
*Para qualquer* comando TCP executado pelo Python Agent, a entrada de log deve conter a string do comando formatado e tempo de execução em milissegundos.

**Valida: Requisitos 11.5**

### Propriedade 18: Completude de Logging de Erros
*Para qualquer* erro que ocorre em qualquer componente, a entrada de log deve conter o stack trace completo e informações contextuais (device_id, command, etc.).

**Valida: Requisitos 11.6**

### Resumo de Reflexão de Propriedades

Após analisar todos os 78 critérios de aceitação, identifiquei 18 propriedades únicas testáveis. Vários critérios foram consolidados:

- **Propriedades 5.9 e 8.2** (ambas sobre terminador `\r`) foram combinadas na Propriedade 11
- **Propriedades 5.8 e 8.1** (ambas sobre formatação de comando) foram combinadas na Propriedade 10
- **Propriedades 3.3, 4.3 e 5.11** (todas sobre padrão Result<T> para sucesso) foram combinadas na Propriedade 5
- **Propriedades de logging 11.1-11.6** foram mantidas separadas pois validam diferentes componentes e contextos

Os critérios restantes são:
- **Exemplos** (casos de teste específicos como "auth ausente retorna 401")
- **Casos extremos** (tratados por geradores de testes de propriedade)
- **Não testáveis** (decisões arquiteturais, configuração CORS, comportamento de dispositivo)

