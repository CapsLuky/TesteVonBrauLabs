# Plano de Implementação: Autenticação JWT

## Visão Geral

Este plano de implementação converte o sistema de Autenticação Básica existente para autenticação JWT Bearer na API mínima C# .NET 10. A abordagem segue uma estratégia incremental: primeiro configurando a infraestrutura JWT, depois implementando serviços de autenticação, criando endpoints de login e, finalmente, removendo o antigo sistema de Autenticação Básica. Cada etapa se baseia na anterior e inclui testes para validar a corretude desde cedo.

## Tarefas

- [x] 1. Configurar dependências e configuração JWT
  - Adicionar pacotes NuGet necessários: Microsoft.AspNetCore.Authentication.JwtBearer, System.IdentityModel.Tokens.Jwt
  - Adicionar seção de configuração JWT ao appsettings.json (SecretKey, Issuer, Audience, ExpirationHours)
  - Adicionar seção de configuração Authentication ao appsettings.json (Username, Password)
  - _Requisitos: 6.1, 6.2, 6.3, 6.4_

- [ ] 2. Implementar AuthService para geração e validação de token
  - [x] 2.1 Criar interface IAuthService e implementação AuthService
    - Criar Api/Services/AuthService.cs com interface IAuthService
    - Implementar método GenerateToken que cria JWT com claim de nome de usuário, expiração, emissor, audiência e assinatura HS256
    - Implementar método ValidateCredentials que verifica contra credenciais do appsettings.json
    - _Requisitos: 1.4, 1.5, 2.1, 2.2, 2.3, 2.4, 2.5_

  - [ ]* 2.2 Escrever teste de propriedade para geração de token
    - **Propriedade 1: Credenciais válidas retornam tokens JWT válidos**
    - **Valida: Requisitos 1.1, 1.4, 1.5, 2.1, 2.2, 2.3, 2.4, 2.5, 6.2, 6.3**

  - [ ]* 2.3 Escrever testes unitários para AuthService
    - Testar que GenerateToken cria formato JWT válido
    - Testar que ValidateCredentials com credenciais corretas retorna true
    - Testar que ValidateCredentials com credenciais incorretas retorna false
    - Testar que token contém claims corretas (nome de usuário, expiração, emissor, audiência)
    - _Requisitos: 1.4, 1.5, 2.1, 2.2, 2.3, 2.4, 2.5_

- [ ] 3. Criar endpoints de autenticação
  - [x] 3.1 Criar AuthEndpoints com endpoint de login
    - Criar Api/Endpoints/AuthEndpoints.cs
    - Implementar método de extensão MapAuthEndpoints
    - Criar endpoint POST /api/auth/login que aceita LoginRequest (username, password)
    - Retornar LoginResponse com token JWT em caso de sucesso (200 OK)
    - Retornar 401 Unauthorized para credenciais inválidas
    - Retornar 400 Bad Request para credenciais faltando/vazias
    - Marcar endpoint com AllowAnonymous
    - _Requisitos: 1.1, 1.2, 1.3, 7.1, 7.2, 7.5_

  - [ ]* 3.2 Escrever teste de propriedade para rejeição de credenciais inválidas
    - **Propriedade 2: Credenciais inválidas são rejeitadas**
    - **Valida: Requisitos 1.2**

  - [ ]* 3.3 Escrever testes unitários para endpoint de login
    - Testar que login com credenciais válidas retorna 200 e token
    - Testar que login com credenciais inválidas retorna 401
    - Testar que login com nome de usuário vazio retorna 400
    - Testar que login com senha vazia retorna 400
    - Testar que login com credenciais nulas retorna 400
    - Testar que resposta é JSON válido com campo token
    - _Requisitos: 1.1, 1.2, 1.3, 7.1, 7.2_

- [x] 4. Checkpoint - Garantir que endpoint de login funciona
  - Garantir que todos os testes passam, perguntar ao usuário se surgirem dúvidas.

