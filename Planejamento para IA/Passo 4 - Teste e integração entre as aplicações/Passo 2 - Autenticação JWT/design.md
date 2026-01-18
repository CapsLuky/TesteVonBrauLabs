# Documento de Design: Autenticação JWT

## Visão Geral

Este design implementa autenticação JWT (JSON Web Token) para a API mínima C# .NET 10, substituindo o mecanismo de Autenticação Básica existente. A implementação segue uma abordagem mínima adequada para um ambiente de demonstração/desafio, validando credenciais contra configuração em vez de um banco de dados.

O design consiste em três componentes principais:
1. **AuthService**: Trata geração e validação de tokens JWT
2. **AuthEndpoints**: Fornece o endpoint /api/auth/login
3. **Configuração de Middleware JWT**: Configura autenticação JWT Bearer do ASP.NET Core

A implementação removerá o BasicAuthenticationHandler existente e configurará autenticação JWT Bearer como o esquema padrão. Todos os DeviceEndpoints existentes serão protegidos por autenticação JWT.

## Arquitetura

### Arquitetura de Alto Nível

```
┌─────────────────┐
│  Angular 20     │
│  Frontend       │
└────────┬────────┘
         │ POST /api/auth/login
         │ {username, password}
         ▼
┌─────────────────────────────────────┐
│  Auth Endpoint                      │
│  - Valida credenciais               │
│  - Chama AuthService.GenerateToken  │
└────────┬────────────────────────────┘
         │ Retorna token JWT
         │
         ▼
┌─────────────────────────────────────┐
│  Cliente armazena token             │
└─────────────────────────────────────┘
         │
         │ GET /api/devices
         │ Authorization: Bearer {token}
         ▼
┌─────────────────────────────────────┐
│  JWT Middleware                     │
│  - Extrai token do header           │
│  - Valida assinatura                │
│  - Valida expiração                 │
│  - Define principal do User         │
└────────┬────────────────────────────┘
         │ Requisição autenticada
         ▼
┌─────────────────────────────────────┐
│  Device Endpoints                   │
│  - Requer [Authorize]               │
│  - Acessa User.Identity             │
└─────────────────────────────────────┘
```

### Fluxo de Interação dos Componentes

1. **Fluxo de Login**:
   - Usuário submete credenciais para /api/auth/login
   - AuthEndpoint valida credenciais contra appsettings.json
   - AuthService gera token JWT com claim de nome de usuário
   - Token retornado ao cliente

2. **Fluxo de Acesso a Endpoint Protegido**:
   - Cliente inclui token JWT no header Authorization
   - JWT Middleware valida assinatura e expiração do token
   - Se válido, requisição prossegue para endpoint com principal User autenticado
   - Se inválido, middleware retorna 401 Unauthorized

## Componentes e Interfaces

### 1. AuthService

**Localização**: `api-business-rules/Api/Services/AuthService.cs`

**Responsabilidades**:
- Gerar tokens JWT com claims de nome de usuário
- Validar credenciais contra configuração
- Assinar tokens usando chave secreta da configuração

**Interface**:

```csharp
public interface IAuthService
{
    string GenerateToken(string username);
    bool ValidateCredentials(string username, string password);
}

public class AuthService : IAuthService
{
    private readonly IConfiguration _configuration;
    
    public AuthService(IConfiguration configuration)
    {
        _configuration = configuration;
    }
    
    public string GenerateToken(string username)
    {
        // Cria token JWT com:
        // - Claim de nome de usuário (ClaimTypes.Name)
        // - Expiração de 1 hora
        // - Assinatura HS256 usando secret da config
        // Retorna: string do token JWT
    }
    
    public bool ValidateCredentials(string username, string password)
    {
        // Valida contra appsettings.json:
        // - Authentication:Username
        // - Authentication:Password
        // Retorna: true se credenciais correspondem, false caso contrário
    }
}
```

**Dependências**:
- `Microsoft.IdentityModel.Tokens`
- `System.IdentityModel.Tokens.Jwt`
- `IConfiguration` para ler appsettings.json

### 2. AuthEndpoints

**Localização**: `api-business-rules/Api/Endpoints/AuthEndpoints.cs`

**Responsabilidades**:
- Tratar requisições POST /api/auth/login
- Validar payload da requisição
- Retornar token JWT ou resposta de erro

