# Python Device Agent API - Especificação Técnica

## 1. Visão Geral

O **Python Device Agent** é um serviço intermediário (proxy) desenvolvido em **FastAPI** que atua como ponte entre o backend C# (.NET 10) e os dispositivos IoT físicos. Sua responsabilidade principal é traduzir requisições HTTP REST em comandos do protocolo Telnet/TCP e retornar as respostas dos dispositivos em formato JSON.

⚠️ **IMPORTANTE - AMBIENTE DE DESENVOLVIMENTO:**  
Para fins de desenvolvimento e demonstração, a comunicação com dispositivos IoT será **simulada (mock)**. O serviço deve implementar a lógica de protocolo Telnet/TCP conforme especificado, mas os dados retornados serão gerados de forma simulada, sem necessidade de dispositivos físicos conectados.

### 1.1. Arquitetura do Fluxo

```
Frontend (Angular) → Backend C# → Python Agent → Dispositivo IoT (TCP/Telnet)
                                        ↓
                                   Resposta JSON
```

### 1.2. Tecnologias Obrigatórias

- **Framework:** FastAPI
- **Comunicação Assíncrona:** asyncio (asyncio.open_connection)
- **Protocolo:** TCP/Telnet
- **Formato de Resposta:** JSON

---

## 2. Protocolo de Comunicação TCP/Telnet

### 2.1. Regras do Protocolo

O Device Agent deve implementar a lógica de socket TCP seguindo estas especificações:

#### Envio de Comando
- **Formato:** `{comando} {param1} {param2} ... {paramN}\r`
- **Terminador Obrigatório:** Carriage Return (`\r`)
- **Exemplo:** `GET_TEMP 25.5 30.0\r`

⚠️ **CRÍTICO:** Sem o terminador `\r`, o dispositivo IoT não processará o comando.

#### Recebimento de Resposta
- **Formato:** String finalizada por `\r`
- **Schema:** Definido em `Device.commands[n].format` (OpenAPI Schema)
- **Timeout:** Configurável (sugestão: 30 segundos)

### 2.2. Exemplo de Comunicação

```python
# Conexão TCP (em ambiente de produção)
reader, writer = await asyncio.open_connection(host, port)

# Envio do comando
command_string = f"{command} {param1} {param2}\r"
writer.write(command_string.encode())
await writer.drain()

# Recebimento da resposta
response = await reader.readuntil(b'\r')
result = response.decode().strip()
```

### 2.3. Implementação Mock (Desenvolvimento)

Para fins de desenvolvimento, a comunicação TCP pode ser simulada:

```python
async def execute_command_mock(device_url: str, command: str, parameters: List[Parameter]) -> dict:
    """
    Simula a execução de comando em dispositivo IoT.
    Retorna dados mock baseados no comando solicitado.
    """
    # Simular delay de rede
    await asyncio.sleep(0.1)
    
    # Gerar resposta mock baseada no comando
    if command == "GET_TEMPERATURE":
        return {
            "temperature": 25.5,
            "unit": "celsius",
            "sensor_id": parameters[0].value if parameters else "TEMP_01",
            "timestamp": datetime.now().isoformat()
        }
    elif command == "GET_HUMIDITY":
        return {
            "humidity": 65.0,
            "unit": "percent",
            "sensor_id": parameters[0].value if parameters else "HUM_01",
            "timestamp": datetime.now().isoformat()
        }
    else:
        return {
            "status": "success",
            "command": command,
            "result": "Command executed successfully (mock)",
            "timestamp": datetime.now().isoformat()
        }
```

---

## 3. Endpoints da API Python

### 3.1. Health Check

**Endpoint:** `GET /health`

**Descrição:** Verifica se o serviço está ativo e operacional.

**Response:**
```json
{
  "status": "healthy",
  "service": "Python Device Agent",
  "version": "1.0.0",
  "timestamp": "2026-01-17T10:30:00Z"
}
```

**Status Codes:**
- `200 OK` - Serviço operacional

---

### 3.2. Executar Comando no Dispositivo

**Endpoint:** `POST /device/execute`

