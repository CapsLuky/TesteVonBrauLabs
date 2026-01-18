# Documento de Requisitos - API de Gerenciamento de Dispositivos IoT

## Introdução

Esta especificação define os requisitos para implementar a API de Gerenciamento de Dispositivos IoT em .NET 10 com C# 14, conforme o desafio do Centro de Pesquisas Wernher von Braun.

O sistema atua como **Backend de Negócios** no "Trio de Ferro", integrando-se com:
- **API CIoTD** (mock): Plataforma de dispositivos IoT
- **Python Agent** (FastAPI): Proxy para comunicação Telnet/TCP com dispositivos físicos
- **Frontend Angular**: Interface de usuário (fora do escopo deste documento)

A implementação segue Clean Architecture com três camadas: API (apresentação), Core (lógica de negócio) e Infrastructure (integrações externas).

## Glossário

- **CIoTD_API**: Community IoT Device - API REST mock que gerencia metadados de dispositivos IoT
- **Python_Agent**: Serviço FastAPI que gerencia comunicação Telnet/TCP com dispositivos IoT físicos
- **Device_Service**: Serviço de lógica de negócio para consultar dispositivos e executar comandos
- **System**: A API de Gerenciamento de Dispositivos IoT em .NET 10 sendo implementada
- **Result<T>**: Padrão de resposta unificado (Core.Common.Result<T>) para encapsular sucesso/falha

## Escopo do Desafio

### O que ESTÁ no escopo:
1. ✅ Listar dispositivos da plataforma CIoTD
2. ✅ Obter detalhes de um dispositivo específico
3. ✅ Executar comandos em dispositivos via Python Agent
4. ✅ Validação de comandos e parâmetros
5. ✅ Tratamento de erros e logging
6. ✅ Testes automatizados (unitários e integração)
7. ✅ Padrão Result<T> para todas as respostas
8. ✅ **Autenticação Basic Auth (JÁ IMPLEMENTADA)**

### O que NÃO ESTÁ no escopo (será mock ou implementação futura):
- ❌ Criar/Atualizar/Deletar dispositivos (responsabilidade da CIoTD mock)
- ❌ Persistência em banco de dados (dados vêm da CIoTD mock)
- ❌ Repositório local (não há necessidade de cache)

## Requisitos Funcionais

### Requisito 1: Consulta de Dispositivos

**História de Usuário:** Como desenvolvedor frontend, quero listar todos os dispositivos disponíveis, para que os usuários possam visualizar os dispositivos cadastrados na plataforma.

#### Critérios de Aceitação

1. O Sistema DEVE expor endpoint GET /api/device que retorna lista de identificadores de dispositivos
2. O Sistema DEVE chamar a API CIoTD (GET /device) para obter a lista de dispositivos
3. O Sistema DEVE retornar Result<DeviceList> encapsulando a resposta
4. QUANDO a API CIoTD estiver indisponível, O Sistema DEVE retornar Result com IsSuccess=false e erro apropriado
5. QUANDO a API CIoTD retornar sucesso, O Sistema DEVE retornar Result com IsSuccess=true e lista de IDs
6. O Sistema DEVE registrar logs de todas as operações (sucesso e falha)

### Requisito 2: Detalhes de Dispositivo

**História de Usuário:** Como desenvolvedor frontend, quero obter detalhes completos de um dispositivo, para que os usuários possam ver fabricante, descrição e comandos disponíveis.

#### Critérios de Aceitação

1. O Sistema DEVE expor endpoint GET /api/device/{id} que retorna detalhes do dispositivo
2. O Sistema DEVE chamar a API CIoTD (GET /device/{id}) para obter os detalhes
3. O Sistema DEVE retornar Result<Device> encapsulando a resposta
4. QUANDO o dispositivo não existir, O Sistema DEVE retornar Result com IsSuccess=false e erro "DeviceNotFound"
5. QUANDO o dispositivo existir, O Sistema DEVE retornar Result com IsSuccess=true e dados completos do dispositivo
6. Os dados do dispositivo DEVEM incluir: identifier, description, manufacturer, url e lista de commands
7. Cada comando DEVE incluir: operation, description, command (com parameters), result e format

### Requisito 3: Execução de Comandos

**História de Usuário:** Como desenvolvedor frontend, quero executar comandos em dispositivos IoT, para que os usuários possam interagir com os dispositivos através da interface.