**Interface**:

```csharp
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        
        group.MapPost("/login", async (LoginRequest request, IAuthService authService) =>
        {
            // Valida requisição (username/password não-nulos)
            // Chama authService.ValidateCredentials
            // Se válido: retorna { token: "jwt_token_string" }
            // Se inválido: retorna 401 com mensagem de erro
            // Se requisição inválida: retorna 400 com mensagem de erro
        })
        .AllowAnonymous(); // Endpoint de login deve ser acessível sem autenticação
    }
}

public record LoginRequest(string Username, string Password);
public record LoginResponse(string Token);
```

**Detalhes do Endpoint**:
- **Rota**: POST /api/auth/login
- **Corpo da Requisição**: `{ "username": "string", "password": "string" }`
- **Resposta de Sucesso**: 200 OK `{ "token": "jwt_token_string" }`
- **Respostas de Erro**:
  - 400 Bad Request: Username ou password faltando
  - 401 Unauthorized: Credenciais inválidas

### 3. Configuração de Middleware JWT

**Localização**: `api-business-rules/Api/Program.cs`

**Responsabilidades**:
- Configurar autenticação JWT Bearer
- Remover Autenticação Básica
- Configurar pipeline de middleware de autenticação

**Configuração**:

```csharp
// Em Program.cs

// Adicionar autenticação JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]))
        };
    });

builder.Services.AddAuthorization();

// Registrar AuthService
builder.Services.AddSingleton<IAuthService, AuthService>();

// Após app ser construído
app.UseAuthentication();
app.UseAuthorization();

// Mapear endpoints
app.MapAuthEndpoints();
app.MapDeviceEndpoints(); // Endpoints existentes, agora protegidos
```

**Mudanças Necessárias**:
1. Remover arquivo `BasicAuthenticationHandler.cs`
2. Remover registro de Autenticação Básica do Program.cs
3. Adicionar configuração de autenticação JWT Bearer
4. Adicionar registro de AuthService
5. Garantir que UseAuthentication() e UseAuthorization() sejam chamados na ordem correta

### 4. Atualizações de DeviceEndpoints

**Localização**: `api-business-rules/Api/Endpoints/DeviceIotEndpoints.cs`

**Mudanças**:
- Garantir que endpoints tenham atributo `[Authorize]` ou chamem `.RequireAuthorization()`
- Remover qualquer código específico de Autenticação Básica
- Endpoints usarão automaticamente autenticação JWT

```csharp
public static void MapDeviceEndpoints(this IEndpointRouteBuilder app)
{
    var group = app.MapGroup("/api/devices")
        .RequireAuthorization(); // Aplicar a todos os endpoints do grupo
    
    // Implementações de endpoints existentes permanecem inalteradas
}
```

## Modelos de Dados

### LoginRequest

```csharp
public record LoginRequest(string Username, string Password);
```

**Campos**:
- `Username`: O nome de usuário para autenticar (obrigatório, não-vazio)
- `Password`: A senha para autenticar (obrigatória, não-vazia)

### LoginResponse

```csharp
public record LoginResponse(string Token);
```

**Campos**:
- `Token`: A string do token JWT gerado

### Estrutura do Token JWT

O token JWT conterá:

**Header**:
```json
{
  "alg": "HS256",
  "typ": "JWT"
}
```

**Payload**:
```json
{
  "sub": "username",
  "name": "username",
  "exp": 1234567890,
  "iss": "api-business-rules",
  "aud": "api-business-rules-client"
}
```

**Claims**:
- `sub` (Subject): Nome de usuário
- `name` (Name): Nome de usuário (para User.Identity.Name)
- `exp` (Expiration): Timestamp Unix (tempo atual + 1 hora)
- `iss` (Issuer): Da configuração
- `aud` (Audience): Da configuração

### Schema de Configuração

**Adições ao appsettings.json**:

```json
{
  "Jwt": {
    "SecretKey": "sua-chave-secreta-minimo-32-caracteres",
    "Issuer": "api-business-rules",
    "Audience": "api-business-rules-client",
    "ExpirationHours": 1
  },
  "Authentication": {
    "Username": "admin",
    "Password": "admin123"
  }
}
```

