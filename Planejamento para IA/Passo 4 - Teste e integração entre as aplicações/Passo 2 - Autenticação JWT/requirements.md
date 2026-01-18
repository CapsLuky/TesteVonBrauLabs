# Documento de Requisitos: Autenticação JWT

## Introdução

Este documento especifica os requisitos para implementar autenticação JWT (JSON Web Token) na API C# para substituir o mecanismo de Autenticação Básica existente. A implementação fornecerá um sistema de autenticação mínimo e seguro que valida credenciais da configuração e emite tokens JWT para acesso à API.

## Glossário

- **JWT_Service**: O serviço responsável por gerar e validar tokens JWT
- **Auth_Endpoint**: O endpoint da API que trata requisições de login e retorna tokens JWT
- **JWT_Middleware**: O middleware de autenticação que valida tokens JWT em endpoints protegidos
- **API**: A aplicação de API mínima C# .NET 10
- **Token**: Um JWT (JSON Web Token) usado para autenticação
- **Credentials**: Nome de usuário e senha armazenados em appsettings.json

## Requisitos

### Requisito 1: Autenticação de Usuário

**História de Usuário:** Como usuário, eu quero autenticar com nome de usuário e senha, para que eu possa receber um token JWT para acesso à API.

#### Critérios de Aceitação

1. QUANDO um usuário submete credenciais válidas ao endpoint de login, O Auth_Endpoint DEVE retornar um token JWT com status 200 OK
2. QUANDO um usuário submete credenciais inválidas ao endpoint de login, O Auth_Endpoint DEVE retornar status 401 Unauthorized com mensagem de erro
3. QUANDO um usuário submete uma requisição com credenciais faltando, O Auth_Endpoint DEVE retornar status 400 Bad Request
4. O Auth_Endpoint DEVE validar credenciais contra o nome de usuário e senha armazenados em appsettings.json
5. O JWT_Service DEVE gerar tokens com tempo de expiração de 1 hora

### Requisito 2: Geração de Token JWT

**História de Usuário:** Como sistema, eu quero gerar tokens JWT seguros, para que usuários autenticados possam acessar endpoints protegidos.

#### Critérios de Aceitação

1. QUANDO gerar um token JWT, O JWT_Service DEVE incluir o nome de usuário como uma claim
2. QUANDO gerar um token JWT, O JWT_Service DEVE assinar o token usando uma chave secreta do appsettings.json
3. QUANDO gerar um token JWT, O JWT_Service DEVE incluir um timestamp de expiração
4. O JWT_Service DEVE usar o algoritmo HS256 para assinatura do token
5. O token gerado DEVE estar em formato JWT válido (header.payload.signature)

### Requisito 3: Validação de Token JWT

**História de Usuário:** Como sistema, eu quero validar tokens JWT em endpoints protegidos, para que apenas usuários autenticados possam acessar recursos.

#### Critérios de Aceitação

1. QUANDO uma requisição inclui um token JWT válido no header Authorization, O JWT_Middleware DEVE autenticar a requisição
2. QUANDO uma requisição inclui um token JWT expirado, O JWT_Middleware DEVE retornar status 401 Unauthorized
3. QUANDO uma requisição inclui uma assinatura de token JWT inválida, O JWT_Middleware DEVE retornar status 401 Unauthorized
4. QUANDO uma requisição para um endpoint protegido não tem header Authorization, O JWT_Middleware DEVE retornar status 401 Unauthorized
5. O JWT_Middleware DEVE extrair o token do formato "Bearer {token}" no header Authorization

### Requisito 4: Acesso a Endpoints Protegidos

**História de Usuário:** Como usuário, eu quero acessar endpoints protegidos da API usando meu token JWT, para que eu possa realizar operações autorizadas.

#### Critérios de Aceitação

1. QUANDO um token JWT válido é fornecido, A API DEVE permitir acesso aos endpoints de dispositivos protegidos
2. QUANDO um token JWT inválido ou ausente é fornecido, A API DEVE negar acesso aos endpoints de dispositivos protegidos
3. A API DEVE manter a funcionalidade existente dos DeviceEndpoints após autenticação
4. A API DEVE aplicar autenticação JWT a todos os endpoints exceto o endpoint de login

### Requisito 5: Remoção de Autenticação Básica

**História de Usuário:** Como desenvolvedor, eu quero remover a Autenticação Básica, para que a API use apenas autenticação JWT.

#### Critérios de Aceitação

1. A API DEVE remover o BasicAuthenticationHandler do pipeline de autenticação
2. A API DEVE remover o registro do esquema de Autenticação Básica do Program.cs
3. A API DEVE configurar autenticação JWT Bearer como o esquema de autenticação padrão
4. QUANDO a API inicia, A API NÃO DEVE registrar ou usar Autenticação Básica

### Requisito 6: Gerenciamento de Configuração

**História de Usuário:** Como desenvolvedor, eu quero configurar as definições JWT em appsettings.json, para que parâmetros de autenticação possam ser gerenciados sem mudanças no código.

#### Critérios de Aceitação

1. A API DEVE ler a chave secreta JWT do appsettings.json
2. A API DEVE ler o emissor JWT do appsettings.json
3. A API DEVE ler a audiência JWT do appsettings.json
4. A API DEVE ler credenciais válidas (nome de usuário e senha) do appsettings.json
5. QUANDO a configuração JWT está faltando, A API DEVE falhar ao iniciar com uma mensagem de erro clara

### Requisito 7: Compatibilidade com Frontend

**História de Usuário:** Como desenvolvedor frontend, eu quero que a autenticação JWT funcione com o frontend Angular 20, para que usuários possam autenticar perfeitamente.

#### Critérios de Aceitação

1. O Auth_Endpoint DEVE aceitar requisições JSON com campos username e password
2. O Auth_Endpoint DEVE retornar respostas JSON com um campo token
3. O Auth_Endpoint DEVE suportar CORS para o frontend Angular
4. A API DEVE aceitar tokens JWT no header Authorization com prefixo "Bearer"
5. QUANDO a autenticação falha, A API DEVE retornar respostas de erro JSON com códigos de status apropriados