**Descrição:** Executa um comando específico em um dispositivo IoT via TCP/Telnet.

**Request Body:**
```json
{
  "deviceUrl": "telnet://192.168.1.100:23",
  "command": "GET_TEMPERATURE",
  "parameters": [
    {
      "name": "sensor_id",
      "value": "TEMP_01"
    },
    {
      "name": "unit",
      "value": "celsius"
    }
  ],
  "timeout": 30
}
```

**Request Schema:**
```json
{
  "deviceUrl": "string (required) - URL completa do dispositivo (formato: telnet://host:port)",
  "command": "string (required) - Comando a ser executado",
  "parameters": "array (optional) - Lista de parâmetros do comando",
  "timeout": "integer (optional) - Timeout em segundos (default: 30)"
}
```

**Response (Sucesso - Mock):**
```json
{
  "success": true,
  "deviceUrl": "telnet://192.168.1.100:23",
  "command": "GET_TEMPERATURE",
  "executedAt": "2026-01-17T10:30:00Z",
  "executionTimeMs": 245,
  "result": {
    "temperature": 25.5,
    "unit": "celsius",
    "sensor_id": "TEMP_01",
    "timestamp": "2026-01-17T10:30:00Z"
  },
  "_mock": true
}
```

**Nota:** O campo `_mock: true` indica que a resposta foi gerada por simulação, não por dispositivo real.

**Response (Erro):**
```json
{
  "success": false,
  "deviceUrl": "telnet://192.168.1.100:23",
  "command": "GET_TEMPERATURE",
  "executedAt": "2026-01-17T10:30:00Z",
  "error": {
    "code": "CONNECTION_TIMEOUT",
    "message": "Failed to connect to device within 30 seconds",
    "details": "Connection refused by host"
  }
}
```

**Status Codes:**
- `200 OK` - Comando executado com sucesso
- `400 Bad Request` - Parâmetros inválidos
- `408 Request Timeout` - Timeout na comunicação com o dispositivo
- `500 Internal Server Error` - Erro interno do servidor
- `503 Service Unavailable` - Dispositivo inacessível

---

### 3.3. Validar Conexão com Dispositivo

**Endpoint:** `POST /device/validate`

**Descrição:** Valida se é possível estabelecer conexão TCP com o dispositivo.

**Request Body:**
```json
{
  "deviceUrl": "telnet://192.168.1.100:23",
  "timeout": 10
}
```

**Response (Sucesso):**
```json
{
  "success": true,
  "deviceUrl": "telnet://192.168.1.100:23",
  "reachable": true,
  "responseTimeMs": 125,
  "message": "Device is reachable and accepting connections"
}
```

**Response (Falha):**
```json
{
  "success": false,
  "deviceUrl": "telnet://192.168.1.100:23",
  "reachable": false,
  "error": "Connection refused"
}
```

**Status Codes:**
- `200 OK` - Validação concluída (verificar campo `reachable`)
- `400 Bad Request` - URL inválida

---

## 4. Modelos de Dados (Pydantic)

### 4.1. CommandExecutionRequest

```python
from pydantic import BaseModel, Field, validator
from typing import List, Optional

class Parameter(BaseModel):
    name: str = Field(..., description="Nome do parâmetro")
    value: str = Field(..., description="Valor do parâmetro")

class CommandExecutionRequest(BaseModel):
    deviceUrl: str = Field(..., description="URL do dispositivo (telnet://host:port)")
    command: str = Field(..., description="Comando a ser executado")
    parameters: Optional[List[Parameter]] = Field(default=[], description="Lista de parâmetros")
    timeout: Optional[int] = Field(default=30, ge=1, le=300, description="Timeout em segundos")
    
    @validator('deviceUrl')
    def validate_url(cls, v):
        if not v.startswith('telnet://'):
            raise ValueError('URL deve começar com telnet://')
        return v
```

### 4.2. CommandExecutionResult

```python
from datetime import datetime
from typing import Any, Optional

class ErrorDetail(BaseModel):
    code: str
    message: str
    details: Optional[str] = None

class CommandExecutionResult(BaseModel):
    success: bool
    deviceUrl: str
    command: str
    executedAt: datetime
    executionTimeMs: Optional[int] = None
    result: Optional[Any] = None
    error: Optional[ErrorDetail] = None
```

