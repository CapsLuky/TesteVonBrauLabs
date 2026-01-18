# Documento de Design

## Visão Geral

O Frontend de Gerenciamento de Dispositivos IoT é uma aplicação Angular 20 single-page que fornece uma interface moderna e responsiva para gerenciar dispositivos IoT através da plataforma CIoTD. A aplicação utiliza componentes standalone, Angular Signals para gerenciamento de estado reativo, RxJS para operações assíncronas, e **Tailwind CSS** para estilização. O design segue uma arquitetura em camadas com separação clara entre apresentação, lógica de negócio e acesso a dados.

### Princípios de Design

1. **Reatividade**: Uso de Signals para estado local e RxJS para streams assíncronos
2. **Modularidade**: Componentes standalone com responsabilidades únicas
3. **Performance**: OnPush change detection e lazy loading de rotas
4. **Manutenibilidade**: Código TypeScript tipado com strict mode
5. **Acessibilidade**: Interfaces responsivas e semântica HTML adequada
6. **Estilização Utilitária**: Tailwind CSS para desenvolvimento rápido e consistente

## Arquitetura

### Estrutura de Camadas

```
┌─────────────────────────────────────────┐
│         Camada de Apresentação          │
│  (Components, Templates, Directives)    │
└─────────────────┬───────────────────────┘
                  │
┌─────────────────▼───────────────────────┐
│      Camada de Lógica de Negócio        │
│         (Services, Guards)              │
└─────────────────┬───────────────────────┘
                  │
┌─────────────────▼───────────────────────┐
│       Camada de Acesso a Dados          │
│      (HTTP Client, Interceptors)        │
└─────────────────────────────────────────┘
```

### Estrutura de Diretórios

```
src/
├── app/
│   ├── core/
│   │   ├── guards/
│   │   │   └── auth.guard.ts
│   │   ├── interceptors/
│   │   │   └── auth.interceptor.ts
│   │   └── services/
│   │       ├── auth.service.ts
│   │       └── notification.service.ts
│   ├── features/
│   │   ├── auth/
│   │   │   ├── login/
│   │   │   │   ├── login.component.ts
│   │   │   │   └── login.component.html
│   │   │   └── auth.routes.ts
│   │   └── devices/
│   │       ├── device-list/
│   │       │   ├── device-list.component.ts
│   │       │   └── device-list.component.html
│   │       ├── device-detail/
│   │       │   ├── device-detail.component.ts
│   │       │   └── device-detail.component.html
│   │       ├── command-form/
│   │       │   ├── command-form.component.ts
│   │       │   └── command-form.component.html
│   │       ├── services/
│   │       │   └── device.service.ts
│   │       └── devices.routes.ts
│   ├── shared/
│   │   ├── components/
│   │   │   ├── loading-spinner/
│   │   │   ├── error-message/
│   │   │   └── notification-toast/
│   │   ├── models/
│   │   │   ├── api-response.model.ts
│   │   │   ├── device.model.ts
│   │   │   └── command.model.ts
│   │   └── utils/
│   │       └── form-validators.ts
│   ├── app.component.ts
│   ├── app.config.ts
│   └── app.routes.ts
└── environments/
    ├── environment.ts
    └── environment.prod.ts
```

## Componentes e Interfaces

### 1. Componente de Login (LoginComponent)

**Responsabilidade**: Autenticar usuários e gerenciar estado de login

**Interface Pública**:
```typescript
interface LoginComponent {
  // Signals
  username: WritableSignal<string>;
  password: WritableSignal<string>;
  isLoading: WritableSignal<boolean>;
  errorMessage: WritableSignal<string | null>;
  
  // Computed
  isFormValid: Signal<boolean>;
  
  // Métodos
  onSubmit(): void;
}
```

**Estado Interno**:
- `username`: Signal para o campo de usuário
- `password`: Signal para o campo de senha
- `isLoading`: Indica se a autenticação está em progresso
- `errorMessage`: Mensagem de erro de autenticação
- `isFormValid`: Computed signal que valida se ambos os campos estão preenchidos

**Comportamento**:
1. Renderiza formulário reativo com campos de usuário e senha
2. Valida campos obrigatórios antes de permitir submissão
3. Chama `AuthService.login()` ao submeter
4. Redireciona para `/devices` em caso de sucesso
5. Exibe mensagem de erro em caso de falha

