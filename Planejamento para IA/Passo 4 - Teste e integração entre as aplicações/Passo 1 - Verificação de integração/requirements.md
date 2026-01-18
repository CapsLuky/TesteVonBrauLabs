# Documento de Requisitos - Verificação de Integração

## Introdução

Este documento especifica os requisitos para garantir a integração completa e funcional entre os três componentes do ecossistema IoT para agricultura de precisão:

1. **Frontend Angular 20** (web-iot-management) - Interface web na porta 4200
2. **API C# .NET 10** (api-business-rules) - Backend de negócios na porta 5045
3. **API Python FastAPI** (api-iot-command) - Proxy TCP/Telnet na porta 8000

O objetivo é validar que a comunicação end-to-end funcione corretamente, desde a interface do usuário até a execução de comandos nos dispositivos IoT físicos (ou simulados).

## Glossário

- **Frontend**: Aplicação web Angular 20 que fornece interface de usuário
- **Backend_C#**: API .NET 10 que implementa regras de negócio e orquestra integrações
- **Python_Agent**: API FastAPI que atua como proxy para comunicação TCP/Telnet
- **CIoTD_API**: API mock que fornece metadados de dispositivos IoT
- **Device**: Dispositivo IoT físico acessível via protocolo TCP/Telnet
- **Command**: Operação executável em um dispositivo IoT
- **Parameter**: Argumento necessário para execução de um comando
- **Basic_Auth**: Autenticação HTTP usando username e password codificados em Base64
- **Result<T>**: Padrão de resposta padronizado com isSuccess, value e errors
- **Carriage_Return**: Caractere de controle `\r` obrigatório no protocolo Telnet

## Requisitos

### Requisito 1: Configuração de URLs e Comunicação

**User Story:** Como desenvolvedor, eu quero que todas as URLs de comunicação estejam configuradas corretamente, para que os componentes possam se comunicar entre si.

#### Critérios de Aceitação

1. QUANDO o Frontend é iniciado, O Frontend DEVE estar configurado com a URL correta do Backend_C# (http://localhost:5045/api)
2. QUANDO o Backend_C# é iniciado, O Backend_C# DEVE estar configurado com a URL correta do Python_Agent (http://localhost:8000)
3. QUANDO o Backend_C# é iniciado, O Backend_C# DEVE estar configurado com a URL correta da CIoTD_API
4. QUANDO o Frontend faz requisições, O Frontend DEVE incluir o prefixo `/api` nas URLs
5. QUANDO qualquer componente faz requisições HTTP, O componente DEVE configurar CORS para aceitar requisições de outros componentes

### Requisito 2: Autenticação End-to-End

**User Story:** Como usuário, eu quero fazer login no sistema, para que eu possa acessar funcionalidades protegidas.

#### Critérios de Aceitação

1. QUANDO o usuário acessa o Frontend, O Frontend DEVE exibir tela de login
2. QUANDO o usuário submete credenciais válidas (admin:admin123), O Frontend DEVE codificar as credenciais em Base64
3. QUANDO o Frontend faz requisições ao Backend_C#, O Frontend DEVE incluir header `Authorization: Basic <token>`
4. QUANDO o Backend_C# recebe requisição sem autenticação, O Backend_C# DEVE retornar HTTP 401
5. QUANDO o Backend_C# recebe requisição com credenciais inválidas, O Backend_C# DEVE retornar HTTP 401
6. QUANDO o Backend_C# recebe requisição com credenciais válidas, O Backend_C# DEVE processar a requisição normalmente

### Requisito 3: Fluxo de Listagem de Dispositivos

**User Story:** Como usuário autenticado, eu quero ver a lista de dispositivos disponíveis, para que eu possa selecionar um dispositivo para gerenciar.

#### Critérios de Aceitação

1. QUANDO o usuário acessa a página de dispositivos, O Frontend DEVE chamar GET /api/device no Backend_C#
2. QUANDO o Backend_C# recebe GET /api/device, O Backend_C# DEVE chamar a CIoTD_API para obter lista de identificadores
3. QUANDO a CIoTD_API retorna lista de identificadores, O Backend_C# DEVE retornar Result<DeviceList> com isSuccess=true
4. QUANDO o Frontend recebe resposta com isSuccess=true, O Frontend DEVE exibir lista de identificadores na interface
5. QUANDO ocorre erro de rede, O Backend_C# DEVE retornar Result<DeviceList> com isSuccess=false e código de erro NETWORK_ERROR
6. QUANDO ocorre timeout, O Backend_C# DEVE retornar Result<DeviceList> com isSuccess=false e código de erro TIMEOUT

### Requisito 4: Fluxo de Detalhes de Dispositivo

**User Story:** Como usuário autenticado, eu quero ver os detalhes de um dispositivo específico, para que eu possa entender suas capacidades e comandos disponíveis.

#### Critérios de Aceitação

