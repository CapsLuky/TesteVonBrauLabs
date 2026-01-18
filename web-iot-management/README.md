# Frontend Web - Gerenciamento de Dispositivos IoT

Aplicação web moderna em Angular 20 para gerenciamento de dispositivos IoT através da plataforma CIoTD (Community IoT Device). Desenvolvida como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

## 📋 Finalidade

Esta aplicação frontend atua como **interface de usuário** no ecossistema IoT, responsável por:

- **Autenticação de Usuários**: Login seguro com Basic Auth
- **Listagem de Dispositivos**: Visualização de todos os dispositivos IoT cadastrados
- **Detalhes de Dispositivos**: Informações completas sobre fabricante, descrição e comandos disponíveis
- **Execução de Comandos**: Interface dinâmica para executar comandos com parâmetros personalizados
- **Notificações em Tempo Real**: Feedback visual de sucesso/erro com toast notifications
- **Design Responsivo**: Interface adaptável para desktop, tablet e mobile

**Importante**: Esta aplicação consome a API de Regras de Negócio (.NET 10) que orquestra a comunicação com dispositivos IoT.

## 🏗️ Arquitetura

```
┌─────────────────────────────────────────────────────────────┐
│                    Angular 20 Application                   │
│                                                             │
│  ┌───────────────────────────────────────────────────────┐  │
│  │      Presentation Layer (Components)                  │  │
│  │  • LoginComponent (autenticação)                      │  │
│  │  • DeviceListComponent (listagem)                     │  │
│  │  • DeviceDetailComponent (detalhes)                   │  │
│  │  • CommandFormComponent (execução de comandos)        │  │
│  └──────────────┬────────────────────────────────────────┘  │
│                 │                                            │
│  ┌──────────────▼────────────────────────────────────────┐  │
│  │      Service Layer (Services)                        │  │
│  │  • AuthService (autenticação, sessão)                │  │
│  │  • DeviceService (CRUD de dispositivos)              │  │
│  │  • NotificationService (toast notifications)         │  │
│  └──────────────┬────────────────────────────────────────┘  │
│                 │                                            │
│  ┌──────────────▼────────────────────────────────────────┐  │
│  │      Infrastructure Layer (Interceptors/Guards)      │  │
│  │  • AuthInterceptor (adiciona header Authorization)   │  │
│  │  • ErrorInterceptor (tratamento global de erros)     │  │
│  │  • AuthGuard (proteção de rotas)                     │  │
│  └───────────────────────────────────────────────────────┘  │
└─────────────────┬───────────────────────────────────────────┘
                  │
                  │ HTTP REST (JSON)
                  │ Authorization: Basic <token>
                  ▼
         ┌─────────────────┐
         │  Backend C#     │
         │  (.NET 10)      │
         │  Port 5045      │
         └─────────────────┘
```

### Fluxo de Execução de Comando

```
1. Usuário seleciona dispositivo
   ↓
2. DeviceDetailComponent exibe comandos disponíveis
   ↓
3. Usuário seleciona comando e preenche parâmetros
   ↓
4. CommandFormComponent valida entrada
   ↓
5. DeviceService.executeCommand() → POST /api/device/{id}/execute-command
   ↓
6. AuthInterceptor adiciona header Authorization
   ↓
7. Backend C# valida e encaminha para Python Agent
   ↓
8. Resposta retorna para frontend
   ↓
9. NotificationService exibe toast de sucesso/erro
```

## 🚀 Execução

### Pré-requisitos

- **Node.js 18+** e **npm**
- **Angular CLI 20.3.4+**
- **Backend C#** rodando em `http://localhost:5045` (ou configurado em environment.ts)

### Desenvolvimento Local

```bash
# 1. Navegar para o diretório
cd web-iot-management

# 2. Instalar dependências
npm install

# 3. Configurar ambiente (editar src/environments/environment.ts)
# Alterar apiUrl para a URL do backend

# 4. Executar servidor de desenvolvimento
npm start
# ou
ng serve
```

A aplicação estará disponível em:
- **HTTP**: `http://localhost:4200`

**Credenciais padrão**:
- **Username**: `admin`
- **Password**: `admin123`

### Build para Produção

```bash
# Build de produção
npm run build -- --configuration production

# Arquivos gerados em: dist/web-iot-management/browser/
```

### Usando Docker

```bash
# 1. Build da imagem
docker build -t web-iot-management .

# 2. Executar container
docker run -d \
  --name web-iot-management \
  -p 80:80 \
  web-iot-management
```

### Usando Docker Compose (Recomendado)

```bash
# Na raiz do workspace (onde está o docker-compose.yml)
docker-compose up -d web-iot-management
```

## ⚙️ Configuração

### Variáveis de Ambiente

Edite `src/environments/environment.ts`:

```typescript
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5045/api'  // URL do backend C#
};
```

Para produção, edite `src/environments/environment.prod.ts`:

```typescript
export const environment = {
  production: true,
  apiUrl: 'https://api.seudominio.com/api'
};
```

### Autenticação

A aplicação usa **Basic Authentication** com as seguintes credenciais padrão:

- **Username**: `admin`
- **Password**: `admin123`

O token é gerado automaticamente e armazenado em `sessionStorage` após login bem-sucedido.

## 📱 Funcionalidades

### 1. Login
- Autenticação com username e password
- Validação de credenciais
- Armazenamento de sessão
- Redirecionamento automático após login

### 2. Listagem de Dispositivos
- Exibição de todos os dispositivos cadastrados
- Cards responsivos com informações básicas
- Navegação para detalhes do dispositivo

