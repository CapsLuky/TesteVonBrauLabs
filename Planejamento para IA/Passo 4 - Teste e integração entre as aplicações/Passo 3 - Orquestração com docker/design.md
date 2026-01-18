# Documento de Design: Orquestração Docker

## Visão Geral

Este design especifica uma solução de orquestração Docker Compose para três aplicações no workspace: um serviço Python FastAPI (api-iot-command), um serviço API .NET (api-business-rules) e um frontend Angular (web-iot-management). A solução permite que todos os serviços sejam executados juntos com um único comando, fornecendo rede adequada, descoberta de serviços, monitoramento de saúde e configuração de ambiente.

A orquestração segue as melhores práticas de Docker e containers:
- Builds multi-estágio para imagens de produção otimizadas
- Rede bridge customizada para comunicação serviço-a-serviço
- Verificações de saúde para monitoramento e recuperação automática
- Configuração baseada em ambiente para flexibilidade
- Limites de recursos para prevenir esgotamento de recursos
- Usuários não-root para segurança

## Arquitetura

### Arquitetura de Alto Nível

```
┌─────────────────────────────────────────────────────────────┐
│                    Docker Compose Network                    │
│                     (iot-network)                            │
│                                                              │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐ │
│  │  Angular App │    │  .NET API    │    │  Python API  │ │
│  │  (nginx)     │───▶│  (port 8080) │───▶│  (port 8000) │ │
│  │  (port 4200) │    │              │    │              │ │
│  └──────────────┘    └──────────────┘    └──────────────┘ │
│         │                    │                    │         │
└─────────┼────────────────────┼────────────────────┼─────────┘
          │                    │                    │
          ▼                    ▼                    ▼
     Host:4200            Host:5045            Host:8000
```

### Fluxo de Comunicação de Serviços

1. **Usuário → Angular App**: Navegador acessa aplicação Angular em localhost:4200
2. **Angular App → .NET API**: Frontend chama API de regras de negócio em http://dotnet-api:8080
3. **Angular App → Python API**: Frontend chama API de comandos de dispositivos em http://python-api:8000
4. **.NET API → Python API**: Serviço de regras de negócio chama comandos de dispositivos em http://python-api:8000

### Design de Rede

Todos os serviços executam em uma rede bridge customizada chamada `iot-network`. Isso fornece:
- Descoberta de serviços baseada em DNS (serviços podem referenciar uns aos outros por nome)
- Isolamento de rede de outras redes Docker
- Gerenciamento automático de endereços IP
- Comunicação container-a-container sem expor portas ao host

## Componentes e Interfaces

### Componente 1: Dockerfile da Aplicação Angular

**Localização**: `web-iot-management/Dockerfile`

**Propósito**: Cria um container pronto para produção para o frontend Angular usando um build multi-estágio.

**Estágios de Build**:

1. **Estágio de Build** (Node.js):
   - Imagem base: `node:20-alpine`
   - Instala dependências do package.json
   - Constrói bundle Angular de produção com `ng build`
   - Diretório de saída: `/app/dist/web-iot-management/browser`

2. **Estágio de Runtime** (Nginx):
   - Imagem base: `nginx:alpine`
   - Copia arquivos Angular construídos do estágio de build
   - Configura Nginx para roteamento Angular (suporte SPA)
   - Expõe porta 4200
   - Executa como usuário não-root

**Configuração Nginx**:
```nginx
server {
    listen 4200;
    server_name localhost;
    root /usr/share/nginx/html;
    index index.html;

    # Suporte a roteamento Angular - fallback para index.html
    location / {
        try_files $uri $uri/ /index.html;
    }

    # Endpoint de verificação de saúde
    location /health {
        access_log off;
        return 200 "healthy\n";
        add_header Content-Type text/plain;
    }

    # Cabeçalhos de segurança
    add_header X-Frame-Options "SAMEORIGIN" always;
    add_header X-Content-Type-Options "nosniff" always;
    add_header X-XSS-Protection "1; mode=block" always;
}
```

**Verificação de Saúde**: HTTP GET para endpoint `/health` retorna status 200

### Componente 2: Configuração Docker Compose Raiz

**Localização**: `docker-compose.yml` (raiz do workspace)