## Propriedades de Corretude

*Uma propriedade é uma característica ou comportamento que deve ser verdadeiro em todas as execuções válidas de um sistema—essencialmente, uma declaração formal sobre o que o sistema deve fazer. Propriedades servem como ponte entre especificações legíveis por humanos e garantias de corretude verificáveis por máquina.*


### Propriedade 1: Credenciais válidas retornam tokens JWT válidos

*Para qualquer* requisição de login com credenciais correspondentes à configuração, o Auth_Endpoint deve retornar um status 200 OK com uma resposta contendo um token JWT válido que inclui a claim de nome de usuário, claim de expiração definida para 1 hora a partir de agora, claims de emissor e audiência da configuração, e é assinado com algoritmo HS256.

**Valida: Requisitos 1.1, 1.4, 1.5, 2.1, 2.2, 2.3, 2.4, 2.5, 6.2, 6.3**

### Propriedade 2: Credenciais inválidas são rejeitadas

*Para qualquer* requisição de login com credenciais que não correspondem à configuração, o Auth_Endpoint deve retornar um status 401 Unauthorized com uma mensagem de erro JSON.

**Valida: Requisitos 1.2**

### Propriedade 3: Tokens JWT válidos concedem acesso a endpoints protegidos

*Para qualquer* token JWT válido e qualquer endpoint protegido, quando o token é incluído no header Authorization com prefixo "Bearer", a requisição deve ser autenticada e não retornar um status 401 Unauthorized.

**Valida: Requisitos 3.1, 3.5, 4.1, 4.3, 7.4**

### Propriedade 4: Tokens inválidos ou ausentes negam acesso a endpoints protegidos

*Para qualquer* endpoint protegido (excluindo /api/auth/login), quando uma requisição é feita sem um token JWT válido (ausente, expirado ou assinatura inválida), a API deve retornar um status 401 Unauthorized.

**Valida: Requisitos 4.2**

### Propriedade 5: Endpoint de login aceita JSON e retorna JSON

*Para qualquer* requisição de login, o Auth_Endpoint deve aceitar payloads JSON com campos username e password, e retornar respostas JSON com um campo token (em caso de sucesso) ou um campo de mensagem de erro (em caso de falha) com códigos de status apropriados.

**Valida: Requisitos 7.1, 7.2, 7.5**

## Tratamento de Erros

### Erros de Autenticação

**Credenciais Inválidas**:
- **Status**: 401 Unauthorized
- **Resposta**: `{ "error": "Nome de usuário ou senha inválidos" }`
- **Gatilho**: Nome de usuário ou senha não corresponde à configuração

**Credenciais Faltando**:
- **Status**: 400 Bad Request
- **Resposta**: `{ "error": "Nome de usuário e senha são obrigatórios" }`
- **Gatilho**: Nome de usuário ou senha é nulo ou vazio na requisição

**Token Expirado**:
- **Status**: 401 Unauthorized
- **Resposta**: Tratado pelo middleware JWT (resposta padrão do ASP.NET Core)
- **Gatilho**: Tempo de expiração do token passou

**Assinatura de Token Inválida**:
- **Status**: 401 Unauthorized
- **Resposta**: Tratado pelo middleware JWT (resposta padrão do ASP.NET Core)
- **Gatilho**: Assinatura do token não corresponde ou token está malformado

**Header Authorization Faltando**:
- **Status**: 401 Unauthorized
- **Resposta**: Tratado pelo middleware JWT (resposta padrão do ASP.NET Core)
- **Gatilho**: Nenhum header Authorization em endpoint protegido

### Erros de Configuração

**Configuração JWT Faltando**:
- **Comportamento**: Aplicação falha ao iniciar
- **Mensagem de Erro**: Exceção clara indicando qual valor de configuração está faltando
- **Gatilho**: Configuração JWT obrigatória (SecretKey, Issuer, Audience) está faltando no appsettings.json

**Configuração de Credenciais Faltando**:
- **Comportamento**: Login sempre falha
- **Mensagem de Erro**: Aviso registrado na inicialização sobre credenciais faltando
- **Gatilho**: Authentication:Username ou Authentication:Password faltando no appsettings.json

### Estratégia de Tratamento de Erros