### 3. Detalhes do Dispositivo
- Informações completas (fabricante, descrição, URL)
- Lista de comandos disponíveis
- Descrição de cada comando e formato de resposta
- Botão para executar comando

### 4. Execução de Comandos
- Formulário dinâmico baseado nos parâmetros do comando
- Validação de campos obrigatórios
- Feedback visual de loading durante execução
- Exibição de resultado ou erro

### 5. Notificações
- Toast notifications para sucesso/erro
- Auto-dismiss após 3 segundos
- Posicionamento no topo da tela

## 📁 Estrutura do Projeto

```
src/
├── app/
│   ├── core/                    # Serviços core, guards, interceptors
│   │   ├── guards/
│   │   │   └── auth.guard.ts    # Proteção de rotas
│   │   ├── interceptors/
│   │   │   ├── auth.interceptor.ts      # Adiciona header Authorization
│   │   │   └── error.interceptor.ts     # Tratamento global de erros
│   │   └── services/
│   │       ├── auth.service.ts          # Autenticação e sessão
│   │       └── notification.service.ts  # Toast notifications
│   ├── features/                # Módulos de funcionalidades
│   │   ├── auth/
│   │   │   └── login/           # Componente de login
│   │   └── devices/
│   │       ├── device-list/     # Listagem de dispositivos
│   │       ├── device-detail/   # Detalhes do dispositivo
│   │       ├── command-form/    # Formulário de comando
│   │       └── services/
│   │           └── device.service.ts    # CRUD de dispositivos
│   ├── shared/                  # Componentes e utilitários compartilhados
│   │   ├── components/          # Componentes reutilizáveis
│   │   ├── models/              # Interfaces TypeScript
│   │   └── utils/               # Funções utilitárias
│   ├── app.component.ts         # Componente raiz
│   ├── app.config.ts            # Configuração da aplicação
│   └── app.routes.ts            # Configuração de rotas
├── environments/                # Configurações de ambiente
│   ├── environment.ts           # Desenvolvimento
│   └── environment.prod.ts      # Produção
└── styles.scss                  # Estilos globais (Tailwind CSS)
```

## 🎨 Tecnologias

- **Angular 20** - Framework frontend moderno
- **TypeScript 5.9** - JavaScript tipado
- **RxJS 7.8** - Programação reativa
- **Angular Signals** - Gerenciamento de estado reativo
- **Tailwind CSS 3.4** - Framework CSS utility-first
- **Jasmine + Karma** - Framework de testes
- **fast-check** - Testes baseados em propriedades

### Padrões de Design

- **Standalone Components** - Sem NgModules
- **Angular Signals** - Estado reativo
- **OnPush Change Detection** - Otimização de performance
- **Lazy Loading** - Carregamento sob demanda
- **Functional Guards** - Proteção de rotas moderna
- **HTTP Interceptors** - Tratamento centralizado

## 🧪 Testes

### Executar Todos os Testes

```bash
npm test
```

### Executar sem Watch Mode

```bash
npm test -- --no-watch
```

### Executar com Cobertura

```bash
npm test -- --no-watch --code-coverage
```

### Executar em Headless Chrome

```bash
npm test -- --no-watch --browsers=ChromeHeadless
```

**Total**: 186 testes (98.4% passando) ✅

## 🎨 Estilização

### Tailwind CSS

O projeto usa **Tailwind CSS** com tema personalizado:

- **Cor Primária**: Azul (#0ea5e9)
- **Cor de Sucesso**: Verde (#22c55e)
- **Cor de Erro**: Vermelho (#ef4444)
- **Fonte**: Inter (Google Fonts)

### Classes Customizadas

```html
<!-- Botões -->
<button class="btn-primary">Botão Primário</button>
<button class="btn-secondary">Botão Secundário</button>
<button class="btn-outline">Botão Outline</button>

<!-- Cards -->
<div class="card">Card Estático</div>
<div class="card-hover">Card com Hover</div>

<!-- Inputs -->
<input type="text" class="input" placeholder="Campo de entrada">
<label class="label">Rótulo do Campo</label>

<!-- Badges -->
<span class="badge-primary">Badge Primário</span>
<span class="badge-success">Badge de Sucesso</span>
```

## 📱 Design Responsivo

A aplicação é totalmente responsiva com breakpoints:

- **Mobile**: < 768px
- **Tablet**: 768px - 1024px
- **Desktop**: > 1024px

Todos os elementos interativos atendem aos requisitos WCAG 2.1 de tamanho de toque (mínimo 44x44px).

## 🐛 Troubleshooting

### Erro: "Cannot connect to backend"

**Solução**: Verifique se o backend C# está rodando:
```bash
curl http://localhost:5045/api/device
```

Configure a URL correta em `src/environments/environment.ts`:
```typescript
apiUrl: 'http://localhost:5045/api'
```

### Erro: "Unauthorized" (401)

**Solução**: Verifique as credenciais de login. Credenciais padrão:
- Username: `admin`
- Password: `admin123`

### Erro: "CORS policy"

**Solução**: Configure CORS no backend C# para permitir requisições do frontend:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
```

## 📖 Documentação Adicional

- **[Endpoints da API](docs/ENDPOINTS.md)** - Documentação completa da API backend
- **[Performance](docs/PERFORMANCE.md)** - Guia de otimização de performance
- **[Testes](docs/TEST_SUMMARY.md)** - Resumo de resultados de testes

## 🌐 Suporte a Navegadores

- Chrome (última versão)
- Firefox (última versão)
- Safari (última versão)
- Edge (última versão)

## 📄 Licença

Desenvolvido como parte do desafio técnico do Centro de Pesquisas Avançadas Wernher von Braun.

---

**Desenvolvido com ❤️ usando Angular 20**