**Propósito**: Orquestra todos os três serviços com configuração adequada, rede e dependências.

**Definições de Serviço**:

1. **python-api**:
   - Contexto de build: `./api-iot-command`
   - Dockerfile: `./api-iot-command/Dockerfile` (existente)
   - Nome do container: `iot-python-api`
   - Portas: `8000:8000`
   - Ambiente: De `api-iot-command/.env`
   - Verificação de saúde: HTTP GET para `http://localhost:8000/health`
   - Política de reinicialização: `unless-stopped`
   - Limites de recursos: 1 CPU, 512MB memória

2. **dotnet-api**:
   - Contexto de build: `./api-business-rules`
   - Dockerfile: `./api-business-rules/Api/Dockerfile` (existente)
   - Nome do container: `iot-dotnet-api`
   - Portas: `5045:8080` (mapeia host 5045 para container 8080)
   - Variáveis de ambiente:
     - `ASPNETCORE_ENVIRONMENT=Development`
     - `ASPNETCORE_URLS=http://+:8080`
     - `PythonApiUrl=http://python-api:8000`
   - Verificação de saúde: HTTP GET para `http://localhost:8080/health`
   - Depende de: `python-api`
   - Política de reinicialização: `unless-stopped`
   - Limites de recursos: 1 CPU, 512MB memória

3. **angular-app**:
   - Contexto de build: `./web-iot-management`
   - Dockerfile: `./web-iot-management/Dockerfile` (novo)
   - Nome do container: `iot-angular-app`
   - Portas: `4200:4200`
   - Variáveis de ambiente:
     - `API_URL=http://dotnet-api:8080/api`
     - `DEVICE_API_URL=http://python-api:8000`
   - Verificação de saúde: HTTP GET para `http://localhost:4200/health`
   - Depende de: `dotnet-api`, `python-api`
   - Política de reinicialização: `unless-stopped`
   - Limites de recursos: 0.5 CPU, 256MB memória

**Configuração de Rede**:
```yaml
networks:
  iot-network:
    driver: bridge
    name: iot-network
```

Todos os serviços se conectam a esta rede, habilitando descoberta de serviços por nome.

### Componente 3: Estratégia de Configuração de Ambiente

**Desafio**: Angular é uma aplicação estática construída em tempo de compilação, então variáveis de ambiente não podem ser injetadas em tempo de execução como serviços backend.

**Solução**: Usar Nginx com substituição de variáveis de ambiente na inicialização do container.

**Implementação**:

1. Criar `env.template.js` na aplicação Angular:
```javascript
window.ENV = {
  apiUrl: '${API_URL}',
  deviceApiUrl: '${DEVICE_API_URL}'
};
```

2. Modificar Dockerfile Angular para:
   - Copiar `env.template.js` para diretório html do nginx
   - Criar script de inicialização que substitui variáveis de ambiente
   - Usar `envsubst` para substituir `${API_URL}` com valores reais em tempo de execução

3. Atualizar aplicação Angular para ler de `window.ENV`:
```typescript
export const environment = {
  production: true,
  apiUrl: (window as any).ENV?.apiUrl || 'http://localhost:5045/api',
  deviceApiUrl: (window as any).ENV?.deviceApiUrl || 'http://localhost:8000'
};
```

**Abordagem Alternativa** (Mais Simples): Como a aplicação Angular executa no navegador (não no container), ela precisa acessar APIs via máquina host. Portanto:
- Arquivos de ambiente Angular devem usar `http://localhost:5045/api` para API .NET
- Arquivos de ambiente Angular devem usar `http://localhost:8000` para API Python
- Não é necessária substituição de variáveis de ambiente em tempo de execução
- A configuração docker-compose gerencia comunicação serviço-a-serviço interna

### Componente 4: Implementação de Verificação de Saúde

**API Python** (Existente):
- Endpoint: `/health`
- Retorna: `{"status": "healthy"}`
- Já implementado em api-iot-command

**API DotNet** (A ser adicionado):
- Endpoint: `/health`
- Retorna: `200 OK` com status de saúde simples
- Precisa ser adicionado a api-business-rules