**Contexto do Fluxo de Execução:**
O fluxo completo de execução de comandos segue esta sequência:
1. Frontend envia requisição ao Backend C# com comando e parâmetros
2. Backend C# valida dispositivo, comando e parâmetros
3. Backend C# encaminha para Python Agent via HTTP/REST
4. Python Agent:
   - Abre conexão TCP com dispositivo IoT
   - Formata comando: `Device.commands[n].command.command` + parâmetros + `\r`
   - Envia via Telnet
   - Aguarda resposta (string terminada em `\r`)
   - Parseia resposta conforme `Device.commands[n].format`
   - Retorna JSON para Backend C#
5. Backend C# retorna resultado para Frontend

#### Critérios de Aceitação

1. O Sistema DEVE expor endpoint POST /api/device/{id}/execute-command
2. O endpoint DEVE aceitar body com: commandName (string) e parameters (Dictionary<string, string>)
3. QUANDO receber requisição, O Sistema DEVE validar se o dispositivo existe (via CIoTD API)
4. QUANDO receber requisição, O Sistema DEVE validar se o comando existe no schema do dispositivo
5. QUANDO receber requisição, O Sistema DEVE validar se todos os parâmetros obrigatórios foram fornecidos
6. QUANDO validação passar, O Sistema DEVE encaminhar comando para Python Agent (POST /execute)
7. O Sistema DEVE enviar para Python Agent: deviceId, commandName e parameters
8. O Sistema DEVE retornar Result<CommandExecutionResult> encapsulando a resposta do Python Agent
9. QUANDO dispositivo não existir, O Sistema DEVE retornar Result com IsSuccess=false e erro "DeviceNotFound"
10. QUANDO comando não existir, O Sistema DEVE retornar Result com IsSuccess=false e erro "CommandNotFound"
11. QUANDO parâmetros estiverem faltando, O Sistema DEVE retornar Result com IsSuccess=false e erro "MissingParameters"
12. O Sistema NÃO DEVE implementar lógica de comunicação Telnet/TCP (responsabilidade do Python Agent)

### Requisito 4: Integração com API CIoTD

**História de Usuário:** Como integrador de sistemas, quero que a API se comunique com a plataforma CIoTD mock, para que dados de dispositivos sejam obtidos da fonte externa.

#### Critérios de Aceitação

1. O Sistema DEVE criar cliente HTTP para comunicação com API CIoTD
2. O Sistema DEVE configurar URL base da API CIoTD via appsettings.json
3. O Sistema DEVE implementar métodos: GetDevicesAsync() e GetDeviceByIdAsync()
4. O Sistema DEVE retornar Result<T> para todas as operações do cliente
5. QUANDO API CIoTD retornar erro HTTP, O Sistema DEVE converter para Result com IsSuccess=false
6. QUANDO API CIoTD timeout, O Sistema DEVE retornar Result com erro "Timeout"
7. O Sistema DEVE registrar logs de todas as chamadas à API CIoTD

### Requisito 5: Integração com Python Agent

**História de Usuário:** Como integrador de sistemas, quero que a API se comunique com o Python Agent, para que comandos sejam executados em dispositivos físicos via Telnet/TCP.

**Contexto do Protocolo Telnet/TCP:**
O Python Agent atua como um **proxy assíncrono** entre a API .NET e os dispositivos IoT físicos. A comunicação com os dispositivos ocorre via protocolo Telnet (TCP), seguindo estas regras:

- **Formato de Envio:** `Device.commands[n].command.command` + valores dos parâmetros separados por espaço + `\r` (Carriage Return)
  - Exemplo: Se o comando é "read_sensor" e o parâmetro é "temperature", envia: `read_sensor temperature\r`
- **Terminador Obrigatório:** A string DEVE ser finalizada com `\r`. Sem este terminador, o dispositivo não processará o comando.
- **Formato de Resposta:** O dispositivo retorna uma string finalizada por `\r`, cujo formato segue o schema definido em `Device.commands[n].format`
- **Responsabilidade do Python Agent:** 
  - Expor endpoints REST para receber intenção de comando
  - Implementar lógica de socket (ex: asyncio.open_connection) para comunicação TCP
  - Formatar comando com terminador `\r`
  - Enviar para dispositivo via Telnet
  - Ler resposta até encontrar `\r`
  - Parsear resposta conforme schema do comando
  - Retornar resultado como JSON

#### Critérios de Aceitação

