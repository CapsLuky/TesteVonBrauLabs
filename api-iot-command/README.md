# API Python - Agente de Comunicação com Dispositivos IoT

Serviço proxy em FastAPI que traduz requisições HTTP REST em comandos TCP/Telnet para dispositivos IoT em sistemas de agricultura de precisão. Desenvolvido como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

## 📋 Finalidade

Este serviço atua como **Device Agent** (Agente de Dispositivo), responsável por:

- **Proxy HTTP → TCP/Telnet**: Traduzir requisições REST em comandos de baixo nível
- **Comunicação Assíncrona**: Gerenciar conexões TCP não-bloqueantes com dispositivos IoT
- **Protocolo Telnet**: Implementar protocolo de comunicação com terminador `\r` (Carriage Return)
- **Modo Mock**: Simular dispositivos para desenvolvimento e testes sem hardware físico
- **Rate Limiting**: Proteger contra abuso com limite de 100 requisições/minuto por IP
- **Logging Estruturado**: Logs JSON para observabilidade e integração com sistemas de monitoramento

**Importante**: Este serviço é a **única camada** que implementa comunicação Telnet/TCP. O backend C# apenas encaminha comandos via HTTP.

## 🏗️ Arquitetura

```
┌─────────────────────────────────────────────────────────────┐
│              Backend C# (.NET 10)                           │
│         (api-business-rules)                                │
└────────────────────────┬────────────────────────────────────┘
                         │
                         │ HTTP REST (JSON)
                         │ POST /device/execute
                         │ POST /device/validate
                         ▼
┌─────────────────────────────────────────────────────────────┐
│              FastAPI Application                            │
│  ┌───────────────────────────────────────────────────────┐  │
│  │      API Layer (main.py)                              │  │
│  │  • GET  /health                                       │  │
│  │  • POST /device/execute                               │  │
│  │  • POST /device/validate                              │  │
│  └──────────────┬────────────────────────────────────────┘  │
│                 │                                            │
│  ┌──────────────▼────────────────────────────────────────┐  │
│  │      Service Layer (device_service.py)               │  │
│  │  • DeviceService (interface)                         │  │
│  │  • MockDeviceService (simulação)                     │  │
│  │  • RealDeviceService (TCP real)                      │  │
│  └──────────────┬────────────────────────────────────────┘  │
│                 │                                            │
│  ┌──────────────▼────────────────────────────────────────┐  │
│  │   Infrastructure Layer (utils/)                      │  │
│  │  • TCPClient (asyncio.open_connection)               │  │
│  │  • Configuration (Pydantic Settings)                 │  │
│  │  • Structured Logging (JSON)                         │  │
│  └───────────────────────────────────────────────────────┘  │
└─────────────────┬───────────────────────────────────────────┘
                  │
                  │ TCP/Telnet
                  │ comando + params + \r
                  ▼
         ┌─────────────────┐
         │  Dispositivos   │
         │  IoT Físicos    │
         │  (Agricultura)  │
         └─────────────────┘
```

### Protocolo de Comunicação TCP/Telnet

**Formato de Envio**:
```
comando param1 param2 ... paramN\r
```

**Exemplo**:
```python
# Comando: read_temperature
# Parâmetro: celsius
command_string = "read_temperature celsius\r"
```

**⚠️ CRÍTICO**: O terminador `\r` (Carriage Return) é **obrigatório**. Sem ele, o dispositivo IoT não processará o comando.

**Formato de Resposta**:
```
valor_resposta\r
```

## 🚀 Execução

### Pré-requisitos

- **Python 3.11+**
- **pip** (gerenciador de pacotes Python)
- **Docker** (opcional, para execução containerizada)

### Desenvolvimento Local