**Angular App** (Nginx):
- Endpoint: `/health`
- Retorna: `200 OK` com texto "healthy"
- Configurado em nginx.conf

**Configuração de Verificação de Saúde Docker Compose**:
```yaml
healthcheck:
  test: ["CMD", "curl", "-f", "http://localhost:PORT/health"]
  interval: 30s
  timeout: 10s
  start_period: 40s
  retries: 3
```

### Componente 5: Documentação

**Localização**: `README.md` (raiz do workspace) ou `DOCKER_ORCHESTRATION.md`

**Estrutura de Conteúdo**:

1. **Pré-requisitos**:
   - Docker e Docker Compose instalados
   - Criar arquivo `.env` em `api-iot-command` a partir de `.env.example`

2. **Início Rápido**:
   ```bash
   # Iniciar todos os serviços
   docker-compose up -d

   # Visualizar logs
   docker-compose logs -f

   # Parar todos os serviços
   docker-compose down
   ```

3. **URLs de Serviço**:
   - Angular App: http://localhost:4200
   - .NET API: http://localhost:5045
   - Python API: http://localhost:8000

4. **Comandos de Desenvolvimento**:
   ```bash
   # Reconstruir e reiniciar
   docker-compose up -d --build

   # Visualizar logs de serviço específico
   docker-compose logs -f angular-app

   # Verificar saúde do serviço
   docker-compose ps

   # Parar e remover volumes
   docker-compose down -v
   ```

5. **Solução de Problemas**:
   - Verificar saúde do serviço: `docker-compose ps`
   - Visualizar logs do serviço: `docker-compose logs [service-name]`
   - Reiniciar serviço específico: `docker-compose restart [service-name]`
   - Reconstruir serviço específico: `docker-compose up -d --build [service-name]`

## Modelos de Dados

### Configuração de Serviço Docker Compose

```yaml
Service:
  container_name: string          # Nome único do container
  build:
    context: string               # Caminho para contexto de build
    dockerfile: string            # Caminho para Dockerfile (opcional)
  image: string                   # Nome e tag da imagem
  ports:
    - "host:container"            # Mapeamentos de porta
  environment:                    # Variáveis de ambiente
    KEY: value
  env_file:                       # Caminhos de arquivo de ambiente
    - path/to/.env
  healthcheck:
    test: [command]               # Comando de verificação de saúde
    interval: duration            # Tempo entre verificações
    timeout: duration             # Tempo máximo para verificação
    start_period: duration        # Período de graça na inicialização
    retries: number               # Tentativas antes de não saudável
  depends_on:                     # Dependências de serviço
    - service-name
  restart: policy                 # Política de reinicialização
  deploy:
    resources:
      limits:
        cpus: string              # Limite de CPU
        memory: string            # Limite de memória
      reservations:
        cpus: string              # Reserva de CPU
        memory: string            # Reserva de memória
  networks:                       # Redes para participar
    - network-name
```

### Modelo de Configuração Nginx

```nginx
Server:
  listen: port                    # Porta para escutar
  server_name: hostname           # Nome do servidor
  root: path                      # Raiz do documento
  index: filename                 # Arquivo índice
  
  Location:
    path: string                  # Padrão de caminho URL
    try_files: [paths]            # Ordem de resolução de arquivo
    return: status message        # Resposta direta
    add_header: name value        # Cabeçalhos de resposta
```

### Modelo de Variável de Ambiente

```typescript
EnvironmentConfig:
  // API Python
  SERVICE_NAME: string
  SERVICE_VERSION: string
  USE_MOCK: boolean
  TCP_TIMEOUT: number
  RATE_LIMIT: string
  LOG_LEVEL: string
  LOG_FORMAT: string
  HOST: string
  PORT: number

  // API .NET
  ASPNETCORE_ENVIRONMENT: string
  ASPNETCORE_URLS: string
  PythonApiUrl: string

  // Angular App (lado do navegador)
  apiUrl: string
  deviceApiUrl: string
```


## Propriedades de Corretude

Uma propriedade é uma característica ou comportamento que deve ser verdadeiro em todas as execuções válidas de um sistema—essencialmente, uma declaração formal sobre o que o sistema deve fazer. Propriedades servem como ponte entre especificações legíveis por humanos e garantias de corretude verificáveis por máquina.