### 2. Componente de Lista de Dispositivos (DeviceListComponent)

**Responsabilidade**: Exibir lista de dispositivos disponíveis

**Interface Pública**:
```typescript
interface DeviceListComponent {
  // Signals
  devices: WritableSignal<string[]>;
  isLoading: WritableSignal<boolean>;
  errorMessage: WritableSignal<string | null>;
  
  // Computed
  hasDevices: Signal<boolean>;
  
  // Métodos
  loadDevices(): void;
  onDeviceClick(deviceId: string): void;
  onRetry(): void;
}
```

**Estado Interno**:
- `devices`: Array de identificadores de dispositivos
- `isLoading`: Indica carregamento da lista
- `errorMessage`: Mensagem de erro ao carregar
- `hasDevices`: Computed signal que verifica se há dispositivos

**Comportamento**:
1. Carrega lista de dispositivos no `ngOnInit` via `DeviceService`
2. Exibe loading spinner durante carregamento
3. Renderiza cards clicáveis para cada dispositivo
4. Navega para `/devices/:id` ao clicar em um dispositivo
5. Exibe mensagem de erro com botão de retry em caso de falha

### 3. Componente de Detalhes do Dispositivo (DeviceDetailComponent)

**Responsabilidade**: Exibir informações detalhadas de um dispositivo e seus comandos

**Interface Pública**:
```typescript
interface DeviceDetailComponent {
  // Inputs
  deviceId: InputSignal<string>;
  
  // Signals
  device: WritableSignal<Device | null>;
  selectedCommand: WritableSignal<CommandDescription | null>;
  isLoading: WritableSignal<boolean>;
  errorMessage: WritableSignal<string | null>;
  
  // Computed
  hasCommands: Signal<boolean>;
  
  // Métodos
  loadDevice(): void;
  onCommandSelect(command: CommandDescription): void;
  onBackToList(): void;
}
```

**Estado Interno**:
- `deviceId`: ID do dispositivo (via route param)
- `device`: Objeto completo do dispositivo
- `selectedCommand`: Comando atualmente selecionado
- `isLoading`: Indica carregamento dos detalhes
- `errorMessage`: Mensagem de erro ao carregar
- `hasCommands`: Computed signal que verifica se há comandos

**Comportamento**:
1. Extrai `deviceId` dos parâmetros da rota
2. Carrega detalhes do dispositivo via `DeviceService`
3. Exibe informações: identificador, descrição, fabricante, URL
4. Lista comandos disponíveis com nome e descrição
5. Permite seleção de comando para execução
6. Renderiza `CommandFormComponent` quando comando é selecionado

### 4. Componente de Formulário de Comando (CommandFormComponent)

**Responsabilidade**: Gerar dinamicamente formulário de parâmetros e executar comandos

**Interface Pública**:
```typescript
interface CommandFormComponent {
  // Inputs
  deviceId: InputSignal<string>;
  command: InputSignal<CommandDescription>;
  
  // Outputs
  commandExecuted: OutputEmitterRef<CommandExecutionResult>;
  
  // Signals
  form: WritableSignal<FormGroup>;
  isExecuting: WritableSignal<boolean>;
  executionResult: WritableSignal<string | null>;
  
  // Computed
  hasParameters: Signal<boolean>;
  isFormValid: Signal<boolean>;
  
  // Métodos
  buildForm(): void;
  onExecute(): void;
  onReset(): void;
}
```

**Estado Interno**:
- `form`: FormGroup reativo gerado dinamicamente
- `isExecuting`: Indica execução em progresso
- `executionResult`: Resultado da última execução
- `hasParameters`: Computed signal que verifica se comando tem parâmetros
- `isFormValid`: Computed signal que valida o formulário

**Comportamento**:
1. Recebe comando via input signal
2. Gera FormGroup dinamicamente baseado em `command.command.parameters`
3. Cria FormControl para cada parâmetro com validação required
4. Renderiza campos de input com labels e descrições
5. Valida formulário antes de permitir execução
6. Chama `DeviceService.executeCommand()` ao submeter
7. Exibe resultado via `NotificationService`
8. Emite evento `commandExecuted` para componente pai

### 5. Serviço de Autenticação (AuthService)

**Responsabilidade**: Gerenciar autenticação e estado do usuário