1. **Erros de Validação**: Retornar 400 Bad Request com mensagens de erro JSON descritivas
2. **Erros de Autenticação**: Retornar 401 Unauthorized com mensagens de erro JSON
3. **Erros de Configuração**: Falhar rapidamente na inicialização com mensagens de exceção claras
4. **Erros de Middleware**: Deixar o middleware JWT do ASP.NET Core tratar erros de validação de token com respostas padrão

## Estratégia de Testes

Esta implementação usará uma abordagem dupla de testes combinando testes unitários e testes baseados em propriedades para garantir cobertura abrangente.

### Testes Unitários

Testes unitários focarão em:

**Exemplos Específicos**:
- Login com credenciais exatas da configuração tem sucesso
- Endpoint de login é acessível sem autenticação
- Endpoints de dispositivos requerem autenticação após implementação JWT

**Casos Extremos**:
- Nome de usuário ou senha vazios retornam 400
- Nome de usuário ou senha nulos retornam 400
- Credenciais apenas com espaços em branco são rejeitadas

**Condições de Erro**:
- Token expirado retorna 401
- Assinatura de token adulterada retorna 401
- Header Authorization faltando retorna 401
- Token JWT malformado retorna 401
- Configuração JWT faltando impede inicialização

**Pontos de Integração**:
- Middleware JWT integra corretamente com autorização de endpoint
- AuthService lê corretamente de IConfiguration
- Geração e validação de token usam a mesma chave secreta

### Testes Baseados em Propriedades

Testes baseados em propriedades verificarão propriedades universais através de entradas aleatórias. Cada teste executará um mínimo de 100 iterações.

**Teste de Propriedade 1: Credenciais válidas retornam tokens JWT válidos**
- **Tag**: Feature: jwt-authentication, Property 1: Valid credentials return valid JWT tokens
- **Estratégia**: Gerar nomes de usuário aleatórios, criar requisições de login com credenciais válidas, verificar resposta contém JWT válido com claims corretas
- **Valida**: Corretude da geração de token através de todas as entradas válidas

**Teste de Propriedade 2: Credenciais inválidas são rejeitadas**
- **Tag**: Feature: jwt-authentication, Property 2: Invalid credentials are rejected
- **Estratégia**: Gerar credenciais inválidas aleatórias (não correspondendo à config), verificar que todas retornam 401
- **Valida**: Segurança de autenticação através de todas as entradas inválidas

**Teste de Propriedade 3: Tokens JWT válidos concedem acesso a endpoints protegidos**
- **Tag**: Feature: jwt-authentication, Property 3: Valid JWT tokens grant access to protected endpoints
- **Estratégia**: Gerar tokens válidos, fazer requisições a vários endpoints protegidos, verificar acesso concedido
- **Valida**: Corretude da validação de token através de todos os recursos protegidos

**Teste de Propriedade 4: Tokens inválidos ou ausentes negam acesso a endpoints protegidos**
- **Tag**: Feature: jwt-authentication, Property 4: Invalid or missing tokens deny access to protected endpoints
- **Estratégia**: Gerar vários tokens inválidos (expirados, assinatura errada, malformados), verificar que todos retornam 401
- **Valida**: Aplicação de segurança através de todas as tentativas de autenticação inválidas

**Teste de Propriedade 5: Endpoint de login aceita JSON e retorna JSON**
- **Tag**: Feature: jwt-authentication, Property 5: Login endpoint accepts JSON and returns JSON
- **Estratégia**: Gerar requisições de login aleatórias com várias combinações de username/password, verificar formato de requisição/resposta JSON
- **Valida**: Corretude do contrato da API através de todas as variações de requisição

### Ferramentas de Teste

- **Framework de Testes Unitários**: xUnit (padrão para .NET)
- **Biblioteca de Testes Baseados em Propriedades**: FsCheck (biblioteca PBT madura para .NET)
- **Testes HTTP**: Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory para testes de integração)
- **Testes JWT**: System.IdentityModel.Tokens.Jwt (para analisar e validar tokens em testes)

### Configuração de Testes

- Mínimo de 100 iterações por teste de propriedade
- Usar configuração de teste em memória (sem dependências externas)
- Cada teste deve ser isolado e não depender de outros testes
- Usar WebApplicationFactory para testes de integração com requisições HTTP reais