- [ ] 5. Configurar middleware de autenticação JWT
  - [x] 5.1 Atualizar Program.cs para configurar autenticação JWT Bearer
    - Adicionar AddAuthentication com JwtBearerDefaults.AuthenticationScheme
    - Configurar TokenValidationParameters (ValidateIssuer, ValidateAudience, ValidateLifetime, ValidateIssuerSigningKey)
    - Definir ValidIssuer, ValidAudience e IssuerSigningKey da configuração
    - Adicionar AddAuthorization
    - Registrar IAuthService como singleton
    - Adicionar middleware UseAuthentication e UseAuthorization (na ordem correta)
    - Mapear AuthEndpoints
    - _Requisitos: 3.1, 3.2, 3.3, 3.4, 3.5, 5.3, 6.1, 6.2, 6.3_

  - [ ]* 5.2 Escrever teste de propriedade para acesso com token válido
    - **Propriedade 3: Tokens JWT válidos concedem acesso a endpoints protegidos**
    - **Valida: Requisitos 3.1, 3.5, 4.1, 4.3, 7.4**

  - [ ]* 5.3 Escrever teste de propriedade para negação de token inválido
    - **Propriedade 4: Tokens inválidos ou ausentes negam acesso a endpoints protegidos**
    - **Valida: Requisitos 4.2**

  - [ ]* 5.4 Escrever testes unitários para middleware JWT
    - Testar que requisição com token válido no header Authorization tem sucesso
    - Testar que requisição com token expirado retorna 401
    - Testar que requisição com assinatura inválida retorna 401
    - Testar que requisição com header Authorization faltando retorna 401
    - Testar que requisição com token malformado retorna 401
    - Testar extração de token do formato "Bearer {token}"
    - _Requisitos: 3.1, 3.2, 3.3, 3.4, 3.5_

- [ ] 6. Atualizar DeviceEndpoints para usar autenticação JWT
  - [x] 6.1 Adicionar RequireAuthorization aos DeviceEndpoints
    - Atualizar Api/Endpoints/DeviceIotEndpoints.cs
    - Adicionar .RequireAuthorization() ao grupo de endpoints
    - Verificar que funcionalidade existente dos endpoints permanece inalterada
    - _Requisitos: 4.1, 4.2, 4.3, 4.4_

  - [ ]* 6.2 Escrever testes de integração para endpoints protegidos
    - Testar que endpoints de dispositivos com token JWT válido têm sucesso
    - Testar que endpoints de dispositivos sem token retornam 401
    - Testar que endpoints de dispositivos com token inválido retornam 401
    - Testar que endpoint de login funciona sem autenticação
    - _Requisitos: 4.1, 4.2, 4.3, 4.4_

- [ ] 7. Remover Autenticação Básica
  - [x] 7.1 Remover BasicAuthenticationHandler e configuração de Autenticação Básica
    - Deletar arquivo Api/Authentication/BasicAuthenticationHandler.cs
    - Remover qualquer registro de esquema de Autenticação Básica do Program.cs
    - Remover quaisquer declarações using relacionadas à Autenticação Básica
    - _Requisitos: 5.1, 5.2, 5.4_

  - [ ]* 7.2 Escrever teste unitário para verificar que Autenticação Básica não é aceita
    - Testar que header de Autenticação Básica não é aceito
    - Testar que apenas autenticação JWT Bearer funciona
    - _Requisitos: 5.4_

- [ ] 8. Adicionar configuração CORS para frontend Angular
  - [x] 8.1 Configurar CORS no Program.cs
    - Adicionar política CORS que permite origem do frontend Angular
    - Permitir header Authorization e credenciais
    - Adicionar middleware UseCors antes de UseAuthentication
    - _Requisitos: 7.3_

  - [ ]* 8.2 Escrever teste de propriedade para formato de requisição/resposta JSON
    - **Propriedade 5: Endpoint de login aceita JSON e retorna JSON**
    - **Valida: Requisitos 7.1, 7.2, 7.5**

- [x] 9. Checkpoint final - Garantir que todos os testes passam e integração funciona
  - Garantir que todos os testes passam, perguntar ao usuário se surgirem dúvidas.

## Notas

- Tarefas marcadas com `*` são opcionais e podem ser puladas para um MVP mais rápido
- Cada tarefa referencia requisitos específicos para rastreabilidade
- Checkpoints garantem validação incremental
- Testes de propriedade validam propriedades de corretude universais
- Testes unitários validam exemplos específicos e casos extremos
- A implementação segue uma abordagem de construção: infraestrutura → serviços → endpoints → integração → limpeza