```bash
# 1. Navegar para o diretório
cd api-iot-command

# 2. Criar ambiente virtual
python -m venv .venv

# Windows
.venv\Scripts\activate

# Linux/Mac
source .venv/bin/activate

# 3. Instalar dependências
pip install -r requirements.txt

# 4. Configurar ambiente (copiar .env.example para .env)
copy .env.example .env  # Windows
cp .env.example .env    # Linux/Mac

# 5. Executar a aplicação
uvicorn app.main:app --reload --host 0.0.0.0 --port 8000
```

A API estará disponível em:
- **HTTP**: `http://localhost:8000`
- **Swagger UI**: `http://localhost:8000/docs`
- **ReDoc**: `http://localhost:8000/redoc`

### Usando Docker (Recomendado)

```bash
# 1. Build da imagem
docker build -t api-iot-command .

# 2. Executar container
docker run -d \
  --name api-iot-command \
  -p 8000:8000 \
  -e USE_MOCK=true \
  api-iot-command
```

### Usando Docker Compose (Recomendado)

```bash
# Na raiz do workspace (onde está o docker-compose.yml)
docker-compose up -d api-iot-command
```

## ⚙️ Configuração

### Variáveis de Ambiente

Crie um arquivo `.env` baseado em `.env.example`:

```env
# Identificação do Serviço
SERVICE_NAME=device-agent-api
SERVICE_VERSION=1.0.0

# Modo de Operação
USE_MOCK=true              # true = simulação, false = dispositivos reais

# Configurações TCP
TCP_TIMEOUT=30             # Timeout em segundos

# Rate Limiting
RATE_LIMIT=100/minute      # Limite de requisições por IP

# Logging
LOG_LEVEL=INFO             # DEBUG, INFO, WARNING, ERROR, CRITICAL
LOG_FORMAT=json            # json ou text

# Servidor
HOST=0.0.0.0
PORT=8000
```

### Modos de Operação

#### 1. Modo Mock (Desenvolvimento)
```env
USE_MOCK=true
```
- Simula respostas de dispositivos sem conexões TCP
- Delays realistas (100-500ms)
- Perfeito para desenvolvimento e testes
- Não requer hardware físico

#### 2. Modo Produção (Dispositivos Reais)
```env
USE_MOCK=false
```
- Estabelece conexões TCP reais com dispositivos
- Envia comandos no formato: `comando param1 ... paramN\r`
- Lê respostas até encontrar terminador `\r`
- Timeout configurável (padrão: 30 segundos)

## 📚 Endpoints Principais

### 1. Health Check
```http
GET /health
```

**Resposta (200 OK)**:
```json
{
  "service": "device-agent-api",
  "version": "1.0.0",
  "status": "healthy",
  "uptime_seconds": 3600,
  "mock_mode": true
}
```

### 2. Executar Comando
```http
POST /device/execute
Content-Type: application/json

{
  "device_id": "device-001",
  "command": "READ_SENSOR",
  "parameters": ["temperature", "humidity"],
  "host": "192.168.1.100",
  "port": 23
}
```

**Resposta de Sucesso (200 OK)**:
```json
{
  "success": true,
  "data": {
    "temperature": 25.5,
    "humidity": 60.2
  },
  "execution_time_ms": 150
}
```

**Resposta de Erro (503 Service Unavailable)**:
```json
{
  "success": false,
  "error": {
    "code": "CONNECTION_FAILED",
    "message": "Failed to connect to device device-001"
  }
}
```

### 3. Validar Conexão
```http
POST /device/validate
Content-Type: application/json

{
  "device_id": "device-001",
  "host": "192.168.1.100",
  "port": 23
}
```

**Resposta (200 OK)**:
```json
{
  "device_id": "device-001",
  "connected": true,
  "response_time_ms": 45
}
```

**Documentação completa**: Acesse `/docs` (Swagger UI)

## 🧪 Testes

### Executar Todos os Testes

```bash
pytest
```

### Executar por Categoria

```bash
# Testes unitários
pytest tests/unit/ -v

# Testes de propriedade (Hypothesis)
pytest tests/property/ -m property_test -v

# Testes de integração
pytest tests/integration/ -v
```