1. O Sistema DEVE criar cliente HTTP para comunicação com Python Agent
2. O Sistema DEVE configurar URL base do Python Agent via appsettings.json
3. O Sistema DEVE implementar método ExecuteCommandAsync(deviceId, commandName, parameters)
4. O Sistema DEVE formatar requisição com: deviceId, command e parameters
5. O Sistema DEVE enviar parâmetros como Dictionary<string, string> para o Python Agent
6. O Sistema DEVE retornar Result<CommandExecutionResult> encapsulando resposta
7. QUANDO Python Agent retornar erro, O Sistema DEVE converter para Result com IsSuccess=false
8. QUANDO Python Agent timeout, O Sistema DEVE retornar Result com erro "Timeout"
9. O Sistema DEVE registrar logs de todas as execuções de comando
10. O Sistema NÃO DEVE implementar lógica Telnet/TCP (responsabilidade exclusiva do Python Agent)

### Requisito 6: Validação de Dados

**História de Usuário:** Como desenvolvedor, quero validação de entrada para execução de comandos, para que dados inválidos sejam rejeitados antes do processamento.

#### Critérios de Aceitação

1. O Sistema DEVE validar que deviceId não está vazio
2. O Sistema DEVE validar que commandName não está vazio
3. O Sistema DEVE validar que o comando existe no schema do dispositivo
4. O Sistema DEVE validar que todos os parâmetros obrigatórios foram fornecidos
5. QUANDO validação falhar, O Sistema DEVE retornar Result<T> com IsSuccess=false e lista de erros
6. O Sistema DEVE usar ErrorDetail (Code e Message) para representar erros individuais

### Requisito 7: Tratamento de Erros e Logging

**História de Usuário:** Como operador de sistema, quero logging abrangente, para que problemas possam ser diagnosticados rapidamente.

#### Critérios de Aceitação

1. O Sistema DEVE registrar logs de todas as operações no nível Information
2. QUANDO erro ocorrer, O Sistema DEVE registrar no nível Error com detalhes completos
3. QUANDO timeout ocorrer, O Sistema DEVE registrar no nível Warning
4. O Sistema DEVE usar ILogger do Microsoft.Extensions.Logging
5. O Sistema DEVE retornar Result<T> para TODAS as respostas (nunca exceções não tratadas)
6. O Sistema DEVE usar códigos de erro padronizados (DeviceNotFound, CommandNotFound, MissingParameters, Timeout, NetworkError)

### Requisito 8: Configuração HTTP

**História de Usuário:** Como administrador, quero configurações HTTP ajustáveis, para que timeouts e retry possam ser configurados por ambiente.

#### Critérios de Aceitação

1. O Sistema DEVE configurar timeout de clientes HTTP via appsettings.json (padrão 30s)
2. O Sistema DEVE implementar retry policy com Polly para falhas transitórias
3. O Sistema DEVE tentar até 3 vezes com backoff exponencial
4. O Sistema NÃO DEVE fazer retry para erros 4xx
5. O Sistema DEVE adicionar header "Accept: application/json" em todas as requisições
6. O Sistema DEVE suportar CancellationToken em todas as operações HTTP


### Requisito 9: Padrão de Resposta Unificado

**História de Usuário:** Como desenvolvedor frontend, quero que todas as respostas sigam um padrão consistente, para que eu possa processar respostas uniformemente.

#### Critérios de Aceitação

1. TODOS os endpoints DEVEM retornar Result<T> (Core.Common.Result<T>)
2. QUANDO operação bem-sucedida, retornar Result com IsSuccess=true e Value populado
3. QUANDO operação falhar, retornar Result com IsSuccess=false e Errors populado
4. O Sistema DEVE usar ErrorDetail (Code, Message) para erros individuais
5. O Sistema DEVE retornar HTTP 200 OK para respostas bem formadas
6. O Sistema DEVE usar IsSuccess para indicar sucesso/falha da operação
7. Códigos HTTP de erro (4xx, 5xx) DEVEM ser reservados para falhas de infraestrutura

### Requisito 10: Testes Automatizados

**História de Usuário:** Como desenvolvedor, quero testes automatizados abrangentes, para garantir qualidade e prevenir regressões.

#### Critérios de Aceitação

1. O Sistema DEVE ter testes unitários para DeviceService
2. O Sistema DEVE ter testes de integração para CIoTDApiClient e PythonAgentClient
3. Os testes DEVEM usar xUnit, Moq e FluentAssertions
4. Os testes DEVEM seguir padrão AAA (Arrange, Act, Assert) com comentários
5. Os testes DEVEM estar em Unit.Test/Core/DeviceIot/
6. CADA método público DEVE ter pelo menos 2 testes: sucesso e falha
7. Os testes DEVEM validar Result<T> (IsSuccess, Value, Errors)
8. Os testes DEVEM usar #region para agrupar testes por método
9. Os testes DEVEM verificar chamadas com Moq.Verify()
10. Nomenclatura: MethodName_Scenario_ExpectedBehavior
11. Cobertura mínima: 80% para Core e Infrastructure
12. Os testes DEVEM validar cenários de timeout e erro de rede