1. QUANDO o usuário clica em um dispositivo, O Frontend DEVE chamar GET /api/device/{id} no Backend_C#
2. QUANDO o Backend_C# recebe GET /api/device/{id}, O Backend_C# DEVE chamar a CIoTD_API para obter detalhes do dispositivo
3. QUANDO a CIoTD_API retorna detalhes do dispositivo, O Backend_C# DEVE retornar Result<Device> com isSuccess=true
4. QUANDO o Frontend recebe Device, O Frontend DEVE exibir identifier, description, manufacturer, url e lista de commands
5. QUANDO o dispositivo não existe, O Backend_C# DEVE retornar Result<Device> com isSuccess=false e código DEVICE_NOT_FOUND
6. QUANDO o Frontend recebe DEVICE_NOT_FOUND, O Frontend DEVE exibir mensagem de erro apropriada

### Requisito 5: Fluxo de Execução de Comando

**User Story:** Como usuário autenticado, eu quero executar comandos em dispositivos IoT, para que eu possa controlar e coletar dados dos dispositivos.

#### Critérios de Aceitação

1. QUANDO o usuário seleciona um comando, O Frontend DEVE gerar campos de input dinamicamente baseado em command.parameters
2. QUANDO o usuário preenche parâmetros e submete, O Frontend DEVE chamar POST /api/device/{id}/execute-command no Backend_C#
3. QUANDO o Backend_C# recebe requisição de execução, O Backend_C# DEVE validar que o comando existe no schema do dispositivo
4. QUANDO o comando não existe, O Backend_C# DEVE retornar Result com isSuccess=false e código COMMAND_NOT_FOUND
5. QUANDO o comando existe, O Backend_C# DEVE validar que todos os parâmetros obrigatórios foram fornecidos
6. QUANDO parâmetros obrigatórios estão faltando, O Backend_C# DEVE retornar Result com isSuccess=false e código MISSING_PARAMETERS
7. QUANDO validações passam, O Backend_C# DEVE chamar POST /device/execute no Python_Agent
8. QUANDO o Python_Agent recebe requisição, O Python_Agent DEVE formatar comando como `{command} {param1} {param2}\r`
9. QUANDO o Python_Agent envia comando, O Python_Agent DEVE incluir terminador Carriage_Return (`\r`)
10. QUANDO o Python_Agent recebe resposta do Device, O Python_Agent DEVE retornar CommandResponse com success=true
11. QUANDO o Backend_C# recebe resposta do Python_Agent, O Backend_C# DEVE retornar Result<CommandExecutionResult> com isSuccess=true
12. QUANDO o Frontend recebe resultado, O Frontend DEVE exibir resposta do comando ao usuário

### Requisito 6: Tratamento de Erros de Rede

**User Story:** Como usuário, eu quero receber feedback claro quando ocorrem erros de comunicação, para que eu possa entender o que aconteceu e tomar ações apropriadas.

#### Critérios de Aceitação

1. QUANDO ocorre timeout na comunicação Backend_C# → CIoTD_API, O Backend_C# DEVE retornar Result com código TIMEOUT
2. QUANDO ocorre timeout na comunicação Backend_C# → Python_Agent, O Backend_C# DEVE retornar Result com código TIMEOUT
3. QUANDO ocorre timeout na comunicação Python_Agent → Device, O Python_Agent DEVE retornar CommandResponse com success=false e código DEVICE_TIMEOUT
4. QUANDO ocorre erro de conexão Backend_C# → CIoTD_API, O Backend_C# DEVE retornar Result com código NETWORK_ERROR
5. QUANDO ocorre erro de conexão Backend_C# → Python_Agent, O Backend_C# DEVE retornar Result com código NETWORK_ERROR
6. QUANDO ocorre erro de conexão Python_Agent → Device, O Python_Agent DEVE retornar CommandResponse com success=false e código CONNECTION_FAILED
7. QUANDO o Frontend recebe erro, O Frontend DEVE exibir mensagem de erro amigável ao usuário

### Requisito 7: Tratamento de Erros de Validação

**User Story:** Como usuário, eu quero receber feedback claro quando forneço dados inválidos, para que eu possa corrigir minha entrada.

#### Critérios de Aceitação

1. QUANDO o usuário tenta executar comando inexistente, O Backend_C# DEVE retornar HTTP 400 com código COMMAND_NOT_FOUND
2. QUANDO o usuário não fornece parâmetros obrigatórios, O Backend_C# DEVE retornar HTTP 400 com código MISSING_PARAMETERS
3. QUANDO o usuário fornece device_id inválido, O Backend_C# DEVE retornar HTTP 404 com código DEVICE_NOT_FOUND
4. QUANDO o Frontend recebe HTTP 400, O Frontend DEVE exibir mensagem de erro de validação
5. QUANDO o Frontend recebe HTTP 404, O Frontend DEVE exibir mensagem de dispositivo não encontrado

### Requisito 8: Protocolo TCP/Telnet Correto

**User Story:** Como desenvolvedor, eu quero garantir que o protocolo TCP/Telnet seja implementado corretamente, para que os dispositivos IoT processem os comandos.