### Executar com Cobertura

```bash
pytest --cov=app --cov-report=html
# Abrir htmlcov/index.html para ver relatório
```

### Estrutura de Testes

```
tests/
├── unit/                    # Testes unitários
│   ├── test_config.py
│   ├── test_endpoints.py
│   ├── test_tcp_client.py
│   └── test_device_service.py
├── property/                # Testes baseados em propriedades (Hypothesis)
│   ├── test_command_format_properties.py
│   └── test_response_format_properties.py
└── integration/             # Testes de integração
    └── test_end_to_end.py
```

**Cobertura**: >80% ✅

## 📁 Estrutura do Projeto

```
api-iot-command/
├── app/                          # Código da aplicação
│   ├── main.py                   # FastAPI app + endpoints
│   ├── config.py                 # Configuração (Pydantic Settings)
│   ├── models/                   # Modelos Pydantic
│   │   ├── request.py            # CommandRequest, ValidationRequest
│   │   └── response.py           # HealthResponse, CommandResponse
│   ├── services/                 # Lógica de negócio
│   │   └── device_service.py     # DeviceService, MockDeviceService
│   └── utils/                    # Utilitários
│       ├── logger.py             # Logging estruturado JSON
│       └── tcp_client.py         # Cliente TCP assíncrono
├── tests/                        # Testes
│   ├── unit/
│   ├── property/
│   └── integration/
├── docs/                         # Documentação
├── .env.example                  # Exemplo de configuração
├── requirements.txt              # Dependências Python
├── Dockerfile                    # Imagem Docker
├── docker-compose.yml            # Orquestração Docker
└── README.md                     # Este arquivo
```

## 🔧 Tecnologias

- **FastAPI** - Framework web moderno e rápido
- **Pydantic** - Validação de dados e configuração
- **asyncio** - Comunicação TCP assíncrona
- **SlowAPI** - Rate limiting
- **Hypothesis** - Testes baseados em propriedades
- **pytest** - Framework de testes
- **uvicorn** - Servidor ASGI

## 📊 Logging

### Formato JSON (Produção)
```json
{
  "timestamp": "2024-01-15T10:30:45.123Z",
  "level": "INFO",
  "message": "Command executed successfully",
  "module": "device_service",
  "device_id": "device-001",
  "execution_time_ms": 150
}
```

### Formato Texto (Desenvolvimento)
```
2024-01-15 10:30:45 - INFO - device_service - Command executed successfully - device_id=device-001
```

Configure via `LOG_FORMAT` no `.env`:
```env
LOG_FORMAT=json   # Produção
LOG_FORMAT=text   # Desenvolvimento
```

## 🐛 Troubleshooting

### Erro: "Could not import module 'main'"

**Solução**: Use o caminho correto do módulo:
```bash
# ❌ Errado
uvicorn main:app --reload

# ✅ Correto
uvicorn app.main:app --reload
```

### Erro: "Connection refused"

**Solução**: Verifique se o dispositivo está acessível:
```bash
# Testar conectividade
telnet 192.168.1.100 23

# Ou usar netcat
nc -zv 192.168.1.100 23
```

### Erro: "Rate limit exceeded"

**Solução**: Aguarde 60 segundos ou aumente o limite em `.env`:
```env
RATE_LIMIT=200/minute
```

## 📖 Documentação Adicional

- **[Documentação Completa](docs/INDEX.md)** - Índice de toda documentação
- **[Erros Comuns](docs/COMMON_ERRORS_AND_SOLUTIONS.md)** - Soluções para problemas frequentes
- **[Relatório de IA](docs/AI_ORCHESTRATION_REPORT.md)** - Padrões de desenvolvimento com IA

## 📄 Licença

Desenvolvido como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

---

**Desenvolvido com ❤️ para sistemas de agricultura de precisão**
