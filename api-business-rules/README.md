# API de Regras de Negócio - Backend IoT

Backend de negócios em .NET 10 (C#) para gerenciamento de dispositivos IoT em sistemas de agricultura de precisão. Desenvolvido como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

## 📋 Finalidade

Esta API atua como **camada de negócios** no ecossistema IoT, responsável por:

- **Autenticação e Autorização**: Controle de acesso via Basic Auth
- **Gerenciamento de Dispositivos**: Listagem, detalhes, criação, atualização e exclusão
- **Orquestração de Comandos**: Validação de comandos e parâmetros antes de encaminhar ao agente Python
- **Integração com CIoTD**: Comunicação com plataforma Community IoT Device para metadados
- **Integração com Python Agent**: Encaminhamento de comandos para execução via protocolo Telnet/TCP

**Importante**: Esta API **NÃO implementa** lógica de comunicação Telnet/TCP. Essa responsabilidade é do Python Agent (FastAPI).

## 🏗️ Arquitetura

O projeto segue **Clean Architecture** com separação clara de responsabilidades:

```
┌─────────────────────────────────────────────────────────────┐
│                      API Layer (Api/)                       │
│  • Minimal APIs (endpoints HTTP)                            │
│  • Autenticação Basic Auth                                  │
│  • Tratamento global de erros                               │
│  • Swagger/OpenAPI documentation                            │
└────────────────────────┬────────────────────────────────────┘
                         │
┌────────────────────────▼────────────────────────────────────┐
│                   Core Layer (Core/)                        │
│  • Lógica de negócio (DeviceService)                        │
│  • Modelos de domínio (Device, Command, etc.)               │
│  • Interfaces (ICIoTDApiClient, IPythonAgentClient)         │
│  • Validações de comandos e parâmetros                      │
│  • Padrão Result<T> para tratamento de erros                │
└────────────────────────┬────────────────────────────────────┘
                         │
┌────────────────────────▼────────────────────────────────────┐
│              Infrastructure Layer (Infrastruture/)          │
│  • CIoTDApiClient (integração HTTP com CIoTD)               │
│  • PythonAgentClient (integração HTTP com Python Agent)     │
│  • Polly (retry policies, circuit breaker)                  │
│  • Dependency Injection                                     │
└─────────────────────────────────────────────────────────────┘
```

### Fluxo de Execução de Comando

```
Frontend (Angular)
    │
    │ POST /api/device/{id}/execute-command
    ▼
API Layer (DeviceIotEndpoints.cs)
    │
    │ Autenticação Basic Auth
    ▼
Core Layer (DeviceService.cs)
    │
    ├─► 1. Buscar dispositivo (CIoTDApiClient)
    ├─► 2. Validar comando existe no schema
    ├─► 3. Validar parâmetros obrigatórios
    │
    ▼
Infrastructure (PythonAgentClient.cs)
    │
    │ POST http://python-agent:8000/device/execute
    ▼
Python Agent (FastAPI)
    │
    │ Protocolo Telnet/TCP: comando + params + \r
    ▼
Dispositivo IoT Físico
```

## 🚀 Execução

### Pré-requisitos

- **.NET 10 SDK** ou superior
- **Docker** (opcional, para execução containerizada)
- **Python Agent** rodando em `http://localhost:8000` (ou configurado em appsettings.json)

### Desenvolvimento Local

```bash
# 1. Navegar para o diretório da API
cd api-business-rules/Api

# 2. Restaurar dependências
dotnet restore

# 3. Executar a aplicação
dotnet run
```

A API estará disponível em:
- **HTTP**: `http://localhost:5045`
- **HTTPS**: `https://localhost:5046`
- **Swagger UI**: `http://localhost:5045/swagger`
- **Scalar API Docs**: `http://localhost:5045/scalar/v1`

### Usando Docker

```bash
# 1. Build da imagem
docker build -t api-business-rules -f Api/Dockerfile .

# 2. Executar container
docker run -d \
  --name api-business-rules \
  -p 5045:8080 \
  -e Authentication__Username=admin \
  -e Authentication__Password=admin123 \
  api-business-rules
```

### Usando Docker Compose (Recomendado)

```bash
# Na raiz do workspace (onde está o docker-compose.yml)
docker-compose up -d api-business-rules
```

## ⚙️ Configuração

### Variáveis de Ambiente

Edite `Api/appsettings.json` ou configure via variáveis de ambiente:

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

### Autenticação

A API usa **Basic Authentication**. Credenciais padrão:

- **Username**: `admin`
- **Password**: `admin123`

**Exemplo de header**:
```
Authorization: Basic YWRtaW46YWRtaW4xMjM=
```

Para gerar o token Base64:
```bash
echo -n "admin:admin123" | base64
```

## 📚 Endpoints Principais

### 1. Listar Dispositivos
```http
GET /api/device
Authorization: Basic YWRtaW46YWRtaW4xMjM=
```

### 2. Obter Detalhes do Dispositivo
```http
GET /api/device/{id}
Authorization: Basic YWRtaW46YWRtaW4xMjM=
```

### 3. Executar Comando no Dispositivo
```http
POST /api/device/{id}/execute-command
Authorization: Basic YWRtaW46YWRtaW4xMjM=
Content-Type: application/json

{
  "command": "read_temperature",
  "parameters": {
    "unit": "celsius"
  }
}
```

**Documentação completa**: Acesse `/swagger` ou veja `Docs/ENDPOINTS.md`

## 🧪 Testes

### Executar Todos os Testes

```bash
# Na raiz do projeto
dotnet test
```

### Executar com Cobertura

```bash
dotnet test --collect:"XPlat Code Coverage"
```

### Executar Testes Específicos

```bash
# Testes do DeviceService
dotnet test --filter "FullyQualifiedName~DeviceServiceTest"

# Testes de integração
dotnet test --filter "FullyQualifiedName~Integration"
```

**Total**: 124 testes ✅

## 📁 Estrutura do Projeto

```
api-business-rules/
├── Api/                          # Camada de apresentação
│   ├── Endpoints/                # Minimal APIs
│   │   ├── AuthEndpoints.cs
│   │   ├── DeviceIotEndpoints.cs
│   │   └── HealthEndpoints.cs
│   ├── Extensions/               # Extension methods
│   ├── Services/                 # Serviços da API
│   ├── Program.cs                # Entry point
│   └── appsettings.json          # Configuração
├── Core/                         # Camada de negócio
│   ├── Common/                   # Tipos compartilhados
│   │   ├── ErrorCodes.cs
│   │   ├── ErrorDetail.cs
│   │   └── ResultStruct.cs
│   ├── DeviceIot/
│   │   ├── Abstractions/         # Interfaces
│   │   ├── Models/               # Modelos de domínio
│   │   ├── Services/             # Lógica de negócio
│   │   └── Validators/           # Validações
│   └── DependencyInjection.cs
├── Infrastruture/                # Camada de infraestrutura
│   ├── DeviceIot/
│   │   ├── Integrations/         # Clientes HTTP
│   │   │   ├── CIoTDApiClient.cs
│   │   │   └── PythonAgentClient.cs
│   │   └── Repository/           # Repositórios (opcional)
│   └── DependencyInjection.cs
├── Unit.Test/                    # Testes unitários
│   ├── Core/
│   └── Infrastructure/
├── Integration.Test/             # Testes de integração
└── Docs/                         # Documentação
    ├── AUTHENTICATION.md
    ├── ENDPOINTS.md
    └── PYTHON_AGENT_API.md
```

## 🔧 Tecnologias

- **.NET 10** (C# 14)
- **ASP.NET Core Minimal APIs**
- **xUnit** + **Moq** + **FluentAssertions** (testes)
- **Polly** (resiliência HTTP - retry, circuit breaker)
- **FluentValidation** (validação de entrada)
- **Swagger/OpenAPI** (documentação interativa)

## 📖 Documentação Adicional

- **[Autenticação](Docs/AUTHENTICATION.md)** - Detalhes de autenticação Basic Auth
- **[Endpoints](Docs/ENDPOINTS.md)** - Documentação completa da API para integração Angular
- **[Python Agent API](Docs/PYTHON_AGENT_API.md)** - Especificação da API Python (FastAPI)

## 🐛 Troubleshooting

### Erro: "Failed to connect to Python Agent"

**Solução**: Verifique se o Python Agent está rodando:
```bash
curl http://localhost:8000/health
```

Configure a URL correta em `appsettings.json`:
```json
"PythonAgent": {
  "BaseUrl": "http://localhost:8000"
}
```

### Erro: "Unauthorized" (401)

**Solução**: Verifique o header de autenticação:
```bash
# Gerar token Base64
echo -n "admin:admin123" | base64

# Usar no header
curl -H "Authorization: Basic YWRtaW46YWRtaW4xMjM=" http://localhost:5045/api/device
```

### Erro: "Device not found" (404)

**Solução**: Verifique se o CIoTD API está configurado corretamente e retornando dispositivos.

## 📄 Licença

Desenvolvido como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

---

**Desenvolvido com ❤️ para sistemas de agricultura de precisão**