Para este recurso de orquestração Docker, a maioria das propriedades de corretude são propriedades de validação de configuração—elas verificam se os arquivos de configuração contêm a estrutura e valores corretos. Como isso é infraestrutura como código em vez de código algorítmico, focamos em verificar se as configurações geradas atendem aos requisitos.

### Propriedade 1: Estrutura Multi-Estágio do Dockerfile Angular

*Para qualquer* Dockerfile Angular criado por esta orquestração, ele deve conter exatamente dois estágios de build: um estágio de build Node.js e um estágio de runtime Nginx, com o estágio de runtime copiando artefatos do estágio de build.

**Valida: Requisitos 1.1, 1.2**

### Propriedade 2: Definições de Serviço Docker Compose

*Para qualquer* arquivo docker-compose.yml criado na raiz do workspace, ele deve definir exatamente três serviços com os nomes "python-api", "dotnet-api" e "angular-app", cada um com o caminho de contexto de build correto.

**Valida: Requisitos 2.1, 2.2, 2.3**

### Propriedade 3: Configuração de Mapeamento de Portas

*Para qualquer* serviço definido no docker-compose.yml, os mapeamentos de porta devem corresponder à especificação: python-api mapeia 8000:8000, dotnet-api mapeia 5045:8080 e angular-app mapeia 4200:4200, sem portas de host duplicadas.

**Valida: Requisitos 3.1, 3.2, 3.3, 3.4**

### Propriedade 4: Conectividade de Rede de Serviços

*Para qualquer* par de serviços que precisam se comunicar (angular-app para dotnet-api, angular-app para python-api, dotnet-api para python-api), o docker-compose.yml deve configurá-los na mesma rede bridge customizada para habilitar descoberta de serviços baseada em DNS.

**Valida: Requisitos 4.1, 4.2, 4.3, 4.4, 4.5**

### Propriedade 5: Configuração de Variáveis de Ambiente

*Para qualquer* serviço no docker-compose.yml que requer variáveis de ambiente, a configuração deve incluir uma referência env_file ou variáveis de ambiente explícitas com as URLs de serviço corretas para comunicação inter-serviços.

**Valida: Requisitos 5.1, 5.2, 5.3, 5.4, 5.5**

### Propriedade 6: Configuração de Verificação de Saúde

*Para qualquer* serviço no docker-compose.yml, ele deve ter uma configuração healthcheck com valores apropriados de comando de teste, intervalo, timeout, start_period e retries.

**Valida: Requisitos 6.1, 6.2, 6.3, 6.5**

### Propriedade 7: Configuração de Limites de Recursos

*Para qualquer* serviço no docker-compose.yml, ele deve ter configuração deploy.resources com limites e reservas para CPU e memória.

**Valida: Requisitos 10.1, 10.2, 10.4**

### Propriedade 8: Completude da Documentação

*Para qualquer* arquivo README ou documentação criado para orquestração Docker, ele deve conter todas as seções necessárias: pré-requisitos, comandos de início rápido (up, down, build), URLs de serviço, comandos de desenvolvimento e etapas de solução de problemas.

**Valida: Requisitos 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7, 8.8**

## Tratamento de Erros

### Erros de Build

**Cenário**: Build Docker falha para qualquer serviço

**Tratamento**:
- Docker irá exibir mensagens de erro detalhadas mostrando qual camada falhou
- Problemas comuns: dependências faltando, caminhos de arquivo incorretos, erros de sintaxe em Dockerfiles
- Resolução: Verificar sintaxe do Dockerfile, verificar caminhos de arquivo, garantir que todas as dependências estejam disponíveis

### Erros de Rede

**Cenário**: Serviços não conseguem se comunicar entre si

**Tratamento**:
- Verificar se todos os serviços estão na mesma rede
- Verificar se os nomes de serviço correspondem às definições do docker-compose.yml
- Usar `docker-compose logs [service-name]` para verificar erros de conexão
- Verificar se as variáveis de ambiente contêm URLs de serviço corretas

### Conflitos de Porta

**Cenário**: Portas do host já estão em uso

