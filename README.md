# Plataforma de Gerenciamento IoT

Sistema completo de gerenciamento de dispositivos IoT para agricultura de precisão, desenvolvido com mentalidade **AI-First** para o desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

## 📁 Estrutura do Projeto

### Aplicações

- **`api-business-rules/`** - Backend de Negócios (.NET 10 / C#)
  - Clean Architecture com 3 camadas (Api, Core, Infrastructure)
  - Autenticação Basic Auth
  - Orquestração de comandos e validações
  - Integração com CIoTD API e Python Agent
  - Ver [README.md](api-business-rules/README.md) para detalhes

- **`api-iot-command/`** - Agente de Comunicação (Python / FastAPI)
  - Proxy HTTP → TCP/Telnet para dispositivos IoT
  - Protocolo de baixo nível com terminador `\r`
  - Modo Mock para desenvolvimento
  - Comunicação assíncrona (asyncio)
  - Ver [README.md](api-iot-command/README.md) para detalhes

- **`web-iot-management/`** - Interface Web (Angular 20)
  - Frontend moderno com Signals e RxJS
  - Design responsivo com Tailwind CSS
  - Execução dinâmica de comandos
  - Notificações em tempo real
  - Ver [README.md](web-iot-management/README.md) para detalhes

### Planejamento e Documentação

- **`Planejamento-prompt-guia/`** - **Instruções para IA** 🤖
  - Contém todas as instruções utilizadas para construção das aplicações
  - Organizado em passos sequenciais de execução
  - Estrutura: Requirements → Design → Tasks
  - **Passo 1**: API .NET (Backend de Negócios)
  - **Passo 2**: API Python (Agente de Comunicação)
  - **Passo 3**: Web Angular (Interface de Usuário)
  - **Passo 4**: Testes e Integração (Verificação, JWT, Docker)

- **`planejamento/`** - Documentação de Planejamento
  - Arquitetura do sistema
  - Especificações de endpoints
  - Modelos de dados
  - Desafio técnico original

- **`.kiro/specs/`** - Especificações Técnicas
  - `docker-orchestration/` - Orquestração com Docker Compose
  - `integration-verification/` - Verificação de integração
  - `jwt-authentication/` - Autenticação JWT

## 🚀 Execução com Docker

### Pré-requisitos

- **Docker** 20.10+ ([Instalar](https://www.docker.com/get-started))
- **Docker Compose** 2.0+ (incluído no Docker Desktop)

### Início Rápido

```bash
# 1. Clonar o repositório
git clone <repository-url>
cd <repository-name>

# 2. Configurar ambiente (Python API)
cp api-iot-command/.env.example api-iot-command/.env

# 3. Iniciar todos os serviços
docker-compose up -d

# 4. Verificar status
docker-compose ps

# 5. Acessar a aplicação
# Abrir navegador em http://localhost:4200
```

### URLs dos Serviços

| Serviço | URL | Descrição |
|---------|-----|-----------|
| **Angular App** | http://localhost:4200 | Interface web |
| **.NET API** | http://localhost:5045 | API de negócios |
| **Python API** | http://localhost:8000 | Agente de dispositivos |
| **Python Docs** | http://localhost:8000/docs | Documentação Swagger |

### Comandos Úteis

```bash
# Ver logs de todos os serviços
docker-compose logs -f

# Ver logs de um serviço específico
docker-compose logs -f angular-app

# Parar todos os serviços
docker-compose down

# Reconstruir após mudanças no código
docker-compose up -d --build

# Reiniciar um serviço específico
docker-compose restart dotnet-api

# Limpar tudo (containers, volumes, imagens)
docker-compose down -v
docker system prune -a
```

## 🤖 Desenvolvimento AI-First

Este projeto foi desenvolvido utilizando **mentalidade AI-First**, onde a IA foi orquestrada para construir as aplicações de forma estruturada e incremental.

### Metodologia

A pasta **`Planejamento-prompt-guia/`** contém todas as instruções utilizadas para que a IA construísse as aplicações. As instruções seguem uma estrutura de 3 etapas para cada componente:

1. **`1-requirements.md`** - Requisitos e histórias de usuário
2. **`2-design.md`** - Arquitetura e decisões técnicas
3. **`3-tasks.md`** - Lista de tarefas de implementação

### Ordem de Execução

#### Passo 1: API .NET (Backend de Negócios)
```
Planejamento-prompt-guia/Passo 1 - API-Donet/
├── 1-requirements.md  → Definir requisitos funcionais
├── 2-design.md        → Projetar arquitetura Clean Architecture
└── 3-tasks.md         → Implementar camadas (Api, Core, Infrastructure)
```

#### Passo 2: API Python (Agente de Comunicação)
```
Planejamento-prompt-guia/Passo 2 - API-Python/
├── 1-requirements.md  → Definir protocolo TCP/Telnet
├── 2-design.md        → Projetar proxy assíncrono
└── 3-tasks.md         → Implementar FastAPI + asyncio
```

#### Passo 3: Web Angular (Interface de Usuário)
```
Planejamento-prompt-guia/Passo 3 - Web/
├── 1-requirements.md  → Definir funcionalidades do frontend
├── 2-design.md        → Projetar componentes e serviços
└── 3-tasks.md         → Implementar Angular 20 + Signals
```

#### Passo 4: Testes e Integração
```
Planejamento-prompt-guia/Passo 4 - Teste e integração entre as aplicações/
├── Passo 1 - Verificação de integração/
├── Passo 2 - Autenticação JWT/
└── Passo 3 - Orquestração com docker/
```

### Como Usar as Instruções

Para replicar o desenvolvimento ou estender o projeto:

1. **Leia os arquivos na ordem**: `requirements.md` → `design.md` → `tasks.md`
2. **Forneça o conteúdo para a IA**: Copie o conteúdo dos arquivos como contexto
3. **Execute as tarefas sequencialmente**: Siga a ordem das tasks em `3-tasks.md`
4. **Valide cada etapa**: Teste antes de prosseguir para o próximo passo

### Padrões Aplicados

- **Spec-Driven Development**: Requirements → Design → Tasks
- **Incremental Implementation**: Uma tarefa por vez, validação contínua
- **Context-Driven**: Fornecer contexto completo para a IA
- **Validation-First**: Testar após cada implementação

## 🏗️ Arquitetura

```
┌─────────────────────────────────────────────────────────────┐
│                    Docker Network (iot-network)              │
│                                                              │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐ │
│  │  Angular App │───▶│  .NET API    │───▶│  Python API  │ │
│  │  (nginx)     │    │  (port 8080) │    │  (port 8000) │ │
│  │  Port: 4200  │    │  Host: 5045  │    │  Host: 8000  │ │
│  └──────────────┘    └──────────────┘    └──────────────┘ │
│       │                     │                     │         │
│       │                     │                     ▼         │
│       │                     │              ┌──────────────┐ │
│       │                     │              │ Dispositivos │ │
│       │                     │              │ IoT (TCP)    │ │
│       │                     │              └──────────────┘ │
│       │                     ▼                               │
│       │              ┌──────────────┐                       │
│       │              │  CIoTD API   │                       │
│       │              │  (Mock)      │                       │
│       │              └──────────────┘                       │
└──────────────────────────────────────────────────────────────┘
```

### Fluxo de Comunicação

1. **Usuário** acessa Angular App (http://localhost:4200)
2. **Angular** autentica via .NET API (Basic Auth)
3. **Angular** lista dispositivos via .NET API
4. **Usuário** seleciona dispositivo e comando
5. **.NET API** valida comando e parâmetros
6. **.NET API** encaminha para Python API via HTTP
7. **Python API** traduz para protocolo TCP/Telnet (`comando params\r`)
8. **Dispositivo IoT** processa e responde
9. **Resposta** retorna pela cadeia até o usuário

## 🧪 Testes

Cada aplicação possui sua própria suíte de testes:

```bash
# .NET API (124 testes)
cd api-business-rules
dotnet test

# Python API (cobertura >80%)
cd api-iot-command
pytest --cov=app

# Angular App (186 testes, 98.4% passando)
cd web-iot-management
npm test
```

## 📖 Documentação Adicional

- **API .NET**: [api-business-rules/README.md](api-business-rules/README.md)
- **API Python**: [api-iot-command/README.md](api-iot-command/README.md)
- **Angular App**: [web-iot-management/README.md](web-iot-management/README.md)
- **Endpoints**: [api-business-rules/Docs/ENDPOINTS.md](api-business-rules/Docs/ENDPOINTS.md)
- **Autenticação**: [api-business-rules/Docs/AUTHENTICATION.md](api-business-rules/Docs/AUTHENTICATION.md)

## 🔧 Tecnologias

- **Backend**: .NET 10 (C#), Clean Architecture, Polly, FluentValidation
- **Agent**: Python 3.11+, FastAPI, asyncio, Pydantic
- **Frontend**: Angular 20, TypeScript, Signals, RxJS, Tailwind CSS
- **Testes**: xUnit, Moq, pytest, Hypothesis, Jasmine, Karma
- **DevOps**: Docker, Docker Compose, nginx

## 📄 Licença

Desenvolvido como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

---

**Desenvolvido com ❤️ e pouco tempo livre**