**Interface Pública**:
```typescript
interface AuthService {
  // Signals
  isAuthenticated: Signal<boolean>;
  currentUser: Signal<string | null>;
  
  // Métodos
  login(username: string, password: string): Observable<boolean>;
  logout(): void;
  getAuthHeader(): string;
}
```

**Estado Interno**:
- `_isAuthenticated`: WritableSignal privado para estado de autenticação
- `_currentUser`: WritableSignal privado para usuário atual
- `credentials`: Credenciais codificadas em base64

**Comportamento**:
1. Valida credenciais contra valores fixos (admin/admin123)
2. Armazena estado de autenticação em signal
3. Persiste credenciais em sessionStorage
4. Fornece header de autenticação para requisições HTTP
5. Limpa estado ao fazer logout

### 6. Serviço de Dispositivos (DeviceService)

**Responsabilidade**: Comunicação HTTP com API de dispositivos

**Interface Pública**:
```typescript
interface DeviceService {
  getDevices(): Observable<ApiResponse<DeviceList>>;
  getDeviceById(id: string): Observable<ApiResponse<Device>>;
  executeCommand(
    deviceId: string,
    request: CommandExecutionRequest
  ): Observable<ApiResponse<CommandExecutionResult>>;
}
```

**Comportamento**:
1. Injeta `HttpClient` e `AuthService`
2. Configura base URL da API
3. Adiciona headers de autenticação em todas as requisições
4. Retorna Observables tipados com `ApiResponse<T>`
5. Não trata erros (delegado para interceptor)

### 7. Serviço de Notificações (NotificationService)

**Responsabilidade**: Gerenciar exibição de notificações toast

**Interface Pública**:
```typescript
interface NotificationService {
  // Signals
  notifications: Signal<Notification[]>;
  
  // Métodos
  success(message: string): void;
  error(message: string): void;
  info(message: string): void;
  remove(id: string): void;
}
```

**Estado Interno**:
- `_notifications`: WritableSignal privado com array de notificações
- `notificationTimeout`: Tempo de exibição (5000ms)

**Comportamento**:
1. Adiciona notificações ao array com ID único
2. Remove automaticamente após timeout
3. Permite remoção manual pelo usuário
4. Limita número máximo de notificações simultâneas (3)

### 8. Guard de Autenticação (AuthGuard)

**Responsabilidade**: Proteger rotas que requerem autenticação

**Interface Pública**:
```typescript
const authGuard: CanActivateFn = (route, state) => boolean | UrlTree;
```

**Comportamento**:
1. Injeta `AuthService` e `Router`
2. Verifica `isAuthenticated()` signal
3. Permite acesso se autenticado
4. Redireciona para `/login` se não autenticado
5. Preserva URL original para redirect após login

### 9. Interceptor de Autenticação (AuthInterceptor)

**Responsabilidade**: Adicionar headers de autenticação e tratar erros HTTP

**Interface Pública**:
```typescript
const authInterceptor: HttpInterceptorFn = (req, next) => Observable<HttpEvent<unknown>>;
```

**Comportamento**:
1. Injeta `AuthService`, `Router`, `NotificationService`
2. Adiciona header `Authorization` com Basic Auth
3. Adiciona header `Content-Type: application/json`
4. Intercepta erros HTTP:
   - 401: Redireciona para login
   - 404: Exibe notificação "não encontrado"
   - 500: Exibe notificação "erro do servidor"
   - Network: Exibe notificação "erro de conexão"

## Modelos de Dados

### ApiResponse<T>

```typescript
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
```

### Device

```typescript
interface Device {
  identifier: string;
  description: string;
  manufacturer: string;
  url: string;
  commands: CommandDescription[];
}

interface DeviceList {
  devices: string[];
}
```

### Command

```typescript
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
```

### CommandExecution

```typescript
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

### Notification

```typescript
interface Notification {
  id: string;
  type: 'success' | 'error' | 'info';
  message: string;
  timestamp: number;
}
```

## Roteamento

### Configuração de Rotas

```typescript
// app.routes.ts
const routes: Routes = [
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { path: 'login', loadChildren: () => import('./features/auth/auth.routes') },
  {
    path: 'devices',
    loadChildren: () => import('./features/devices/devices.routes'),
    canActivate: [authGuard]
  },
  { path: '**', redirectTo: '/login' }
];