---

## 5. Tratamento de Erros

### 5.1. Códigos de Erro Padronizados

| Código | Descrição | HTTP Status |
|--------|-----------|-------------|
| `INVALID_URL` | URL do dispositivo inválida | 400 |
| `INVALID_COMMAND` | Comando não reconhecido | 400 |
| `MISSING_PARAMETERS` | Parâmetros obrigatórios ausentes | 400 |
| `CONNECTION_FAILED` | Falha ao conectar no dispositivo | 503 |
| `CONNECTION_TIMEOUT` | Timeout na conexão | 408 |
| `COMMAND_TIMEOUT` | Timeout na execução do comando | 408 |
| `DEVICE_ERROR` | Erro retornado pelo dispositivo | 500 |
| `PARSE_ERROR` | Erro ao parsear resposta do dispositivo | 500 |
| `UNKNOWN_ERROR` | Erro desconhecido | 500 |

### 5.2. Exemplo de Implementação

```python
class DeviceError(Exception):
    def __init__(self, code: str, message: str, details: str = None):
        self.code = code
        self.message = message
        self.details = details
        super().__init__(self.message)
```

---

## 6. Requisitos Não-Funcionais

### 6.1. Performance
- **Timeout padrão:** 30 segundos
- **Conexões simultâneas:** Suporte a múltiplas requisições assíncronas
- **Pool de conexões:** Não manter conexões persistentes (abrir/fechar por requisição)

### 6.2. Segurança
- **Validação de entrada:** Todos os parâmetros devem ser validados
- **Rate limiting:** Implementar limite de requisições por IP (sugestão: 100 req/min)
- **Logging:** Registrar todas as tentativas de conexão e comandos executados

### 6.3. Observabilidade
- **Logs estruturados:** JSON format com timestamp, level, message
- **Métricas:** Tempo de execução, taxa de sucesso/falha, dispositivos acessados
- **Health checks:** Endpoint `/health` para monitoramento

---

## 7. Configuração e Deployment

### 7.1. Variáveis de Ambiente

```env
# Servidor
HOST=0.0.0.0
PORT=8000
WORKERS=4

# Modo de Operação
USE_MOCK=true  # true = simular dispositivos | false = conectar em dispositivos reais

# Timeouts
DEFAULT_TIMEOUT=30
MAX_TIMEOUT=300

# Logging
LOG_LEVEL=INFO
LOG_FORMAT=json

# Rate Limiting
RATE_LIMIT_ENABLED=true
RATE_LIMIT_REQUESTS=100
RATE_LIMIT_WINDOW=60
```

### 7.2. Docker

```dockerfile
FROM python:3.11-slim

WORKDIR /app

COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY . .

EXPOSE 8000

CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
```

### 7.3. Docker Compose Integration

```yaml
services:
  python-agent:
    build: ./python-agent
    ports:
      - "8000:8000"
    environment:
      - HOST=0.0.0.0
      - PORT=8000
      - LOG_LEVEL=INFO
    networks:
      - iot-network
```

---

## 8. Integração com Backend C#

### 8.1. Interface C# (IPythonAgentClient)

```csharp
public interface IPythonAgentClient
{
    Task<CommandExecutionResult> ExecuteCommandAsync(
        CommandExecutionRequest request, 
        CancellationToken cancellationToken = default
    );
    
    Task<DeviceValidationResult> ValidateDeviceAsync(
        string deviceUrl, 
        CancellationToken cancellationToken = default
    );
}
```

### 8.2. Exemplo de Chamada do C#

```csharp
var request = new CommandExecutionRequest
{
    DeviceUrl = "telnet://192.168.1.100:23",
    Command = "GET_TEMPERATURE",
    Parameters = new List<Parameter>
    {
        new Parameter { Name = "sensor_id", Value = "TEMP_01" }
    },
    Timeout = 30
};

var result = await _pythonAgentClient.ExecuteCommandAsync(request);

if (result.Success)
{
    // Processar resultado
    var temperature = result.Result["temperature"];
}
else
{
    // Tratar erro
    _logger.LogError($"Device error: {result.Error.Code} - {result.Error.Message}");
}
```