**Tratamento**:
- Docker Compose falhará ao iniciar com erro "port already allocated"
- Resolução: Parar serviços conflitantes ou alterar mapeamentos de porta no docker-compose.yml
- Usar `docker ps` para ver o que está usando as portas

### Falhas de Verificação de Saúde

**Cenário**: Serviço falha nas verificações de saúde e é marcado como não saudável

**Tratamento**:
- Docker tentará novamente com base na configuração healthcheck
- Após tentativas máximas, serviço é marcado como não saudável mas continua executando
- Usar `docker-compose ps` para ver status de saúde
- Usar `docker-compose logs [service-name]` para diagnosticar problemas
- Causas comuns: serviço não totalmente iniciado, endpoint de verificação de saúde incorreto, problemas de rede

### Esgotamento de Recursos

**Cenário**: Serviço excede limites de recursos configurados

**Tratamento**:
- Docker aplicará limites e pode matar o container se o limite de memória for excedido
- Limites de CPU irão estrangular o serviço
- Resolução: Ajustar limites de recursos no docker-compose.yml ou otimizar uso de recursos do serviço

### Arquivos de Ambiente Faltando

**Cenário**: Arquivo .env necessário não existe

**Tratamento**:
- Docker Compose falhará ao iniciar com erro "file not found"
- Resolução: Copiar .env.example para .env e configurar valores
- Documentar este pré-requisito claramente no README

## Estratégia de Testes

### Testes Unitários

Como este recurso envolve principalmente criar arquivos de configuração (Dockerfiles, docker-compose.yml, nginx.conf), testes unitários tradicionais não são aplicáveis. Em vez disso, usamos testes de validação de configuração.

**Testes de Validação de Configuração**:

1. **Validação de Sintaxe Dockerfile**:
   - Usar `docker build --dry-run` ou linters de Dockerfile (hadolint)
   - Verificar estrutura de build multi-estágio
   - Verificar melhores práticas de segurança (usuário não-root, imagens base mínimas)

2. **Validação Docker Compose**:
   - Usar `docker-compose config` para validar sintaxe YAML
   - Analisar YAML e verificar definições de serviço
   - Verificar campos obrigatórios (contexto de build, portas, redes, verificações de saúde)

3. **Validação de Configuração Nginx**:
   - Usar `nginx -t` para testar sintaxe de configuração
   - Verificar configuração de roteamento Angular (diretiva try_files)
   - Verificar configuração de endpoint de saúde

**Exemplos de Casos de Teste**:

```typescript
describe('Configuração Docker Compose', () => {
  it('deve definir três serviços', () => {
    const config = parseDockerCompose('docker-compose.yml');
    expect(config.services).toHaveProperty('python-api');
    expect(config.services).toHaveProperty('dotnet-api');
    expect(config.services).toHaveProperty('angular-app');
  });

  it('deve configurar mapeamentos de porta corretos', () => {
    const config = parseDockerCompose('docker-compose.yml');
    expect(config.services['python-api'].ports).toContain('8000:8000');
    expect(config.services['dotnet-api'].ports).toContain('5045:8080');
    expect(config.services['angular-app'].ports).toContain('4200:4200');
  });

  it('deve configurar rede customizada para todos os serviços', () => {
    const config = parseDockerCompose('docker-compose.yml');
    expect(config.networks).toHaveProperty('iot-network');
    expect(config.services['python-api'].networks).toContain('iot-network');
    expect(config.services['dotnet-api'].networks).toContain('iot-network');
    expect(config.services['angular-app'].networks).toContain('iot-network');
  });
});
```

### Testes de Integração

Testes de integração verificam se a orquestração Docker funciona de ponta a ponta executando realmente os containers.

**Cenários de Teste**:

1. **Teste de Inicialização de Serviço**:
   - Executar `docker-compose up -d`
   - Verificar se todos os três serviços iniciam com sucesso
   - Verificar status de saúde com `docker-compose ps`
   - Verificar se todos os serviços estão "healthy"