## Arquitetura

### Camadas

**API Layer** (Api project):
- Endpoints usando Minimal APIs
- Conversão de Result<T> para HTTP responses
- Logging de requisições

**Core Layer** (Core project):
- DeviceService: lógica de negócio
- Interfaces: ICIoTDApiClient, IPythonAgentClient
- Models: Device, Command, CommandDescription, Parameter, DeviceList
- Result<T> e ErrorDetail

**Infrastructure Layer** (Infrastruture project):
- CIoTDApiClient: integração com API CIoTD
- PythonAgentClient: integração com Python Agent
- Configuração de HttpClient com Polly

### Fluxo de Dados

```
Frontend Angular
    ↓
GET /api/device → DeviceService → CIoTDApiClient → CIoTD API Mock
    ↓
Result<DeviceList>

GET /api/device/{id} → DeviceService → CIoTDApiClient → CIoTD API Mock
    ↓
Result<Device>

POST /api/device/{id}/execute-command → DeviceService
    ↓
1. Valida dispositivo (via CIoTDApiClient)
2. Valida comando e parâmetros
3. Executa comando (via PythonAgentClient) → Python Agent → Dispositivo IoT (Telnet)
    ↓
Result<CommandExecutionResult>
```

## Restrições

1. **Tecnologia**: .NET 10 com C# 14
2. **Arquitetura**: Clean Architecture
3. **APIs**: Minimal APIs do ASP.NET Core
4. **Logging**: ILogger do Microsoft.Extensions.Logging
5. **HTTP**: IHttpClientFactory para clientes HTTP
6. **Resiliência**: Polly para retry policies
7. **Testes**: xUnit, Moq e FluentAssertions
8. **Estrutura de Testes**: Unit.Test/Core/DeviceIot/

## Dependências Externas

### API CIoTD (Mock)
- **Tipo**: API REST HTTP
- **Formato**: JSON
- **Endpoints Usados**:
  - GET /device - Listar dispositivos
  - GET /device/{id} - Obter detalhes

### Python Agent (FastAPI)
- **Tipo**: API REST HTTP
- **Formato**: JSON
- **Protocolo Subjacente**: Telnet/TCP
- **Endpoint Usado**:
  - POST /execute - Executar comando
- **Formato de Comando Telnet**: `comando \x20 parâmetros\r`

## Modelos de Dados

### Device
```csharp
public record Device
{
    public string Identifier { get; init; }
    public string Description { get; init; }
    public string Manufacturer { get; init; }
    public string Url { get; init; }
    public List<CommandDescription> Commands { get; init; }
}
```

### CommandDescription
```csharp
public record CommandDescription
{
    public string Operation { get; init; }
    public string Description { get; init; }
    public Command Command { get; init; }
    public string Result { get; init; }
    public string Format { get; init; }
}
```

### Command
```csharp
public record Command
{
    public string CommandString { get; init; }
    public List<Parameter> Parameters { get; init; }
}
```

### CommandExecutionRequest
```csharp
public record CommandExecutionRequest
{
    public string CommandName { get; init; }
    public Dictionary<string, string> Parameters { get; init; }
}
```

### CommandExecutionResult
```csharp
public record CommandExecutionResult
{
    public bool Success { get; init; }
    public string Response { get; init; }
    public string? Error { get; init; }
}
```

## Configuração (appsettings.json)

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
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

## Critérios de Aceitação do Projeto

O projeto será considerado completo quando:

1. ✅ Todos os 10 requisitos funcionais estiverem implementados
2. ✅ Todas as respostas seguirem o padrão Result<T>
3. ✅ Testes cobrirem pelo menos 80% do código Core e Infrastructure
4. ✅ Todos os testes seguirem padrão AAA com xUnit, Moq e FluentAssertions
5. ✅ API puder ser testada via Swagger
6. ✅ Código seguir princípios de Clean Architecture
7. ✅ Logging estiver implementado em todas as operações
8. ✅ Integração com CIoTD API e Python Agent estiver funcional

## Referências

- [Especificação OpenAPI da CIoTD](../../../desafio.md)
- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [ASP.NET Core Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis)
- [Polly](https://github.com/App-vNext/Polly)
- [xUnit](https://xunit.net/)
- [Moq](https://github.com/moq/moq4)
- [FluentAssertions](https://fluentassertions.com/)
- [Exemplo de Teste](../../../Unit.Test/Core/DeviceIot/ClassTestExample.md)