// devices.routes.ts
const routes: Routes = [
  { path: '', component: DeviceListComponent },
  { path: ':id', component: DeviceDetailComponent }
];
```

### Estratégia de Lazy Loading

- Módulos de features carregados sob demanda
- Reduz bundle inicial
- Melhora tempo de carregamento inicial

## Propriedades de Correção

*Uma propriedade é uma característica ou comportamento que deve ser verdadeiro em todas as execuções válidas de um sistema - essencialmente, uma declaração formal sobre o que o sistema deve fazer. Propriedades servem como ponte entre especificações legíveis por humanos e garantias de correção verificáveis por máquina.*

Agora vou realizar a análise de prework dos critérios de aceitação para determinar quais são testáveis como propriedades:


### Reflexão sobre Propriedades

Após análise dos critérios de aceitação, identifiquei as seguintes redundâncias e oportunidades de consolidação:

**Redundâncias Identificadas**:

1. **Propriedades de Notificação**: Os critérios 5.3, 5.4 e 6.5 todos testam exibição de notificações. Podem ser consolidados em uma propriedade única sobre o sistema de notificações.

2. **Propriedades de Headers HTTP**: Os critérios 9.1 e 9.2 testam headers HTTP. Podem ser combinados em uma propriedade sobre configuração correta de headers.

3. **Propriedades de Validação de Formulário**: Os critérios 4.4 e 4.6 testam validação de formulários. Podem ser consolidados em uma propriedade sobre validação de entrada.

4. **Propriedades de Estado de Carregamento**: Os critérios 2.2, 3.2 e 5.2 testam exibição de indicadores de carregamento. Podem ser consolidados em uma propriedade sobre estados de loading.

**Propriedades Mantidas**:
- Propriedades de autenticação (1.2, 1.3, 1.4, 1.5, 1.6) - cada uma testa aspecto único do fluxo de autenticação
- Propriedades de renderização de dados (2.1, 3.1, 3.5, 4.1, 4.3) - cada uma testa renderização de diferentes tipos de dados
- Propriedades de execução de comando (5.1, 5.5) - testam aspectos únicos da execução
- Propriedades de tratamento de erro HTTP (9.3, 9.4, 9.5) - cada uma testa aspecto único do tratamento de erros

### Propriedades de Correção

**Propriedade 1: Autenticação com Credenciais Válidas**

*Para qualquer* tentativa de login com credenciais válidas (admin/admin123), o sistema deve autenticar o usuário com sucesso e redirecionar para a página de lista de dispositivos.

**Valida: Requisitos 1.2**

---

**Propriedade 2: Rejeição de Credenciais Inválidas**

*Para qualquer* tentativa de login com credenciais que não sejam exatamente admin/admin123, o sistema deve rejeitar a autenticação, exibir mensagem de erro e impedir acesso às rotas protegidas.

**Valida: Requisitos 1.3**

---

**Propriedade 3: Persistência de Estado de Autenticação**

*Para qualquer* usuário autenticado, recarregar a página deve manter o estado de autenticação sem requerer novo login.

**Valida: Requisitos 1.4**

---

**Propriedade 4: Proteção de Rotas**

*Para qualquer* rota protegida, tentativas de acesso por usuários não autenticados devem resultar em redirecionamento para a página de login.

**Valida: Requisitos 1.5**

---

**Propriedade 5: Limpeza de Estado no Logout**

*Para qualquer* usuário autenticado que executa logout, o sistema deve limpar completamente o estado de autenticação e redirecionar para a página de login.

**Valida: Requisitos 1.6**

---

**Propriedade 6: Exibição Completa de Dispositivos**

*Para qualquer* resposta da API contendo lista de dispositivos, todos os identificadores retornados devem ser exibidos na interface de lista.

**Valida: Requisitos 2.1**

---

**Propriedade 7: Navegação para Detalhes de Dispositivo**

*Para qualquer* dispositivo clicado na lista, o sistema deve navegar para a rota de detalhes correspondente (/devices/:id).

**Valida: Requisitos 2.5**

---

**Propriedade 8: Renderização Completa de Informações do Dispositivo**

*Para qualquer* dispositivo carregado, o sistema deve exibir todos os campos obrigatórios: identificador, descrição, fabricante e URL.

**Valida: Requisitos 3.1**

---

**Propriedade 9: Exibição de Todos os Comandos**

*Para qualquer* dispositivo com comandos, o sistema deve exibir cada comando com seu nome e descrição completos.

**Valida: Requisitos 3.5**

---

**Propriedade 10: Geração Dinâmica de Campos de Formulário**

*Para qualquer* comando selecionado, o número de campos de formulário gerados deve ser igual ao número de parâmetros definidos no schema do comando.

**Valida: Requisitos 4.1**

---

**Propriedade 11: Campos Rotulados para Parâmetros**

*Para qualquer* comando com parâmetros, cada parâmetro deve resultar em um campo de entrada com label contendo o nome do parâmetro e descrição visível.

**Valida: Requisitos 4.3**

---

**Propriedade 12: Validação de Formulário de Comando**

*Para qualquer* formulário de comando com parâmetros obrigatórios, o formulário deve ser inválido e impedir submissão quando qualquer parâmetro obrigatório estiver vazio ou em formato inválido.

**Valida: Requisitos 4.4, 4.6**

---

**Propriedade 13: Requisição Completa de Execução de Comando**

*Para qualquer* execução de comando válida, a requisição HTTP enviada deve conter deviceId, command name e todos os parâmetros preenchidos no formato correto.

**Valida: Requisitos 5.1**

---

**Propriedade 14: Reabilitação de Botão Após Execução**

*Para qualquer* execução de comando (bem-sucedida ou falha), o botão de executar deve ser reabilitado após a conclusão da operação.

**Valida: Requisitos 5.5**

---

**Propriedade 15: Sistema de Notificações Consistente**

*Para qualquer* operação que complete (sucesso ou falha), o sistema deve exibir uma notificação apropriada (sucesso para operações bem-sucedidas, erro para falhas) no Sistema_Notificação.

**Valida: Requisitos 5.3, 5.4, 6.5**

---

**Propriedade 16: Gerenciamento de Múltiplas Notificações**

*Para qualquer* sequência de múltiplas notificações, o sistema deve exibi-las de forma não sobreposta, limitando o número máximo de notificações simultâneas visíveis.

**Valida: Requisitos 6.7**

---

**Propriedade 17: Tamanhos Mínimos de Alvos de Toque**

*Para qualquer* elemento interativo (botões, links, campos de formulário), as dimensões CSS devem ser no mínimo 44x44 pixels para garantir acessibilidade em dispositivos touch.

**Valida: Requisitos 7.4**

---

**Propriedade 18: Atualização de Signals Após Operações Assíncronas**

*Para qualquer* operação assíncrona (requisição HTTP, timeout), os signals relevantes devem ser atualizados para refletir o novo estado após a conclusão da operação.

**Valida: Requisitos 8.4**

---

**Propriedade 19: Headers HTTP Corretos**

*Para qualquer* requisição HTTP, os headers devem incluir Authorization com Basic Auth codificado em base64 e Content-Type como application/json.

**Valida: Requisitos 9.1, 9.2**

---

**Propriedade 20: Parsing de ApiResponse**

*Para qualquer* resposta HTTP bem-sucedida, o sistema deve parsear corretamente a estrutura ApiResponse<T> extraindo isSuccess, value e errors.

**Valida: Requisitos 9.3**

---

**Propriedade 21: Extração de Mensagens de Erro**

*Para qualquer* resposta HTTP contendo array de erros não vazio, o sistema deve extrair e exibir as mensagens de erro do array errors.

**Valida: Requisitos 9.4**

---

**Propriedade 22: Tratamento Gracioso de Falhas HTTP**

*Para qualquer* requisição HTTP que falhe (erro de rede, timeout, status de erro), o sistema deve capturar o erro, exibir feedback apropriado ao usuário e não deixar a aplicação em estado inconsistente.

**Valida: Requisitos 9.5**

## Tratamento de Erros

### Estratégia de Tratamento de Erros

**Camadas de Tratamento**:

1. **Interceptor HTTP**: Captura erros HTTP globalmente
2. **Serviços**: Transformam erros em formatos específicos do domínio
3. **Componentes**: Exibem feedback ao usuário via NotificationService

### Tipos de Erro e Respostas

| Tipo de Erro | Status HTTP | Ação do Sistema |
|--------------|-------------|-----------------|
| Não Autenticado | 401 | Redirecionar para /login, limpar estado |
| Não Encontrado | 404 | Exibir notificação "Recurso não encontrado" |
| Erro do Servidor | 500 | Exibir notificação "Erro no servidor, tente novamente" |
| Erro de Rede | - | Exibir notificação "Erro de conexão, verifique sua internet" |
| Timeout | - | Exibir notificação "Requisição expirou, tente novamente" |
| Validação | 400 | Extrair mensagens de errors[] e exibir |

### Recuperação de Erros

**Estratégias de Recuperação**:

1. **Retry Automático**: Não implementado (usuário controla retries)
2. **Fallback**: Exibir estado de erro com opção de retry manual
3. **Estado Consistente**: Sempre reverter signals para estado válido após erro
4. **Logging**: Console.error para debugging em desenvolvimento

### Mensagens de Erro Amigáveis

**Mapeamento de Códigos de Erro**:

```typescript
const ERROR_MESSAGES: Record<string, string> = {
  'DEVICE_NOT_FOUND': 'Dispositivo não encontrado',
  'COMMAND_NOT_FOUND': 'Comando não encontrado no dispositivo',
  'MISSING_PARAMETERS': 'Parâmetros obrigatórios não fornecidos',
  'DEVICE_ALREADY_EXISTS': 'Já existe um dispositivo com este identificador',
  'UNAUTHORIZED': 'Credenciais inválidas',
  'NETWORK_ERROR': 'Erro de conexão. Verifique sua internet.',
  'TIMEOUT': 'A requisição demorou muito. Tente novamente.',
  'UNKNOWN': 'Erro desconhecido. Tente novamente.'
};
```

## Tratamento de Erros

### Estratégia de Tratamento de Erros

**Camadas de Tratamento**:

1. **Interceptor HTTP**: Captura erros HTTP globalmente
2. **Serviços**: Transformam erros em formatos específicos do domínio
3. **Componentes**: Exibem feedback ao usuário via NotificationService

### Tipos de Erro e Respostas

| Tipo de Erro | Status HTTP | Ação do Sistema |
|--------------|-------------|-----------------|
| Não Autenticado | 401 | Redirecionar para /login, limpar estado |
| Não Encontrado | 404 | Exibir notificação "Recurso não encontrado" |
| Erro do Servidor | 500 | Exibir notificação "Erro no servidor, tente novamente" |
| Erro de Rede | - | Exibir notificação "Erro de conexão, verifique sua internet" |
| Timeout | - | Exibir notificação "Requisição expirou, tente novamente" |
| Validação | 400 | Extrair mensagens de errors[] e exibir |

### Recuperação de Erros

**Estratégias de Recuperação**:

1. **Retry Automático**: Não implementado (usuário controla retries)
2. **Fallback**: Exibir estado de erro com opção de retry manual
3. **Estado Consistente**: Sempre reverter signals para estado válido após erro
4. **Logging**: Console.error para debugging em desenvolvimento

### Mensagens de Erro Amigáveis

**Mapeamento de Códigos de Erro**:

```typescript
const ERROR_MESSAGES: Record<string, string> = {
  'DEVICE_NOT_FOUND': 'Dispositivo não encontrado',
  'COMMAND_NOT_FOUND': 'Comando não encontrado no dispositivo',
  'MISSING_PARAMETERS': 'Parâmetros obrigatórios não fornecidos',
  'DEVICE_ALREADY_EXISTS': 'Já existe um dispositivo com este identificador',
  'UNAUTHORIZED': 'Credenciais inválidas',
  'NETWORK_ERROR': 'Erro de conexão. Verifique sua internet.',
  'TIMEOUT': 'A requisição demorou muito. Tente novamente.',
  'UNKNOWN': 'Erro desconhecido. Tente novamente.'
};
```

## Sistema de Design com Tailwind CSS

### Configuração do Tailwind

O projeto utiliza Tailwind CSS v3+ com configuração personalizada para tema claro IoT Management.

**Arquivo de Configuração** (`tailwind.config.js`):
- Paleta de cores personalizada (primary, secondary, success, warning, error)
- Fonte Inter do Google Fonts
- Sombras customizadas para cards
- Tamanhos mínimos de toque (44x44px) para acessibilidade
- Plugin @tailwindcss/forms para estilização de formulários

### Paleta de Cores

**Primary (Azul)**: Ações principais, links, botões primários
- 500: `#0ea5e9` (cor principal)
- 600: `#0284c7` (hover)
- 700: `#0369a1` (active)

