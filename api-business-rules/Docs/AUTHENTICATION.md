# Autenticação na API

## Como usar no Swagger UI

**IMPORTANTE**: No .NET 10, o Swagger UI não mostra automaticamente o botão "Authorize" com a configuração padrão do OpenAPI. 

### Opção 1: Usar o Scalar UI (Recomendado)

O Scalar UI já está configurado no projeto e suporta autenticação Basic Auth automaticamente:

1. Inicie a aplicação em modo desenvolvimento
2. Acesse o Scalar UI em `http://localhost:<porta>/scalar/v1`
3. Clique em qualquer endpoint que requer autenticação
4. O Scalar detectará automaticamente que precisa de autenticação
5. Digite as credenciais:
   - **Username**: `admin`
   - **Password**: `admin123`
6. Faça a requisição

### Opção 2: Usar ferramentas externas (Postman, Insomnia, curl)

#### Postman/Insomnia:
1. Crie uma nova requisição GET para `http://localhost:<porta>/api/device`
2. Na aba "Authorization", selecione "Basic Auth"
3. Digite:
   - Username: `admin`
   - Password: `admin123`
4. Envie a requisição

#### curl:
```bash
curl -X GET "http://localhost:5000/api/device" -u admin:admin123
```

Ou com o header explícito:
```bash
curl -X GET "http://localhost:5000/api/device" \
  -H "Authorization: Basic YWRtaW46YWRtaW4xMjM="
```

### Opção 3: Swagger UI com extensão de navegador

Se preferir usar o Swagger UI tradicional:
1. Acesse `http://localhost:<porta>/swagger`
2. Use uma extensão de navegador como "ModHeader" para adicionar o header:
   - Header: `Authorization`
   - Value: `Basic YWRtaW46YWRtaW4xMjM=`

## Credenciais de Desenvolvimento

As credenciais estão configuradas em `appsettings.Development.json`:
- Username: `admin`
- Password: `admin123`

## Como funciona a autenticação

O projeto usa **Basic Authentication** implementada através do `BasicAuthenticationHandler`:
- Todas as requisições para `/api/device/*` requerem autenticação
- O header `Authorization: Basic <base64(username:password)>` deve ser enviado
- As credenciais são validadas contra os valores no `appsettings.json`

## Produção

⚠️ **IMPORTANTE**: Em produção, você deve:
1. Usar senhas fortes e armazená-las de forma segura (Azure Key Vault, AWS Secrets Manager, etc.)
2. Considerar usar OAuth2/JWT em vez de Basic Auth
3. Sempre usar HTTPS
4. Implementar rate limiting e proteção contra brute force
5. Validar credenciais contra um banco de dados ou serviço de identidade real

## Alterando as credenciais

Edite o arquivo `appsettings.json` ou `appsettings.Development.json`:

```json
{
  "Authentication": {
    "Username": "seu-usuario",
    "Password": "sua-senha-forte"
  }
}
```

## Testando sem autenticação (desenvolvimento)

Se quiser desabilitar temporariamente a autenticação para testes, comente a linha `.RequireAuthorization()` em `Api/Endpoints/DeviceIotEndpoints.cs`:

```csharp
var devices = endpoints.MapGroup("/api/device")
    .WithTags("Devices")
    .WithOpenApi();
    // .RequireAuthorization(); // Comentado para testes
```