---

## 9. Testes Recomendados

### 9.1. Testes Unitários
- Validação de parâmetros
- Formatação de comandos
- Parsing de respostas
- Tratamento de erros

### 9.2. Testes de Integração
- Execução de comandos com dados mock
- Timeout handling
- Múltiplas requisições simultâneas
- Validação de formato de resposta
- Testes com diferentes tipos de comando (temperatura, umidade, etc.)

### 9.3. Testes de Carga
- 100 requisições simultâneas
- Stress test com timeouts variados
- Memory leak detection

---

## 10. Exemplo Completo de Implementação

### 10.1. Estrutura do Projeto

```
python-agent/
├── app/
│   ├── __init__.py
│   ├── main.py
│   ├── models/
│   │   ├── __init__.py
│   │   ├── request.py
│   │   └── response.py
│   ├── services/
│   │   ├── __init__.py
│   │   └── device_service.py
│   ├── utils/
│   │   ├── __init__.py
│   │   └── tcp_client.py
│   └── config.py
├── tests/
│   ├── __init__.py
│   ├── test_device_service.py
│   └── test_tcp_client.py
├── requirements.txt
├── Dockerfile
└── README.md
```

### 10.2. Exemplo de Endpoint (com Mock)

```python
from fastapi import FastAPI, HTTPException
from app.models.request import CommandExecutionRequest
from app.models.response import CommandExecutionResult
from app.services.device_service import DeviceService
import logging
import os

app = FastAPI(title="Python Device Agent", version="1.0.0")
device_service = DeviceService()
logger = logging.getLogger(__name__)

# Configuração de ambiente (mock ou real)
USE_MOCK = os.getenv("USE_MOCK", "true").lower() == "true"

@app.post("/device/execute", response_model=CommandExecutionResult)
async def execute_command(request: CommandExecutionRequest):
    try:
        logger.info(f"Executing command {request.command} on {request.deviceUrl} (mock={USE_MOCK})")
        
        if USE_MOCK:
            result = await device_service.execute_command_mock(request)
        else:
            result = await device_service.execute_command(request)
        
        return result
    except Exception as e:
        logger.error(f"Error executing command: {str(e)}")
        raise HTTPException(status_code=500, detail=str(e))
```

---

## 11. Checklist de Implementação

- [ ] Configurar projeto FastAPI com estrutura modular
- [ ] Implementar modelos Pydantic (Request/Response)
- [ ] **Criar serviço de comunicação TCP mock (simulação de dispositivos)**
- [ ] Criar serviço de comunicação TCP assíncrono (produção - opcional)
- [ ] Implementar endpoint `/device/execute` com suporte a mock
- [ ] Implementar endpoint `/device/validate` com suporte a mock
- [ ] Implementar endpoint `/health`
- [ ] Adicionar variável de ambiente `USE_MOCK` para alternar entre mock e real
- [ ] Adicionar tratamento de erros padronizado
- [ ] Configurar logging estruturado
- [ ] Implementar rate limiting
- [ ] Criar testes unitários (com mock)
- [ ] Criar testes de integração (com mock)
- [ ] Configurar Docker e Docker Compose
- [ ] Documentar API com OpenAPI/Swagger
- [ ] Adicionar variáveis de ambiente
- [ ] Implementar métricas e observabilidade

---

## 12. Referências

- **FastAPI Documentation:** https://fastapi.tiangolo.com/
- **asyncio Documentation:** https://docs.python.org/3/library/asyncio.html
- **Pydantic Documentation:** https://docs.pydantic.dev/
- **Telnet Protocol RFC:** https://www.rfc-editor.org/rfc/rfc854

---

**Documento criado para:** Desafio Desenvolvedor Full Stack Sênior - Centro de Pesquisas Avançadas Wernher von Braun  
**Versão:** 1.0.0  
**Data:** 17/01/2026