#### Critérios de Aceitação

1. QUANDO o Python_Agent formata comando, O Python_Agent DEVE concatenar command + espaço + parâmetros
2. QUANDO o Python_Agent envia comando, O Python_Agent DEVE adicionar terminador `\r` ao final da string
3. QUANDO o terminador `\r` está ausente, O Device NÃO DEVE processar o comando
4. QUANDO o Python_Agent lê resposta, O Python_Agent DEVE ler até encontrar terminador `\r`
5. QUANDO o Python_Agent retorna resposta, O Python_Agent DEVE remover o terminador `\r` da string

### Requisito 9: Separação de Responsabilidades

**User Story:** Como arquiteto de sistema, eu quero garantir que cada componente tenha responsabilidades bem definidas, para que o sistema seja manutenível e extensível.

#### Critérios de Aceitação

1. QUANDO o Frontend precisa executar comando, O Frontend NÃO DEVE implementar lógica de validação de comando
2. QUANDO o Backend_C# precisa executar comando, O Backend_C# NÃO DEVE implementar lógica de socket TCP
3. QUANDO o Python_Agent recebe requisição, O Python_Agent NÃO DEVE implementar lógica de validação de negócio
4. QUANDO o Backend_C# valida comando, O Backend_C# DEVE usar schema do dispositivo obtido da CIoTD_API
5. QUANDO o Python_Agent executa comando, O Python_Agent DEVE apenas traduzir HTTP → TCP/Telnet

### Requisito 10: Resiliência e Retry

**User Story:** Como usuário, eu quero que o sistema tente novamente operações que falharam temporariamente, para que falhas transitórias não interrompam meu trabalho.

#### Critérios de Aceitação

1. QUANDO o Backend_C# faz requisição HTTP, O Backend_C# DEVE usar Polly para retry automático
2. QUANDO ocorre falha transitória, O Backend_C# DEVE tentar novamente até 3 vezes
3. QUANDO ocorre falha após 3 tentativas, O Backend_C# DEVE retornar erro ao Frontend
4. QUANDO o Backend_C# faz retry, O Backend_C# DEVE usar backoff exponencial (2s, 4s, 8s)
5. QUANDO o Python_Agent faz conexão TCP, O Python_Agent NÃO DEVE fazer retry automático (responsabilidade do Backend_C#)

### Requisito 11: Logging e Observabilidade

**User Story:** Como desenvolvedor, eu quero logs estruturados em todos os componentes, para que eu possa diagnosticar problemas de integração.

#### Critérios de Aceitação

1. QUANDO o Frontend faz requisição, O Frontend DEVE logar método HTTP, URL e device_id
2. QUANDO o Backend_C# recebe requisição, O Backend_C# DEVE logar device_id, command e parâmetros
3. QUANDO o Backend_C# chama serviço externo, O Backend_C# DEVE logar URL, timeout e resultado
4. QUANDO o Python_Agent recebe requisição, O Python_Agent DEVE logar device_id, command e host/port
5. QUANDO o Python_Agent executa comando TCP, O Python_Agent DEVE logar comando formatado e tempo de execução
6. QUANDO ocorre erro, O componente DEVE logar stack trace completo e contexto

### Requisito 12: Modo Mock para Desenvolvimento

**User Story:** Como desenvolvedor, eu quero poder testar o sistema sem dispositivos físicos, para que eu possa desenvolver e testar localmente.

#### Critérios de Aceitação

1. QUANDO o Python_Agent está em modo mock (USE_MOCK=true), O Python_Agent DEVE simular respostas de dispositivos
2. QUANDO o Python_Agent está em modo mock, O Python_Agent DEVE adicionar delay realista (100-500ms)
3. QUANDO o Python_Agent está em modo mock, O Python_Agent NÃO DEVE fazer conexões TCP reais
4. QUANDO o Backend_C# chama Python_Agent em modo mock, O Backend_C# DEVE receber respostas simuladas válidas
5. QUANDO o Frontend chama Backend_C# com Python_Agent em modo mock, O Frontend DEVE funcionar normalmente

### Requisito 13: Testes de Integração End-to-End

**User Story:** Como desenvolvedor, eu quero testes automatizados que validem a integração completa, para que eu possa detectar regressões rapidamente.

#### Critérios de Aceitação

1. QUANDO os testes de integração são executados, OS testes DEVEM validar fluxo completo Frontend → Backend_C# → Python_Agent
2. QUANDO os testes validam autenticação, OS testes DEVEM verificar que requisições sem auth retornam 401
3. QUANDO os testes validam listagem, OS testes DEVEM verificar que lista de dispositivos é retornada corretamente
4. QUANDO os testes validam detalhes, OS testes DEVEM verificar que detalhes de dispositivo são retornados corretamente
5. QUANDO os testes validam execução, OS testes DEVEM verificar que comandos são executados e respostas retornadas
6. QUANDO os testes validam erros, OS testes DEVEM verificar que erros são tratados e códigos corretos retornados