**Secondary (Cinza)**: Texto, bordas, backgrounds secundários
- 50: `#f8fafc` (background)
- 700: `#334155` (texto)
- 900: `#0f172a` (texto escuro)

**Success (Verde)**: Operações bem-sucedidas
- 500: `#22c55e`

**Error (Vermelho)**: Erros e alertas
- 500: `#ef4444`

**Warning (Amarelo)**: Avisos
- 500: `#f59e0b`

### Classes Utilitárias Customizadas

**Botões**:
```html
<button class="btn-primary">Botão Primário</button>
<button class="btn-secondary">Botão Secundário</button>
<button class="btn-outline">Botão Outline</button>
<button class="btn-success">Sucesso</button>
<button class="btn-error">Erro</button>
```

**Cards**:
```html
<div class="card">Card Estático</div>
<div class="card-hover">Card com Hover</div>
```

**Inputs**:
```html
<input type="text" class="input" placeholder="Campo normal">
<input type="text" class="input-error" placeholder="Campo com erro">
```

**Labels**:
```html
<label class="label">Nome do Campo</label>
```

**Badges**:
```html
<span class="badge-primary">Primary</span>
<span class="badge-success">Success</span>
<span class="badge-warning">Warning</span>
<span class="badge-error">Error</span>
```

**Container**:
```html
<div class="container-app">Conteúdo centralizado</div>
```

