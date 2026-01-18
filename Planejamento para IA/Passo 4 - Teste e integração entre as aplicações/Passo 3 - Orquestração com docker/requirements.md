# Documento de Requisitos

## Introdução

Este documento especifica os requisitos para orquestração Docker de três aplicações no workspace: api-iot-command (Python/FastAPI), api-business-rules (C#/.NET) e web-iot-management (Angular). A orquestração permitirá que todos os três serviços sejam executados juntos com um único comando, com rede adequada, descoberta de serviços e monitoramento de saúde.

## Glossário

- **Docker_Compose**: Uma ferramenta para definir e executar aplicações Docker multi-container usando um arquivo de configuração YAML
- **Service_Discovery**: O mecanismo pelo qual os serviços localizam e se comunicam entre si usando nomes DNS
- **Health_Check**: Um teste de diagnóstico que verifica se um serviço está em execução e respondendo corretamente
- **Multi_Stage_Build**: Um padrão de build Docker que usa múltiplas instruções FROM para criar imagens de produção otimizadas
- **Container_Network**: Uma rede isolada que permite que containers se comuniquem entre si
- **Python_API**: O serviço FastAPI api-iot-command que gerencia comandos de dispositivos IoT
- **DotNet_API**: O serviço .NET api-business-rules que gerencia lógica de negócios e autenticação
- **Angular_App**: A aplicação frontend Angular web-iot-management
- **Build_Context**: O diretório contendo arquivos necessários para construir uma imagem Docker
- **Environment_Variable**: Valores de configuração passados para containers em tempo de execução
- **Port_Mapping**: A vinculação de portas de container às portas da máquina host
- **Nginx**: Um servidor web usado para servir arquivos estáticos da aplicação Angular em produção

## Requisitos

### Requisito 1: Containerização da Aplicação Angular

**História de Usuário:** Como desenvolvedor, quero containerizar a aplicação Angular, para que ela possa ser executada consistentemente em qualquer ambiente junto com os serviços backend.

#### Critérios de Aceitação

1. O Docker_Compose DEVE criar um Dockerfile para o Angular_App usando um padrão de build multi-estágio
2. QUANDO construir a imagem do Angular_App, O Docker_Compose DEVE usar Node.js para o estágio de build e Nginx para o estágio de runtime
3. O Dockerfile do Angular_App DEVE construir o bundle Angular otimizado para produção
4. O Dockerfile do Angular_App DEVE servir arquivos estáticos através do Nginx na porta 4200
5. O Dockerfile do Angular_App DEVE configurar o Nginx para suportar roteamento Angular com fallback para index.html
6. O Dockerfile do Angular_App DEVE incluir um endpoint de verificação de saúde

### Requisito 2: Configuração Docker Compose no Nível Raiz

**História de Usuário:** Como desenvolvedor, quero um único docker-compose.yml na raiz do workspace, para que eu possa iniciar todos os três serviços com um comando.

#### Critérios de Aceitação

1. O Docker_Compose DEVE criar um arquivo docker-compose.yml na raiz do workspace
2. O Docker_Compose DEVE definir três serviços: python-api, dotnet-api e angular-app
3. QUANDO iniciar os serviços, O Docker_Compose DEVE usar o contexto de build correto para cada serviço
4. O serviço Python_API DEVE usar o contexto de build ./api-iot-command
5. O serviço DotNet_API DEVE usar o contexto de build ./api-business-rules com dockerfile ./api-business-rules/Api/Dockerfile
6. O serviço Angular_App DEVE usar o contexto de build ./web-iot-management
7. O Docker_Compose DEVE configurar dependências de serviço adequadas para garantir a ordem correta de inicialização

### Requisito 3: Configuração e Exposição de Portas

**História de Usuário:** Como desenvolvedor, quero que cada serviço seja executado em sua porta designada, para que não haja conflitos e possam ser acessados de forma previsível.

#### Critérios de Aceitação

1. O Python_API DEVE expor a porta 8000 e mapeá-la para a porta 8000 do host
2. O DotNet_API DEVE expor a porta 8080 e mapeá-la para a porta 5045 do host
3. O Angular_App DEVE expor a porta 4200 e mapeá-la para a porta 4200 do host
4. QUANDO todos os serviços estiverem em execução, O Docker_Compose DEVE garantir que não existam conflitos de porta

### Requisito 4: Rede e Descoberta de Serviços

**História de Usuário:** Como desenvolvedor, quero que os serviços se comuniquem usando nomes de serviço, para que possam se descobrir e chamar uns aos outros sem endereços IP fixos.

#### Critérios de Aceitação

1. O Docker_Compose DEVE criar uma rede bridge customizada para todos os serviços
2. QUANDO os serviços se comunicarem, A Container_Network DEVE resolver nomes de serviço para endereços IP de container
3. O Angular_App DEVE ser capaz de alcançar o DotNet_API usando o nome de serviço "dotnet-api"
4. O Angular_App DEVE ser capaz de alcançar o Python_API usando o nome de serviço "python-api"
5. O DotNet_API DEVE ser capaz de alcançar o Python_API usando o nome de serviço "python-api"

### Requisito 5: Configuração de Variáveis de Ambiente

**História de Usuário:** Como desenvolvedor, quero variáveis de ambiente configuradas adequadamente para cada serviço, para que possam se descobrir e comunicar entre si.

#### Critérios de Aceitação

1. O Python_API DEVE receber variáveis de ambiente do arquivo api-iot-command/.env
2. O DotNet_API DEVE receber variáveis de ambiente para URLs de API e configuração
3. O Angular_App DEVE receber variáveis de ambiente para endpoints de API backend
4. QUANDO o Angular_App precisar chamar o DotNet_API, A Environment_Variable deve fornecer a URL de serviço interna
5. QUANDO o DotNet_API precisar chamar o Python_API, A Environment_Variable deve fornecer a URL de serviço interna
6. O Docker_Compose DEVE suportar sobrescrita de variáveis de ambiente para diferentes cenários de implantação

### Requisito 6: Verificações de Saúde e Monitoramento

**História de Usuário:** Como desenvolvedor, quero verificações de saúde para todos os serviços, para que eu possa verificar se estão executando corretamente e detectar falhas precocemente.

#### Critérios de Aceitação

1. O Python_API DEVE implementar uma verificação de saúde usando seu endpoint /health existente
2. O DotNet_API DEVE implementar uma verificação de saúde usando um endpoint apropriado
3. O Angular_App DEVE implementar uma verificação de saúde que verifica se o Nginx está servindo conteúdo
4. QUANDO um serviço falhar em sua verificação de saúde, O Docker_Compose DEVE reportar o status não saudável
5. O Docker_Compose DEVE configurar intervalos, timeouts e contagens de retry apropriados para verificações de saúde

### Requisito 7: Limpeza de Configuração Existente

**História de Usuário:** Como desenvolvedor, quero que o docker-compose.yml standalone seja removido do api-iot-command, para que haja apenas uma configuração de orquestração para manter.

#### Critérios de Aceitação

1. O Docker_Compose DEVE remover o arquivo api-iot-command/docker-compose.yml
2. QUANDO o docker-compose.yml raiz for criado, O Docker_Compose DEVE preservar toda a funcionalidade do arquivo removido
3. O Docker_Compose DEVE manter a mesma configuração de variáveis de ambiente do arquivo removido

### Requisito 8: Documentação e Instruções de Uso

**História de Usuário:** Como desenvolvedor, quero documentação clara sobre como usar a orquestração Docker, para que eu possa rapidamente iniciar e gerenciar todos os serviços.

#### Critérios de Aceitação

1. O Docker_Compose DEVE criar ou atualizar um arquivo README.md na raiz do workspace com instruções de orquestração
2. QUANDO um desenvolvedor ler a documentação, O Docker_Compose DEVE explicar como iniciar todos os serviços com docker-compose up
3. O Docker_Compose DEVE documentar como parar serviços com docker-compose down
4. O Docker_Compose DEVE documentar como reconstruir serviços com docker-compose up --build
5. O Docker_Compose DEVE documentar como visualizar logs para todos os serviços ou serviços individuais
6. O Docker_Compose DEVE documentar os mapeamentos de porta e URLs de serviço
7. O Docker_Compose DEVE documentar quaisquer pré-requisitos como criar arquivos .env
8. O Docker_Compose DEVE documentar como verificar se todos os serviços estão saudáveis

### Requisito 9: Modos de Desenvolvimento e Produção

**História de Usuário:** Como desenvolvedor, quero suportar configurações de desenvolvimento e produção, para que eu possa usar a mesma orquestração para diferentes ambientes.

#### Critérios de Aceitação

1. O Docker_Compose DEVE suportar execução em modo de desenvolvimento com configurações apropriadas
2. O Docker_Compose DEVE suportar execução em modo de produção com configurações otimizadas
3. QUANDO executar em modo de desenvolvimento, O Docker_Compose DEVE habilitar hot-reloading onde aplicável
4. QUANDO executar em modo de produção, O Docker_Compose DEVE usar builds otimizados e limites de recursos

### Requisito 10: Gerenciamento de Recursos

**História de Usuário:** Como desenvolvedor, quero limites de recursos razoáveis configurados, para que os serviços não consumam recursos excessivos do sistema.

#### Critérios de Aceitação

1. O Docker_Compose DEVE configurar limites de CPU e memória para cada serviço
2. O Docker_Compose DEVE configurar reservas de CPU e memória para cada serviço
3. QUANDO os serviços estiverem em execução, A Container_Network DEVE aplicar os limites de recursos configurados
4. O Docker_Compose DEVE configurar políticas de reinicialização para recuperação automática de falhas