2. **Teste de Comunicação de Serviço**:
   - Iniciar todos os serviços
   - Fazer requisição HTTP do host para aplicação Angular (http://localhost:4200)
   - Fazer requisição HTTP do host para API .NET (http://localhost:5045/health)
   - Fazer requisição HTTP do host para API Python (http://localhost:8000/health)
   - Verificar se todas as requisições têm sucesso

3. **Teste de Comunicação Inter-Serviços**:
   - Iniciar todos os serviços
   - Executar comando dentro do container dotnet-api para fazer curl python-api
   - Verificar se resolução DNS funciona (nome de serviço resolve para IP)
   - Verificar se requisição HTTP tem sucesso

4. **Teste de Verificação de Saúde**:
   - Iniciar todos os serviços
   - Aguardar execução das verificações de saúde
   - Verificar se todos os serviços reportam status saudável
   - Parar um serviço e verificar se é marcado como não saudável

5. **Teste de Variável de Ambiente**:
   - Iniciar todos os serviços
   - Verificar variáveis de ambiente dentro dos containers
   - Verificar se API Python tem variáveis do arquivo .env
   - Verificar se API .NET tem PythonApiUrl configurado
   - Verificar se aplicação Angular pode alcançar ambas as APIs

**Exemplo de Teste de Integração**:

```bash
#!/bin/bash
# integration-test.sh

echo "Iniciando serviços..."
docker-compose up -d

echo "Aguardando serviços ficarem saudáveis..."
sleep 30

echo "Verificando saúde dos serviços..."
docker-compose ps | grep "healthy" | wc -l | grep 3 || exit 1

echo "Testando API Python..."
curl -f http://localhost:8000/health || exit 1

echo "Testando API .NET..."
curl -f http://localhost:5045/health || exit 1

echo "Testando Angular App..."
curl -f http://localhost:4200/health || exit 1

echo "Testando comunicação inter-serviços..."
docker-compose exec -T dotnet-api curl -f http://python-api:8000/health || exit 1

echo "Todos os testes passaram!"
docker-compose down
```

### Testes Baseados em Propriedades

Testes baseados em propriedades não são diretamente aplicáveis a este recurso de configuração de infraestrutura, pois não estamos testando comportamento algorítmico com entradas aleatórias. No entanto, podemos aplicar pensamento baseado em propriedades à validação de configuração:

**Testes de Propriedade de Configuração**:

1. **Propriedade de Unicidade de Porta**:
   - *Para qualquer* configuração docker-compose.yml, todos os mapeamentos de porta do host devem ser únicos (nenhum dois serviços mapeiam para a mesma porta do host)

2. **Propriedade de Consistência de Rede**:
   - *Para qualquer* serviço que depende de outro serviço, ambos os serviços devem estar na mesma rede

3. **Propriedade de Completude de Verificação de Saúde**:
   - *Para qualquer* definição de serviço, se um healthcheck está presente, ele deve ter todos os campos obrigatórios (test, interval, timeout, retries)

Essas propriedades podem ser testadas analisando o docker-compose.yml e validando a estrutura programaticamente.

### Lista de Verificação de Testes Manuais

Após implementar a orquestração Docker, realizar estes testes manuais:

- [ ] Clonar repositório para diretório novo
- [ ] Criar arquivo .env a partir de .env.example
- [ ] Executar `docker-compose up -d`
- [ ] Verificar se todos os serviços iniciam sem erros
- [ ] Verificar `docker-compose ps` mostra todos os serviços saudáveis
- [ ] Acessar aplicação Angular em http://localhost:4200
- [ ] Verificar se aplicação Angular carrega corretamente
- [ ] Testar funcionalidade de login (chama API .NET)
- [ ] Testar gerenciamento de dispositivos (chama ambas as APIs)
- [ ] Verificar logs com `docker-compose logs -f`
- [ ] Parar serviços com `docker-compose down`
- [ ] Reconstruir com `docker-compose up -d --build`
- [ ] Verificar se reconstrução funciona corretamente
- [ ] Testar em diferentes sistemas operacionais (Windows, macOS, Linux)

### Ferramentas de Teste

- **Docker Compose**: Validação integrada com `docker-compose config`
- **Hadolint**: Linter de Dockerfile para melhores práticas
- **Analisadores YAML**: Para validação programática (PyYAML, js-yaml)
- **curl**: Para testes de endpoint HTTP
- **docker-compose ps**: Para verificação de status de saúde
- **docker-compose logs**: Para depuração e verificação