### Responsividade

Tailwind usa breakpoints mobile-first:
- `sm:` - 640px (tablet pequeno)
- `md:` - 768px (tablet)
- `lg:` - 1024px (desktop)
- `xl:` - 1280px (desktop grande)

**Exemplo de uso**:
```html
<div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
  <!-- Cards responsivos -->
</div>
```

### Acessibilidade

Todas as classes customizadas garantem:
- Tamanhos mínimos de toque: `min-h-touch min-w-touch` (44x44px)
- Focus rings visíveis: `focus:ring-2 focus:ring-primary-500`
- Contraste adequado de cores (WCAG AA)
- Transições suaves: `transition-all duration-200`

### Animações

**Loading Spinner**:
```html
<div class="animate-spin rounded-full h-8 w-8 border-b-2 border-primary-600"></div>
```

**Fade In**:
```html
<div class="fade-in">Conteúdo com fade in</div>
```

### Exemplos de Componentes

**Card de Dispositivo**:
```html
<div class="card-hover">
  <h3 class="text-lg font-semibold text-secondary-900 mb-2">device-001</h3>
  <p class="text-sm text-secondary-600">Sensor de Temperatura</p>
  <span class="badge-primary mt-2">Ativo</span>
</div>
```

**Formulário de Login**:
```html
<form class="card max-w-md mx-auto">
  <h2 class="text-2xl font-bold text-center mb-6">Login</h2>
  
  <div class="mb-4">
    <label class="label">Usuário</label>
    <input type="text" class="input" placeholder="Digite seu usuário">
  </div>
  
  <div class="mb-6">
    <label class="label">Senha</label>
    <input type="password" class="input" placeholder="Digite sua senha">
  </div>
  
  <button type="submit" class="btn-primary w-full">Entrar</button>
</form>
```

**Notificação Toast**:
```html
<div class="fixed top-4 right-4 fade-in">
  <div class="bg-success-50 border-l-4 border-success-500 p-4 rounded-lg shadow-card">
    <div class="flex items-center">
      <div class="flex-1">
        <p class="text-sm font-medium text-success-800">Sucesso!</p>
        <p class="text-sm text-success-700">Comando executado com sucesso.</p>
      </div>
      <button class="touch-target ml-4 text-success-500 hover:text-success-700">
        ✕
      </button>
    </div>
  </div>
</div>
```

## Estratégia de Testes

### Abordagem Dual de Testes

A estratégia de testes combina **testes unitários** e **testes baseados em propriedades** para cobertura abrangente:

**Testes Unitários**:
- Exemplos específicos de comportamento
- Casos edge (listas vazias, comandos sem parâmetros)
- Condições de erro específicas (401, 404, 500)
- Integração entre componentes

**Testes Baseados em Propriedades**:
- Propriedades universais que devem valer para todas as entradas
- Cobertura ampla através de geração aleatória de dados
- Validação de invariantes do sistema
- Mínimo de 100 iterações por teste de propriedade

### Biblioteca de Property-Based Testing

**Biblioteca Escolhida**: **fast-check** (https://github.com/dubzzz/fast-check)

**Justificativa**:
- Biblioteca madura e bem mantida para TypeScript/JavaScript
- Integração nativa com Jest e Jasmine
- Suporte a geradores customizados para tipos complexos
- Shrinking automático para encontrar casos mínimos de falha
- Excelente documentação e comunidade ativa

### Configuração de Testes de Propriedade

**Configuração Padrão**:
```typescript
import * as fc from 'fast-check';

// Configuração global para todos os testes de propriedade
const propertyTestConfig = {
  numRuns: 100, // Mínimo de 100 iterações
  verbose: true, // Logging detalhado em caso de falha
  seed: Date.now(), // Seed aleatório para reprodutibilidade
};
```

**Formato de Tag para Testes**:
```typescript
// Feature: iot-device-management-frontend, Property 1: Autenticação com Credenciais Válidas
it('should authenticate and redirect for valid credentials', () => {
  fc.assert(
    fc.property(
      fc.record({
        username: fc.constant('admin'),
        password: fc.constant('admin123')
      }),
      (credentials) => {
        // Test implementation
      }
    ),
    propertyTestConfig
  );
});
```

### Geradores Customizados

**Geradores para Modelos de Domínio**:

```typescript
// Gerador de Device
const deviceArbitrary = fc.record({
  identifier: fc.string({ minLength: 1, maxLength: 50 }),
  description: fc.string({ minLength: 1, maxLength: 200 }),
  manufacturer: fc.string({ minLength: 1, maxLength: 100 }),
  url: fc.webUrl(),
  commands: fc.array(commandDescriptionArbitrary, { maxLength: 10 })
});

// Gerador de CommandDescription
const commandDescriptionArbitrary = fc.record({
  name: fc.string({ minLength: 1, maxLength: 50 }),
  description: fc.string({ minLength: 1, maxLength: 200 }),
  command: fc.record({
    commandString: fc.string({ minLength: 1, maxLength: 50 }),
    parameters: fc.array(parameterArbitrary, { maxLength: 5 })
  })
});

// Gerador de Parameter
const parameterArbitrary = fc.record({
  name: fc.string({ minLength: 1, maxLength: 30 }),
  description: fc.string({ minLength: 1, maxLength: 100 })
});

// Gerador de ApiResponse
const apiResponseArbitrary = <T>(valueArbitrary: fc.Arbitrary<T>) =>
  fc.record({
    isSuccess: fc.boolean(),
    value: fc.option(valueArbitrary, { nil: null }),
    errors: fc.array(fc.record({
      code: fc.string(),
      message: fc.string()
    }))
  });
```

### Cobertura de Testes

**Componentes**:
- LoginComponent: Testes unitários para UI, testes de propriedade para validação
- DeviceListComponent: Testes unitários para estados, testes de propriedade para renderização
- DeviceDetailComponent: Testes unitários para navegação, testes de propriedade para exibição de dados
- CommandFormComponent: Testes de propriedade para geração dinâmica de formulários

**Serviços**:
- AuthService: Testes de propriedade para validação de credenciais e persistência
- DeviceService: Testes unitários para configuração HTTP, mocks de respostas
- NotificationService: Testes de propriedade para gerenciamento de notificações

**Guards e Interceptors**:
- AuthGuard: Testes unitários para redirecionamento
- AuthInterceptor: Testes unitários para adição de headers e tratamento de erros

### Testes de Integração

**Cenários de Integração**:
1. Fluxo completo de autenticação → lista → detalhes → execução de comando
2. Tratamento de erro em cada etapa do fluxo
3. Persistência de estado através de navegação
4. Interação entre NotificationService e componentes

### Testes E2E (Opcional)

**Ferramenta**: Playwright ou Cypress

**Cenários E2E**:
1. Login e navegação completa
2. Execução de comando com parâmetros
3. Tratamento de erro de rede
4. Responsividade em diferentes viewports

### Métricas de Qualidade

**Metas de Cobertura**:
- Cobertura de código: >80%
- Cobertura de propriedades: 100% das propriedades documentadas
- Cobertura de branches: >75%
- Cobertura de funções: >85%

**Ferramentas de Análise**:
- Jest Coverage Report
- SonarQube (opcional)
- ESLint para qualidade de código
- TypeScript strict mode para type safety
